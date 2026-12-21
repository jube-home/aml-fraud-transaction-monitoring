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
using FluentValidation.Results;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Filter;
using Jube.Dto.Options;
using Jube.Dto.Repository.SanctionEntryImport;
using Jube.Dto.Repository.SanctionEntrySource;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.SanctionEntrySource;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.SanctionEntryImport;
using Jube.Service.Security;
using Jube.Service.UploadScan;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.SanctionEntrySource
{
    public sealed class SanctionEntrySourceService
    {
        private const int MaxListTake = 200;
        public const long MaximumImportBytes = 64L * 1024 * 1024;
        private const int MaximumFileNameLength = 260;
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly SanctionEntrySourceRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private UploadScanGuard uploadScanGuard;

        private SanctionEntrySourceService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IStringLocalizerFactory uploadScanLocalizers)
        {
            uploadScanGuard = UploadScanGuard.Create(uploadScanLocalizers, log);
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new SanctionEntrySourceRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => [];

        internal SanctionEntrySourceService WithUploadScanGate(IUploadScanGate gate,
            IStringLocalizerFactory stringLocalizerFactory)
        {
            uploadScanGuard = UploadScanGuard.Create(stringLocalizerFactory, log, gate);

            return this;
        }

        public static bool RequiresLandlord => true;

        public static Task<SanctionEntrySourceService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<SanctionEntrySourceService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(SanctionEntrySourceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("SanctionEntrySource.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[SanctionEntrySourceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"SanctionEntrySource.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[SanctionEntrySourceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new SanctionEntrySourceService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory);
        }

        [Description("Lists every configured Sanction Entry Source (e.g. SDN, BOE, EU) -- the specifications the " +
                     "Sanctions Loader uses to poll or manually import a sanctions list. Unbounded -- intended for " +
                     "the administrative dropdown, not for agent tooling (use the bounded list operation " +
                     "instead). Landlord-only.")]
        public async Task<List<SanctionEntrySourceDto>> GetAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntrySource", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"SanctionEntrySource.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted("SanctionEntrySource.List");

                var dtos = SanctionEntrySourceMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"SanctionEntrySource.List: {dtos.Count} rows user={userName}");
                }

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"SanctionEntrySource.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"SanctionEntrySource.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists configured Sanction Entry Sources, ordered by id, capped at 'take' rows (max 200). " +
                     "If more rows exist, call again with 'afterId' set to the last returned Id to continue. " +
                     "Landlord-only.")]
        [ServiceOperation("SanctionEntrySourceList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<SanctionEntrySourceDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntrySource", "ListPaged", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug($"SanctionEntrySource.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("SanctionEntrySource.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<SanctionEntrySourceDto>(SanctionEntrySourceMapper.ToDto(page));
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"SanctionEntrySource.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"SanctionEntrySource.ListPaged: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Sanction Entry Sources " +
                     "may use, with each field's type, the operators allowed for it and what it " +
                     "means. Use them as rule ids in SanctionEntrySourceFilter and " +
                     "SanctionEntrySourceCount.")]
        [ServiceOperation("SanctionEntrySourceFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntrySource", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"SanctionEntrySource.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted("SanctionEntrySource.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<SanctionEntrySourceDto>();
                op.Rows(result.Count);

                return result;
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
                log.Error($"SanctionEntrySource.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Sanction Entry Sources in the caller's tenant matching query " +
                     "builder JSON (the same format as the rule builder, over the fields from " +
                     "SanctionEntrySourceFilterFields), ordered by id and capped at 'take' rows " +
                     "(max 200). If 'more' is true, call again with 'afterId' set to the last " +
                     "returned Id to continue. Invalid JSON is not an error: Valid is false and " +
                     "Errors gives each problem with its JSON path.")]
        [ServiceOperation("SanctionEntrySourceFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<SanctionEntrySourceDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Sanction Entry Sources, using the fields from SanctionEntrySourceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntrySource", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"SanctionEntrySource.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("SanctionEntrySource.Filter");
                var rows = SanctionEntrySourceMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
                var result = DtoFilter.Filter(rows, builderJson, take, afterId, d => d.Id);
                op.Rows(result.Items.Count);

                return result;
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
                log.Error($"SanctionEntrySource.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Sanction Entry Sources in the caller's tenant matching query " +
                     "builder JSON (over the fields from SanctionEntrySourceFilterFields; empty " +
                     "counts all), optionally broken down by the values of one field. Invalid " +
                     "JSON is not an error: Valid is false and Errors gives each problem with " +
                     "its JSON path.")]
        [ServiceOperation("SanctionEntrySourceCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Sanction Entry Sources, using the fields from SanctionEntrySourceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from SanctionEntrySourceFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntrySource", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"SanctionEntrySource.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted("SanctionEntrySource.Count");
                var rows = SanctionEntrySourceMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
                var result = DtoFilter.Count(rows, builderJson, groupBy);
                op.Rows(result.Count);

                return result;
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
                log.Error($"SanctionEntrySource.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static string? StorableFileName(string? fileName)
        {
            var storable = fileName?.Replace("\0", string.Empty);

            return storable is { Length: > MaximumFileNameLength } ? storable[..MaximumFileNameLength] : storable;
        }

        public async Task<SanctionEntryImportDto?> ImportAsync(Stream? file, long fileLength,
            int sanctionEntrySourceId, string? fileName = null, CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntrySource", "Import", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"SanctionEntrySource.Import: entry sanctionEntrySourceId={sanctionEntrySourceId} user={userName}");
            }

            try
            {
                EnsurePermitted("SanctionEntrySource.Import");

                if (file is null || fileLength <= 0)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"SanctionEntrySource.Import: no file supplied sanctionEntrySourceId={sanctionEntrySourceId} user={userName}");
                    }

                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("files", strings[SanctionEntrySourceResources.FileRequired])
                            { ErrorCode = "FilesNotEmpty" }
                    ]));
                }

                if (fileLength > MaximumImportBytes)
                {
                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("files",
                                strings[SanctionEntrySourceResources.FileTooLarge,
                                    MaximumImportBytes / (1024 * 1024)])
                            { ErrorCode = "FilesTooLarge" }
                    ]));
                }

                var sanctionEntrySource = await repository.GetByIdAsync(sanctionEntrySourceId, token)
                    .ConfigureAwait(false);

                if (sanctionEntrySource is null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"SanctionEntrySource.Import: sanctionEntrySourceId={sanctionEntrySourceId} not found user={userName}");
                    }

                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("sanctionEntrySourceId",
                                strings[SanctionEntrySourceResources.SanctionEntrySourceNotFound])
                            { ErrorCode = "SanctionEntrySourceIdNotFound" }
                    ]));
                }

                if (sanctionEntrySource.Delimiter is null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"SanctionEntrySource.Import: sanctionEntrySourceId={sanctionEntrySourceId} has no " +
                            $"Delimiter configured; skipping import (legacy behaviour preserved) user={userName}");
                    }

                    return null;
                }

                var imports = new SanctionEntryImportRepository(dbContext);

                if (await imports.CountUploadsPendingOrRunningAsync(sanctionEntrySource.Id, token)
                        .ConfigureAwait(false) > 0)
                {
                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("files", strings[SanctionEntrySourceResources.ImportAlreadyActive])
                            { ErrorCode = "ImportAlreadyActive" }
                    ]));
                }

                using var content = new MemoryStream();

                await file.CopyToAsync(content, token).ConfigureAwait(false);

                if (content.Length > MaximumImportBytes)
                {
                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("files",
                                strings[SanctionEntrySourceResources.FileTooLarge,
                                    MaximumImportBytes / (1024 * 1024)])
                            { ErrorCode = "FilesTooLarge" }
                    ]));
                }

                var refusal = await uploadScanGuard.InspectAsync(
                    new UploadScanSubject(UploadScanSource.SanctionUpload, tenantRegistryId, userName, fileName),
                    content.GetBuffer().AsMemory(0, (int)content.Length), token).ConfigureAwait(false);

                if (refusal is not null)
                {
                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("files", refusal.Message) { ErrorCode = refusal.Code }
                    ]));
                }

                var sanctionEntryImport = await imports.InsertAsync(new Data.Poco.SanctionEntryImport
                {
                    SanctionEntrySourceId = sanctionEntrySource.Id,
                    Guid = Guid.NewGuid(),
                    StatusId = (short)SanctionEntryImportStatus.Pending,
                    FileName = StorableFileName(fileName),
                    CreatedUser = userName,
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);

                await new SanctionEntryImportFileRepository(dbContext).InsertAsync(new SanctionEntryImportFile
                {
                    SanctionEntryImportId = sanctionEntryImport.Id,
                    Content = content.ToArray()
                }, token).ConfigureAwait(false);

                JobWakeSignal.Signal(JobWakeNames.SanctionEntryImport);

                op.Entity(sanctionEntryImport.Id);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"SanctionEntrySource.Import: sanctionEntrySourceId={sanctionEntrySourceId} " +
                        $"importId={sanctionEntryImport.Id} queued bytes={content.Length} user={userName}");
                }

                return SanctionEntryImportMapper.ToDto(sanctionEntryImport);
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

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"SanctionEntrySource.Import: cancelled sanctionEntrySourceId={sanctionEntrySourceId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"SanctionEntrySource.Import: unexpected failure sanctionEntrySourceId={sanctionEntrySourceId} user={userName}",
                    ex);

                throw;
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (not landlord) user={userName}");
            }

            throw new ForbiddenException(strings[SanctionEntrySourceResources.PermissionDenied]);
        }
    }
}