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
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.FirstResponderInstance;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.FirstResponderInstance;
using Jube.Service.Observability;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.FirstResponderInstance;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.FirstResponderInstance
{
    public sealed class FirstResponderInstanceService
    {
        public const int DefaultWindowMinutes = 15;

        private const int MaxListTake = 500;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly IStringLocalizer catalogue;
        private readonly FirstResponderInstanceRepository instances;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly FirstResponderInstanceRequestDtoValidator requestValidator;
        private readonly FirstResponderResultRepository results;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private FirstResponderInstanceService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IStringLocalizer catalogue)
        {
            this.catalogue = catalogue;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            instances = new FirstResponderInstanceRepository(dbContext);
            results = new FirstResponderResultRepository(dbContext);
            requestValidator = new FirstResponderInstanceRequestDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<FirstResponderInstanceService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token: token);
        }

        internal static async Task<FirstResponderInstanceService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(FirstResponderInstanceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("FirstResponderInstance.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[FirstResponderInstanceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"FirstResponderInstance.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[FirstResponderInstanceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new FirstResponderInstanceService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory.Create(typeof(FirstResponderCatalogueResources)));
        }

        [Description(
            "Queues a run of the first responder report: every deterministic platform check evaluated over a " +
            "window of time, with only the checks that matched kept. Returns the guid of the run straight " +
            "away; it runs in the background within seconds, so read it with FirstResponderInstanceGet " +
            "until its status is Succeeded. Only one run may be pending or running at a time.")]
        [ServiceOperation("FirstResponderInstanceStart", OperationKind.Write)]
        public async Task<Guid> StartAsync(
            [Description(
                "The window to read: start and end in UTC. Both are optional; the end defaults to now and the start to 15 minutes before the end. The window is at least a minute and at most 24 hours long, starts within the last 7 days and does not end in the future. Optionally a contrast window, start and end in UTC, that the same checks are also evaluated over; it defaults to the period of the same length immediately before the window.")]
            FirstResponderInstanceRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderInstance", "Start", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderInstance.Start");

                var inserted = await QueueAsync(model, "FirstResponderInstance.Start", token).ConfigureAwait(false);

                op.Entity(inserted.Id);
                op.Created();

                return inserted.Guid;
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
                log.Error($"FirstResponderInstance.Start: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description(
            "Lists the runs of the first responder report, newest first, each with its window, its status and " +
            "how many checks were evaluated and how many matched as alerts and as notes.")]
        [ServiceOperation("FirstResponderInstanceList", OperationKind.Read, Idempotent = true)]
        public async Task<List<FirstResponderInstanceDto>> ListAsync(
            [Description("The most runs to return, newest first; clamped to 500.")]
            int take = 100,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderInstance", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderInstance.List");

                var rows = await instances.GetOrderByIdDescAsync(Math.Clamp(take, 1, MaxListTake), token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(FirstResponderInstanceMapper.ToDto)];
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
                log.Error($"FirstResponderInstance.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description(
            "Returns one run of the first responder report: its window, its status, its progress and how many " +
            "checks were evaluated and matched. Use FirstResponderInstanceListResults for the checks that matched.")]
        [ServiceOperation("FirstResponderInstanceGet", OperationKind.Read, Idempotent = true)]
        public async Task<FirstResponderInstanceDto> GetAsync(
            [Description("The guid of the run.")] Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderInstance", "Get", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderInstance.Get");

                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(
                                   strings[FirstResponderInstanceResources.InstanceNotFound]);

                return FirstResponderInstanceMapper.ToDto(instance);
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
                log.Error($"FirstResponderInstance.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description(
            "Lists the checks that matched in one run of the first responder report, alerts before notes: for " +
            "each the check, what it was about, the value it reduced to, the threshold it was compared " +
            "with, the unit, how many samples the value came from, the value the same check had over the " +
            "contrast window and whether it crossed the threshold then (ongoing) or not (new). Checks that " +
            "did not match are not kept. Use the check, subject, value and threshold of each match to " +
            "decide which detailed platform data to read next.")]
        [ServiceOperation("FirstResponderInstanceListResults", OperationKind.Read, Idempotent = true)]
        public async Task<List<FirstResponderInstanceResultDto>> ListResultsAsync(
            [Description("The guid of the run.")] Guid guid,
            [Description("Only results of this severity: 1 Alert, 2 Note. Omit for both.")]
            int? severityId = null,
            [Description("Only results of this family of checks, by its number. Omit for every family.")]
            int? familyId = null,
            [Description("The most results to return, alerts first; clamped to 5000.")]
            int take = 5000,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderInstance", "ListResults", userName, tenantRegistryId,
                auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderInstance.ListResults");

                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(
                                   strings[FirstResponderInstanceResources.InstanceNotFound]);

                var rows = await results.GetByFirstResponderInstanceIdOrderBySeverityIdThenIdAsync(instance.Id,
                    (short?)severityId, (short?)familyId, Math.Clamp(take, 1, FirstResponderJob.DefaultMaximumResults),
                    token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(s => FirstResponderInstanceMapper.ToDto(s, catalogue))];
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
                log.Error($"FirstResponderInstance.ListResults: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description(
            "Stops a run of the first responder report. A pending run is cancelled at once; a running one stops " +
            "within seconds and its status becomes Cancelled. Returns false when the run had already finished.")]
        [ServiceOperation("FirstResponderInstanceCancel", OperationKind.Write, Idempotent = true)]
        public async Task<bool> CancelAsync(
            [Description("The guid of the run.")] Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderInstance", "Cancel", userName, tenantRegistryId,
                auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderInstance.Cancel");

                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(
                                   strings[FirstResponderInstanceResources.InstanceNotFound]);

                var changed = await instances.UpdatePendingToCancelledAsync(guid, token).ConfigureAwait(false)
                              + await instances.UpdateRunningCancelRequestedAsync(guid, token).ConfigureAwait(false);

                op.Entity(instance.Id);
                op.Updated();

                return changed > 0;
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
                log.Error($"FirstResponderInstance.Cancel: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Removes one finished run of the first responder report from the list. A run that is pending or " +
                     "running cannot be removed.")]
        [ServiceOperation("FirstResponderInstanceDelete", OperationKind.Write, Idempotent = true, Destructive = true)]
        public async Task<bool> DeleteAsync(
            [Description("The guid of the run.")] Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("FirstResponderInstance", "Delete", userName, tenantRegistryId,
                auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("FirstResponderInstance.Delete");

                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(
                                   strings[FirstResponderInstanceResources.InstanceNotFound]);

                if (await instances.DeleteAsync(instance.Guid, userName, token).ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[FirstResponderInstanceResources.InstanceStillActive]);
                }

                op.Entity(instance.Id);
                op.Deleted();

                return true;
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
                log.Error($"FirstResponderInstance.Delete: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<Data.Poco.FirstResponderInstance> QueueAsync(FirstResponderInstanceRequestDto? model,
            string operation, CancellationToken token)
        {
            var to = model?.WindowToDate ?? DateTime.UtcNow;

            var from = model?.WindowFromDate ?? to.AddMinutes(-DefaultWindowMinutes);
            var contrastTo = model?.ContrastToDate ?? (model?.ContrastFromDate is null ? from : null);

            var request = new FirstResponderInstanceRequestDto
            {
                WindowToDate = to,
                WindowFromDate = from,
                ContrastToDate = contrastTo,
                ContrastFromDate = model?.ContrastFromDate ??
                                   (model?.ContrastToDate is null ? from - (to - from) : null)
            };

            var validation = await requestValidator.ValidateAsync(request, token).ConfigureAwait(false);

            if (!validation.IsValid)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{operation}: validation failed user={userName} " +
                             $"props=[{string.Join(",", validation.Errors.Select(e => e.PropertyName).Distinct())}]");
                }

                throw new DtoValidationException(validation);
            }

            if (await instances.CountPendingOrRunningAsync(token).ConfigureAwait(false) > 0)
            {
                throw new ConflictException(strings[FirstResponderInstanceResources.InstanceAlreadyActive]);
            }

            return await instances.InsertAsync(new Data.Poco.FirstResponderInstance
            {
                WindowFromDate = DateTime.SpecifyKind(request.WindowFromDate!.Value, DateTimeKind.Unspecified),
                WindowToDate = DateTime.SpecifyKind(request.WindowToDate!.Value, DateTimeKind.Unspecified),
                ContrastFromDate = DateTime.SpecifyKind(request.ContrastFromDate!.Value, DateTimeKind.Unspecified),
                ContrastToDate = DateTime.SpecifyKind(request.ContrastToDate!.Value, DateTimeKind.Unspecified),
                CatalogueHash = FirstResponderCatalogue.Hash
            }, userName, token).ConfigureAwait(false);
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[FirstResponderInstanceResources.PermissionDenied], permissions);
        }
    }
}