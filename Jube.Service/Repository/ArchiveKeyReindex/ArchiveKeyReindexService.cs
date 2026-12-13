/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Query.GetArchiveKeyReindexListQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.ArchiveKeyReindex;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.EntityAnalysisModel;
using Jube.Service.Exceptions.Repository.ArchiveKeyReindex;
using Jube.Service.Observability;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.JobAwait;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.ArchiveKeyReindex;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ArchiveKeyReindex
{
    public sealed class ArchiveKeyReindexService
    {
        public const int DefaultWaitSeconds = 0;

        private const int MaxListTake = 2000;
        private static readonly int[] requestPermissions = [];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly ArchiveKeyReindexMapper mapper;
        private readonly PermissionValidation permissionValidation;
        private readonly ArchiveKeyReindexRepository repository;
        private readonly ArchiveKeyReindexFieldRequestDtoValidator requestValidator;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ArchiveKeyReindexService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new ArchiveKeyReindexRepository(dbContext);
            mapper = new ArchiveKeyReindexMapper(strings);
            requestValidator = new ArchiveKeyReindexFieldRequestDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => EntityAnalysisModelService.ListPermissions;

        public static IReadOnlyList<int> RequestRequiredPermissions => requestPermissions;

        public static bool RequiresLandlord => false;

        public static bool RequestRequiresLandlord => true;

        public static Task<ArchiveKeyReindexService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ArchiveKeyReindexService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ArchiveKeyReindexResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ArchiveKeyReindex.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ArchiveKeyReindexResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ArchiveKeyReindex.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ArchiveKeyReindexResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ArchiveKeyReindexService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the Archive Keys records, one per flagged field, each with the model and tenant it " +
                     "belongs to, the kind and name of the field, its status (1 Awaiting synchronisation, 2 Pending, " +
                     "3 Running, 4 Indexed, 5 Failed, 6 Retired), how far the build has got as a percentage, the " +
                     "dates, the counts from the last build and a plain sentence for the status. A record that is " +
                     "Running with no node holding it is continuing, not dead. The platform owner sees every tenant; " +
                     "anyone else sees their own tenant.")]
        [ServiceOperation("ArchiveKeyReindexList", OperationKind.Read, Idempotent = true)]
        public async Task<List<ArchiveKeyReindexDto>> ListAsync(
            [Description(
                "Only records of this status: 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired. Omit for all.")]
            int? statusId = null,
            [Description("Only the records of the model with this guid. Omit for every model.")]
            Guid? entityAnalysisModelGuid = null,
            [Description("The most records to return; clamped to 2000.")]
            int take = 500,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ArchiveKeyReindex", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsureCanRead("ArchiveKeyReindex.List");

                var rows = await new GetArchiveKeyReindexListQuery(dbContext).ExecuteAsync(
                    new GetArchiveKeyReindexListQueryFilter
                    {
                        TenantRegistryId = tenantRegistryId,
                        StatusId = (short?)statusId,
                        EntityAnalysisModelGuid = entityAnalysisModelGuid,
                        Take = Math.Clamp(take, 1, MaxListTake)
                    }, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(mapper.ToDto)];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ArchiveKeyReindex.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one Archive Keys record: the status of the build of one flagged field, how far it " +
                     "has got, the counts and sample check of its last build and a plain sentence for the status. " +
                     "Optionally waits, up to a limit, until the build has finished (Indexed, Failed or Retired) " +
                     "so a build can be followed in one call.")]
        [ServiceOperation("ArchiveKeyReindexGet", OperationKind.Read, Idempotent = true)]
        public async Task<ArchiveKeyReindexDto> GetAsync(
            [Description("The guid of the Archive Keys record.")]
            Guid guid,
            [Description(
                "How many seconds to wait for the build to finish before returning whatever state it is in: 0 returns at once, clamped to 150.")]
            int waitSeconds = DefaultWaitSeconds,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ArchiveKeyReindex", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsureCanRead("ArchiveKeyReindex.Get");

                var row = await JobAwaiter.WaitAsync(
                    read => ReadByGuidAsync(guid, read),
                    current => current is null || current.Row.StatusId is (short)ArchiveKeyReindexStatus.Indexed
                        or (short)ArchiveKeyReindexStatus.Failed or (short)ArchiveKeyReindexStatus.Retired,
                    waitSeconds, token).ConfigureAwait(false);

                return mapper.ToDto(row ??
                                    throw new NotFoundException(strings[ArchiveKeyReindexResources.ReindexNotFound]));
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ArchiveKeyReindex.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Archive Keys status line of one field, for the form that flags it: whether the " +
                     "field has been flagged and seen by the engine, how far its build has got and a plain sentence " +
                     "for it. A field with no record yet returns HasRecord false, not an error. Anyone who can read " +
                     "the model may read this.")]
        public async Task<ArchiveKeyReindexFieldStatusDto> GetByFieldAsync(
            [Description(
                "The kind of field: 1 Entry key, 6 Request XPath, 7 Inline script, 8 Inline function, 11 Abstraction rule, 12 Abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 16 Activation rule.")]
            int sourceKindId,
            [Description("The guid of the field of that kind.")]
            Guid sourceGuid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ArchiveKeyReindex", "GetByField", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsureCanRead("ArchiveKeyReindex.GetByField");

                var validation = await requestValidator.ValidateAsync(
                    new ArchiveKeyReindexFieldRequestDto { SourceKindId = sourceKindId, SourceGuid = sourceGuid },
                    token).ConfigureAwait(false);

                if (!validation.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"ArchiveKeyReindex.GetByField: validation failed user={userName} " +
                                 $"props=[{string.Join(",", validation.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(validation);
                }

                var rows = await new GetArchiveKeyReindexListQuery(dbContext).ExecuteAsync(
                    new GetArchiveKeyReindexListQueryFilter
                    {
                        TenantRegistryId = tenantRegistryId,
                        SourceKindId = (short)sourceKindId,
                        SourceGuid = sourceGuid,
                        Take = 1
                    }, token).ConfigureAwait(false);

                return mapper.ToFieldStatus(rows.FirstOrDefault());
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ArchiveKeyReindex.GetByField: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Archive Keys summary of one model: how many of its flagged fields are awaiting " +
                     "synchronisation, queued, being built, indexed, failed or retired, and the records of those " +
                     "fields. Anyone who can read the model may read this.")]
        public async Task<ArchiveKeyReindexModelSummaryDto> GetByModelAsync(
            [Description("The guid of the model.")]
            Guid entityAnalysisModelGuid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ArchiveKeyReindex", "GetByModel", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsureCanRead("ArchiveKeyReindex.GetByModel");

                var models = new EntityAnalysisModelRepository(dbContext, tenantRegistryId);

                var model = await models.GetByGuidAsync(entityAnalysisModelGuid, token).ConfigureAwait(false)
                            ?? throw new NotFoundException(strings[ArchiveKeyReindexResources.ModelNotFound]);

                var rows = await new GetArchiveKeyReindexListQuery(dbContext).ExecuteAsync(
                    new GetArchiveKeyReindexListQueryFilter
                    {
                        TenantRegistryId = tenantRegistryId,
                        EntityAnalysisModelGuid = model.Guid,
                        Take = MaxListTake
                    }, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return mapper.ToSummary(model.Guid, model.Name, [.. rows.Select(mapper.ToDto)]);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ArchiveKeyReindex.GetByModel: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Asks for the Archive Keys of one field to be built again from the archived transactions, as " +
                     "a manual request. Only a field whose build is Indexed or Failed can be asked again. The " +
                     "record goes back to Pending and the background job is woken to start it. Only the platform " +
                     "owner may do this. Read the record with ArchiveKeyReindexGet to follow it.")]
        [ServiceOperation("ArchiveKeyReindexRequest", OperationKind.Write)]
        public async Task<ArchiveKeyReindexDto> RequestAsync(
            [Description("The guid of the Archive Keys record.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ArchiveKeyReindex", "Request", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsureLandlord("ArchiveKeyReindex.Request");

                var current = await ReadByGuidAsync(guid, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(strings[ArchiveKeyReindexResources.ReindexNotFound]);

                var readStatus = current.Row.StatusId;

                if (readStatus is not ((short)ArchiveKeyReindexStatus.Indexed
                    or (short)ArchiveKeyReindexStatus.Failed))
                {
                    throw new ConflictException(strings[ArchiveKeyReindexResources.RequestNotAllowed]);
                }

                var now = DateTime.UtcNow;

                ArchiveKeyReindexRequeue.Apply(current.Row, ArchiveKeyReindexStatus.Pending,
                    ArchiveKeyReindexRequestKind.Manual, userName, now, now);

                if (await repository.UpdateGuardedAsync(current.Row, readStatus, null, token).ConfigureAwait(false) ==
                    0)
                {
                    throw new ConflictException(strings[ArchiveKeyReindexResources.RequestNotAllowed]);
                }

                JobWakeSignal.Signal(JobWakeNames.ArchiveKeyReindex);

                op.Entity(current.Row.Id);
                op.Updated();

                var updated = await ReadByGuidAsync(guid, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(strings[ArchiveKeyReindexResources.ReindexNotFound]);

                return mapper.ToDto(updated);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ArchiveKeyReindex.Request: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<GetArchiveKeyReindexListQueryDto?> ReadByGuidAsync(Guid guid, CancellationToken token)
        {
            var rows = await new GetArchiveKeyReindexListQuery(dbContext).ExecuteAsync(
                new GetArchiveKeyReindexListQueryFilter
                {
                    TenantRegistryId = tenantRegistryId,
                    Guid = guid,
                    Take = 1
                }, token).ConfigureAwait(false);

            return rows.FirstOrDefault();
        }

        private void EnsureCanRead(string op)
        {
            if (permissionValidation.Landlord ||
                permissionValidation.Validate([.. EntityAnalysisModelService.ListPermissions]))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName}");
            }

            throw new ForbiddenException(strings[ArchiveKeyReindexResources.PermissionDenied],
                [.. EntityAnalysisModelService.ListPermissions]);
        }

        private void EnsureLandlord(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[ArchiveKeyReindexResources.LandlordOnly], requestPermissions);
        }
    }
}