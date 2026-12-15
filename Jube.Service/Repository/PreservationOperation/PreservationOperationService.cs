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
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Jube.BackgroundJobs;
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.PreservationOperation;
using Jube.Resources;
using Jube.Service.Exceptions;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Exceptions.Repository.PreservationOperation;
using Jube.Service.Observability;
using Jube.Service.Query.JobAwait;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationOperation.Models;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;
using OperationRow = Jube.Data.Poco.PreservationOperation;
using PackageRow = Jube.Data.Poco.PreservationPackage;
using NotFoundException = Jube.Service.Exceptions.Repository.PreservationOperation.NotFoundException;

namespace Jube.Service.Repository.PreservationOperation
{
    public sealed class PreservationOperationService
    {
        private const int RecentShown = 20;
        private const string CurrentFormat = "current";
        private const string LegacyFormat = "legacy";

        private static readonly int[] permissions = [38];

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly PreservationOperationRepository operations;
        private readonly PreservationPackageRepository packages;
        private string? serverSecret;
        private PreservationLimits limits = PreservationLimits.Default;

        private PreservationOperationService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            operations = new PreservationOperationRepository(dbContext);
            packages = new PreservationPackageRepository(dbContext);
        }

        public static Task<PreservationOperationService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<PreservationOperationService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(PreservationResources));

            var tenant = string.IsNullOrWhiteSpace(userName)
                ? null
                : await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                    .ConfigureAwait(false);

            if (tenant is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"PreservationOperation.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[PreservationResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName!, log, token)
                .ConfigureAwait(false);

            return new PreservationOperationService(dbContext, userName!, tenant.Value, permissionValidation, log,
                auditLog,
                serviceChangeBus, strings);
        }

        public async Task<PreservationOperationDto> StartAsync(PreservationOperationRequestDto model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationOperation", "Start", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationOperation.Start");

                if (!Enum.IsDefined(model.PreservationOperationKindId))
                {
                    throw new InvalidOperationRequestException(strings[PreservationResources.NoFileSupplied]);
                }

                if (string.IsNullOrWhiteSpace(serverSecret))
                {
                    throw new ConflictException(strings[PreservationResources.OperationKeyUnavailable],
                        "KeyUnavailable");
                }

                if (await operations.CountPendingOrRunningAsync(tenantRegistryId, token).ConfigureAwait(false)
                    >= limits.MaximumOperationsQueued)
                {
                    throw new ConflictException(strings[PreservationResources.OperationQueueFull], "QueueFull");
                }

                var export = model.PreservationOperationKindId == PreservationOperationKind.Export;
                var package =
                    export ? null : await UploadedPackageAsync(model.PackageGuid, token).ConfigureAwait(false);

                var options = export
                    ? await ExportOptionsAsync(model, token).ConfigureAwait(false)
                    : new PreservationOperationOptions
                    {
                        SkipInvalidProcessDefinitions = model.SkipInvalidProcessDefinitions
                    };

                var key = export
                    ? JempAesEncryption.DeriveKey(model.Password ?? string.Empty, options.Header)
                    : await ImportKeyAsync(package!, model.Password ?? string.Empty, options, token)
                        .ConfigureAwait(false);

                var operationGuid = Guid.NewGuid();
                string protectedKey;

                try
                {
                    protectedKey = OperationKeyProtector.Protect(key, serverSecret, operationGuid);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(key);
                }

                var row = await operations.InsertAsync(new OperationRow
                {
                    Guid = operationGuid,
                    TenantRegistryId = tenantRegistryId,
                    PreservationOperationKindId = (byte)model.PreservationOperationKindId,
                    PreservationPackageId = package?.Id,
                    OptionsJson = JsonSerializer.Serialize(options),
                    ProtectedKey = protectedKey,
                    Culture = CultureInfo.CurrentUICulture.Name,
                    CreatedUser = userName
                }, token).ConfigureAwait(false);

                JobWakeSignal.Signal(JobWakeNames.PreservationOperation);

                op.Entity(row.Id);
                op.Created();

                if (auditLog.IsInfoEnabled)
                {
                    auditLog.Info(
                        $"area=Preservation op=OperationStart actor={userName} tenant={tenantRegistryId} " +
                        $"kind={model.PreservationOperationKindId} operation={row.Guid}");
                }

                return PreservationOperationMapper.ToDto(row, package?.Guid, false);
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationOperation.Start"))
            {
                throw;
            }
        }

        [Description("Reads one Preservation background job of the caller's tenant by its Guid: its status and, once " +
                     "it has ended, the result or the reason it was refused. With waitSeconds above 0 the call answers " +
                     "when the job has reached a final status or the wait is over, whichever is first.")]
        public async Task<PreservationOperationDto> GetAsync(
            [Description("The Guid the operation was given when it was started.")]
            Guid guid,
            [Description("Seconds to wait for a final status, 0 to 150. 0 answers at once.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationOperation", "Get", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationOperation.Get");

                var row = await JobAwaiter.WaitAsync(
                    ct => operations.GetByGuidAsync(guid, tenantRegistryId, ct),
                    current => current is null || PreservationOperationMapper.IsFinal(current.StatusId),
                    waitSeconds, token).ConfigureAwait(false) ?? throw NotFound();

                op.Entity(row.Id);

                return await ToDtoAsync(row, true, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationOperation.Get"))
            {
                throw;
            }
        }

        public async Task<List<PreservationOperationDto>> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationOperation", "List", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationOperation.List");

                var rows = await operations.GetRecentByTenantRegistryIdAsync(tenantRegistryId, RecentShown, token)
                    .ConfigureAwait(false);

                var listed = new List<PreservationOperationDto>(rows.Count);

                foreach (var row in rows)
                {
                    listed.Add(await ToDtoAsync(row, false, token).ConfigureAwait(false));
                }

                op.Rows(listed.Count);

                return listed;
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationOperation.List"))
            {
                throw;
            }
        }

        public async Task<PreservationOperationDto> CancelAsync(Guid guid, CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationOperation", "Cancel", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationOperation.Cancel");

                var row = await operations.GetByGuidAsync(guid, tenantRegistryId, token).ConfigureAwait(false)
                          ?? throw NotFound();

                if (await operations.UpdatePendingToCancelledAsync(row.Id, token).ConfigureAwait(false) == 0
                    && await operations.UpdateRunningCancelRequestedAsync(row.Id, token).ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[PreservationResources.OperationFinished], "Finished");
                }

                op.Entity(row.Id);
                op.Updated();

                if (auditLog.IsInfoEnabled)
                {
                    auditLog.Info(
                        $"area=Preservation op=OperationCancel actor={userName} tenant={tenantRegistryId} " +
                        $"operation={row.Guid}");
                }

                return await ToDtoAsync(await operations.GetByGuidAsync(guid, tenantRegistryId, token)
                    .ConfigureAwait(false) ?? throw NotFound(), true, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationOperation.Cancel"))
            {
                throw;
            }
        }

        public PreservationOperationService With(PreservationLimits value, string? secret)
        {
            limits = value;
            serverSecret = secret;

            return this;
        }

        private async Task<PackageRow> UploadedPackageAsync(Guid? guid, CancellationToken token)
        {
            var package = guid is null
                ? null
                : await packages.GetByGuidAsync(guid.Value, tenantRegistryId, userName, token).ConfigureAwait(false);

            if (package is null || package.StatusId == (byte)PreservationPackageStatus.Emptied)
            {
                throw new NotFoundException(strings[PreservationResources.PackageNotFound]);
            }

            return package is
                   {
                       PreservationPackageSourceId: (byte)PreservationPackageSource.Upload,
                       StatusId: (byte)PreservationPackageStatus.Complete
                   }
                   && package.ExpiryDate > DateTime.UtcNow
                ? package
                : throw new ConflictException(strings[PreservationResources.PackageWrongState], "PackageWrongState");
        }

        private async Task<PreservationOperationOptions> ExportOptionsAsync(PreservationOperationRequestDto model,
            CancellationToken token)
        {
            if (!JempAesEncryption.IsAcceptablePassword(model.Password))
            {
                throw new WeakPasswordException(strings[PreservationResources.PasswordTooShort],
                    new InvalidPasswordException(JempAesEncryption.MinimumPasswordLength));
            }

            if (model.Export is not { } switches)
            {
                throw new InvalidOperationRequestException(strings[PreservationResources.NoFileSupplied]);
            }

            var held = await packages.CountHeldAsync(tenantRegistryId, token).ConfigureAwait(false);
            var coming = await operations
                .CountPendingOrRunningByKindAsync(tenantRegistryId, (byte)PreservationOperationKind.Export, token)
                .ConfigureAwait(false);

            if (held + coming >= limits.MaximumPackagesHeld)
            {
                throw new ConflictException(strings[PreservationResources.PackageQuotaFull], "PackageQuotaFull");
            }

            return new PreservationOperationOptions
            {
                Format = CurrentFormat,
                Header = JempAesEncryption.CreateHeader(),
                Export = new PreservationOperationSwitches
                {
                    Exhaustive = switches.Exhaustive,
                    Lists = switches.Lists,
                    Dictionaries = switches.Dictionaries,
                    Visualisations = switches.Visualisations,
                    Roles = switches.Roles,
                    AdvancedAnalytics = switches.AdvancedAnalytics,
                    ExhaustiveTrainingDetail = switches.ExhaustiveTrainingDetail,
                    DatasetUploadContent = switches.DatasetUploadContent,
                    ExhaustiveDatasetRows = switches.ExhaustiveDatasetRows
                }
            };
        }

        private async Task<byte[]> ImportKeyAsync(PackageRow package, string password,
            PreservationOperationOptions options, CancellationToken token)
        {
            var first = await new PreservationPackageChunkRepository(dbContext)
                            .GetByPreservationPackageIdAndSequenceAsync(package.Id, 0, token).ConfigureAwait(false)
                        ?? throw new NotFoundException(strings[PreservationResources.PackageNotFound]);

            if (!JempAesEncryption.IsCurrentFormat(first.Content))
            {
                options.Format = LegacyFormat;

                return LegacyJempAesDecryption.DeriveKeyMaterial(password, limits.LegacyPackageSalt);
            }

            options.Format = CurrentFormat;

            try
            {
                return JempAesEncryption.DeriveKey(password,
                    first.Content.AsSpan(0, JempAesEncryption.HeaderLength));
            }
            catch (InvalidDecryptionException ex)
            {
                throw new InvalidPreservationFileException(strings[PreservationResources.InvalidPreservationFile],
                    ex);
            }
        }

        private async Task<PreservationOperationDto> ToDtoAsync(OperationRow row, bool includeResult,
            CancellationToken token)
        {
            var package = row.PreservationPackageId is { } id
                ? await packages.GetByIdAsync(id, token).ConfigureAwait(false)
                : null;

            var own = package is not null && package.CreatedUser == userName;

            return PreservationOperationMapper.ToDto(row, own ? package!.Guid : null, includeResult);
        }

        private NotFoundException NotFound()
        {
            return new NotFoundException(strings[PreservationResources.PackageNotFound]);
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[PreservationResources.PermissionDenied], permissions);
        }

        private bool Outcome(OperationScope op, Exception ex, string operation)
        {
            switch (ex)
            {
                case ForbiddenException:
                    op.Outcome("forbidden");
                    break;
                case OperationCanceledException:
                    op.Outcome("cancelled");
                    break;
                case NotFoundException:
                    op.Outcome("notfound");
                    break;
                case ServiceException service:
                    op.Outcome(service.Code);
                    break;
                default:
                    op.Error(ex);
                    log.Error($"{operation}: unexpected failure user={userName}", ex);
                    break;
            }

            return false;
        }
    }
}