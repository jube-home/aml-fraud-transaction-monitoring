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
using System.Diagnostics;
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.Preservation;
using Jube.Preservation.Exceptions;
using Jube.Preservation.Models;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.PreservationSnapshot;
using Jube.Service.Security;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.Preservation
{
    using Library = Jube.Preservation.Preservation;

    public sealed class PreservationService
    {
        private static readonly int[] permissions = [38];

        private static readonly string[] importedAreas =
            ["Preservation", "EntityAnalysisModel", "RoleRegistry", "VisualisationRegistry", "CaseWorkflow"];

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private PreservationLimits limits = PreservationLimits.Default;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private IUploadScanGate uploadScanGate = UploadScanGateProvider.Current;

        private PreservationService(DbContext dbContext, string userName, int tenantRegistryId,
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
        }

        public static Task<PreservationService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<PreservationService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(PreservationResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("Preservation.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[PreservationResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Preservation.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[PreservationResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new PreservationService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Imports an encrypted Jube export package (.jemp) into the caller's own tenant, REPLACING the " +
                     "tenant's existing configuration. The first file supplied is used. Runs in a single " +
                     "transaction; on any failure nothing is changed.")]
        public async Task<PreservationImportResultDto> ImportAsync(
            [Description("The uploaded package file(s); only the first is read.")]
            IReadOnlyList<PreservationImportFileDto> files,
            [Description("The password the package was exported with.")]
            string? password,
            [Description("Skip, rather than refuse the package for, process definitions that fail validation.")]
            bool skipInvalidProcessDefinitions = false,
            CancellationToken token = default)
        {
            return (await RunImportAsync(async ct =>
                {
                    if (files.Count <= 0)
                    {
                        throw new NoFileException(strings[PreservationResources.NoFileSupplied]);
                    }

                    return await ReadBoundedAsync(files[0].Content, ct).ConfigureAwait(false);
                }, ImportOptionsFor(password, null, skipInvalidProcessDefinitions), false, token, token)
                .ConfigureAwait(false)).Result;
        }

        internal Task<(PreservationImportResultDto Result, int ImportId)> ImportStoredAsync(
            Func<CancellationToken, Task<byte[]>> read, byte[] keyMaterial, bool skipInvalidProcessDefinitions,
            CancellationToken token, CancellationToken followUpToken)
        {
            return RunImportAsync(read, ImportOptionsFor(null, keyMaterial, skipInvalidProcessDefinitions), true, token,
                followUpToken);
        }

        private async Task<(PreservationImportResultDto Result, int ImportId)> RunImportAsync(
            Func<CancellationToken, Task<byte[]>> read, ImportOptions options, bool committedImportStands,
            CancellationToken token,
            CancellationToken followUpToken)
        {
            using var op = OperationScope.Start("Preservation", "Import", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"Preservation.Import: entry user={userName}");
            }

            try
            {
                EnsurePermitted("Preservation.Import");

                var bytes = await read(token).ConfigureAwait(false);

                var library = new Library(dbContext, userName, ProcessGuardProvider.Current);

                var result = await library.ImportAsync(bytes, options, token).ConfigureAwait(false);

                op.Rows(1);

                try
                {
                    await AfterImportAsync(followUpToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (committedImportStands)
                {
                    log.Error(
                        $"Preservation.Import: the import is committed but a step after it failed user={userName}",
                        ex);
                }

                if (result.SkippedProcessDefinitions.Count > 0 && auditLog.IsInfoEnabled)
                {
                    auditLog.Info(
                        $"area=Preservation op=Import actor={userName} tenant={tenantRegistryId} " +
                        "outcome=process-definitions-skipped definitions=" + string.Join("; ",
                            result.SkippedProcessDefinitions.Select(s =>
                                $"{s.DefinitionKey} version={s.VersionNumber} codes={string.Join(",", s.Codes)}")));
                }

                return (new PreservationImportResultDto
                {
                    Warnings = PreservationInFlightWarning.ForImport(strings, result.InFlightInstances),
                    SkippedProcessDefinitions =
                    [
                        .. result.SkippedProcessDefinitions.Select(s => new PreservationSkippedProcessDefinitionDto
                        {
                            DefinitionKey = s.DefinitionKey,
                            VersionNumber = s.VersionNumber,
                            Codes = [.. s.Codes]
                        })
                    ]
                }, result.ImportId);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NoFileException)
            {
                op.Outcome("no-file");

                if (log.IsWarnEnabled)
                {
                    log.Warn($"Preservation.Import: no file supplied user={userName}");
                }

                throw;
            }
            catch (ProcessDefinitionRefusedException ex)
            {
                op.Outcome("process-refused");

                if (auditLog.IsWarnEnabled)
                {
                    auditLog.Warn(
                        $"area=Preservation op=Import actor={userName} tenant={tenantRegistryId} " +
                        $"outcome=process-refused definition={ex.DefinitionKey} version={ex.VersionNumber} " +
                        $"codes={string.Join(",", ex.FindingCodes)}");
                }

                if (log.IsWarnEnabled)
                {
                    log.Warn($"Preservation.Import: process content refused user={userName} reason={ex.Message}");
                }

                throw new ProcessDefinitionRefusedPreservationException(
                    string.Format(System.Globalization.CultureInfo.CurrentUICulture,
                        strings[ex.FindingCodes.Contains("DelimiterNotAllowed")
                            ? PreservationResources.ProcessDefinitionEarlierForm
                            : PreservationResources.ProcessDefinitionRefused].Value, ex.DefinitionKey,
                        string.Join(", ", ex.FindingCodes)), ex.DefinitionKey, ex.FindingCodes, ex);
            }
            catch (PackageTooLargeImportException)
            {
                op.Outcome("too-large");

                throw new PackageTooLargeException(strings[PreservationResources.PackageTooLarge]);
            }
            catch (PackageTooLargeException)
            {
                op.Outcome("too-large");
                throw;
            }
            catch (BeforeImportSnapshotFailedException ex)
            {
                op.Outcome("snapshot-failed");
                log.Error($"Preservation.Import: the safety snapshot could not be taken user={userName}", ex);

                throw new BeforeImportSnapshotFailedPreservationException(
                    PreservationSnapshotRefusalSentence.Describe(strings, ex), ex);
            }
            catch (PrivilegeEscalationImportException)
            {
                op.Outcome("forbidden");

                if (log.IsWarnEnabled)
                {
                    log.Warn($"Preservation.Import: privilege escalation refused user={userName}");
                }

                throw new ForbiddenException(strings[PreservationResources.PermissionDenied], permissions);
            }
            catch (UploadScanRefusedException ex)
            {
                op.Outcome("refused-by-scan");
                throw ScanRefused(ex);
            }
            catch (Exception ex) when (ex is InvalidDecryptionException or InvalidAdvancedAnalyticsPreservationException
                                           or InvalidExhaustiveInstanceDatasetUploadPreservationException
                                           or InvalidProcessPreservationException)
            {
                op.Outcome("invalid-file");

                if (log.IsWarnEnabled)
                {
                    log.Warn(ex is InvalidProcessPreservationException
                        ? $"Preservation.Import: process content refused user={userName} reason={ex.Message}"
                        : $"Preservation.Import: package could not be decrypted user={userName}");
                }

                throw new InvalidPreservationFileException(strings[PreservationResources.InvalidPreservationFile],
                    ex);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"Preservation.Import: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Works out what importing an encrypted Jube export package (.jemp) would do to the caller's own " +
                     "tenant, without changing anything: the live configuration compared with what would replace " +
                     "it, the users who would be left without a role, and anything the caller should know first. " +
                     "The comparison is recorded for audit.")]
        public Task<PreservationImportPreviewDto> ImportPreviewAsync(
            [Description("The uploaded package file(s); only the first is read.")]
            IReadOnlyList<PreservationImportFileDto> files,
            [Description("The password the package was exported with.")]
            string? password,
            [Description("Report, rather than block on, process definitions that fail validation, as the import " +
                         "would skip them.")]
            bool skipInvalidProcessDefinitions = false,
            CancellationToken token = default)
        {
            return RunImportPreviewAsync(async ct =>
            {
                if (files.Count <= 0)
                {
                    throw new NoFileException(strings[PreservationResources.NoFileSupplied]);
                }

                return await ReadBoundedAsync(files[0].Content, ct).ConfigureAwait(false);
            }, password, null, skipInvalidProcessDefinitions, token);
        }

        internal Task<PreservationImportPreviewDto> ImportPreviewStoredAsync(
            Func<CancellationToken, Task<byte[]>> read, byte[] keyMaterial, bool skipInvalidProcessDefinitions,
            CancellationToken token)
        {
            return RunImportPreviewAsync(read, null, keyMaterial, skipInvalidProcessDefinitions, token);
        }

        private async Task<PreservationImportPreviewDto> RunImportPreviewAsync(
            Func<CancellationToken, Task<byte[]>> read, string? password, byte[]? keyMaterial,
            bool skipInvalidProcessDefinitions, CancellationToken token)
        {
            using var op = OperationScope.Start("Preservation", "ImportPreview", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("Preservation.ImportPreview");

                var bytes = await read(token).ConfigureAwait(false);

                var preview = await Comparer()
                    .PreviewPackageAsync(bytes, password, keyMaterial, skipInvalidProcessDefinitions, InspectFilesAsync,
                        token)
                    .ConfigureAwait(false);

                op.Rows(preview.Diff.Entries.Count);

                return preview;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NoFileException)
            {
                op.Outcome("no-file");
                throw;
            }
            catch (PackageTooLargeImportException)
            {
                op.Outcome("too-large");

                throw new PackageTooLargeException(strings[PreservationResources.PackageTooLarge]);
            }
            catch (PackageTooLargeException)
            {
                op.Outcome("too-large");
                throw;
            }
            catch (UploadScanRefusedException ex)
            {
                op.Outcome("refused-by-scan");
                throw ScanRefused(ex);
            }
            catch (Exception ex) when (ex is InvalidDecryptionException or InvalidAdvancedAnalyticsPreservationException
                                           or InvalidExhaustiveInstanceDatasetUploadPreservationException
                                           or InvalidProcessPreservationException)
            {
                op.Outcome("invalid-file");

                throw new InvalidPreservationFileException(strings[PreservationResources.InvalidPreservationFile],
                    ex);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"Preservation.ImportPreview: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Describes what an export of the caller's own tenant would carry, section by section, with how " +
                     "many entities and how many bytes each include switch adds (including the three large switches, " +
                     "Exhaustive training detail, Exhaustive dataset rows and dataset upload content, which are on " +
                     "by default and need Exhaustive), the total size, the largest package it will export, a " +
                     "warning naming any Exhaustive instances that are queued or still training, and the fewest " +
                     "characters an export password may have. " +
                     "Nothing is exported or changed, and it can be repeated freely. Exporting and importing take " +
                     "a password or a file and are not tools.")]
        [ServiceOperation("PreservationSummary", OperationKind.Read, Idempotent = true)]
        public async Task<PreservationSummaryDto> SummaryAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("Preservation", "Summary", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("Preservation.Summary");

                var summary = await Comparer().SummaryAsync(token).ConfigureAwait(false);

                summary.MinimumPasswordLength = JempAesEncryption.MinimumPasswordLength;

                op.Rows(summary.Sections.Count);

                return summary;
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
                log.Error($"Preservation.Summary: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Exports the caller's own tenant configuration as an encrypted Jube package (.jemp).")]
        public async Task<PreservationExportDto> ExportAsync(
            [Description("Export options, including the encryption password.")]
            ImportExportOptionsDto model,
            CancellationToken token = default)
        {
            return (await RunExportAsync(model, new ExportOptions
            {
                Password = model.Password,
                MaximumBytes = limits.SynchronousExportBytes
            }, token).ConfigureAwait(false)).Export;
        }

        internal Task<(PreservationExportDto Export, int ExportId)> ExportStoredAsync(ImportExportOptionsDto model,
            byte[] keyMaterial, byte[] header, CancellationToken token)
        {
            return RunExportAsync(model, new ExportOptions
            {
                KeyMaterial = keyMaterial,
                Header = header,
                MaximumBytes = limits.MaximumExportBytes
            }, token);
        }

        private async Task<(PreservationExportDto Export, int ExportId)> RunExportAsync(ImportExportOptionsDto model,
            ExportOptions options, CancellationToken token)
        {
            using var op = OperationScope.Start("Preservation", "Export", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"Preservation.Export: entry user={userName}");
            }

            try
            {
                EnsurePermitted("Preservation.Export");

                var library = new Library(dbContext, userName);

                options.Exhaustive = model.Exhaustive;
                options.Lists = model.Lists;
                options.Dictionaries = model.Dictionaries;
                options.Visualisations = model.Visualisations;
                options.Roles = model.Roles;
                options.AdvancedAnalytics = model.AdvancedAnalytics;
                options.ExhaustiveTrainingDetail = model.ExhaustiveTrainingDetail;
                options.DatasetUploadContent = model.DatasetUploadContent;
                options.ExhaustiveDatasetRows = model.ExhaustiveDatasetRows;
                options.MaximumDecompressedBytes = limits.MaximumDecompressedBytes;

                var export = await library.ExportAsync(options, token).ConfigureAwait(false);

                op.Rows(1);

                return (new PreservationExportDto
                {
                    Guid = export.Guid, EncryptedBytes = export.EncryptedBytes,
                    Warnings = PreservationInFlightWarning.ForExport(strings, library.InFlight)
                }, export.Id);
            }
            catch (InvalidPasswordException ex)
            {
                op.Outcome("weak-password");

                throw new WeakPasswordException(strings[PreservationResources.PasswordTooShort], ex);
            }
            catch (ExportRefusedException ex)
            {
                op.Outcome("export-refused");

                if (auditLog.IsWarnEnabled)
                {
                    auditLog.Warn(
                        $"area=Preservation op=Export actor={userName} tenant={tenantRegistryId} " +
                        $"outcome=export-refused reason={ex.Reason} option={ex.OptionKey} " +
                        $"estimatedBytes={ex.EstimatedBytes} limitBytes={ex.LimitBytes}");
                }

                throw new ExportRefusedPreservationException(PreservationExportRefusalSentence.Describe(strings, ex),
                    ex.Reason, ex.OptionKey, ex);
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
                log.Error($"Preservation.Export: unexpected failure user={userName}", ex);
                throw;
            }
        }

        internal bool ActiveUser => permissionValidation.ActiveUser;

        internal int TenantRegistryId => tenantRegistryId;

        internal PreservationService WithUploadScanGate(IUploadScanGate gate)
        {
            uploadScanGate = gate;

            return this;
        }

        public PreservationService WithLimits(PreservationLimits value)
        {
            limits = value;

            return this;
        }

        private ImportOptions ImportOptionsFor(string? password, byte[]? keyMaterial,
            bool skipInvalidProcessDefinitions)
        {
            return new ImportOptions
            {
                Password = password,
                KeyMaterial = keyMaterial,
                SkipInvalidProcessDefinitions = skipInvalidProcessDefinitions,
                MaximumDecompressedBytes = limits.MaximumDecompressedBytes,
                MaximumSnapshotBytes = limits.MaximumSnapshotBytes,
                LegacySalt = limits.LegacyPackageSalt,
                LegacyFixedInitialisationVectorEnabled = limits.LegacyFixedInitialisationVectorEnabled,
                InspectFiles = InspectFilesAsync
            };
        }

        private async Task InspectFilesAsync(IReadOnlyList<ReadOnlyMemory<byte>> files, CancellationToken token)
        {
            foreach (var content in files)
            {
                try
                {
                    await uploadScanGate.EnsureCleanAsync(
                        new UploadScanSubject(UploadScanSource.PreservationPackage, tenantRegistryId, userName),
                        content, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not (OperationCanceledException or UploadScanRefusedException))
                {
                    log.Error($"Preservation: the upload scan failed user={userName}", ex);

                    throw new UploadScanRefusedException(UploadScanOutcome.Unavailable);
                }
            }
        }

        private PackageScanRefusedPreservationException ScanRefused(UploadScanRefusedException exception)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"Preservation: package refused by the upload scan outcome={exception.Outcome} " +
                         $"user={userName}");
            }

            return exception.Outcome is UploadScanOutcome.Infected or UploadScanOutcome.Blocked
                ? new PackageScanRefusedPreservationException(
                    strings[PreservationResources.PackageRejectedByScanner], "FileRejectedByScanner", exception)
                : new PackageScanRefusedPreservationException(
                    strings[PreservationResources.PackageScanUnavailable], "FileScanUnavailable", exception);
        }

        private async Task AfterImportAsync(CancellationToken token)
        {
            await ReconcileProcessDefinitionsAsync(token).ConfigureAwait(false);
            await PublishImportedAsync(token).ConfigureAwait(false);

            await PreservationSnapshotRetention.RunAsync(dbContext, userName, tenantRegistryId, limits, log,
                auditLog, serviceChangeBus, token).ConfigureAwait(false);
        }

        private async Task<byte[]> ReadBoundedAsync(Stream content, CancellationToken token)
        {
            await using var ms = new MemoryStream();
            var buffer = new byte[81920];
            int read;

            while ((read = await content.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
            {
                if (ms.Length + read > limits.SynchronousImportBytes)
                {
                    throw new PackageTooLargeException(strings[PreservationResources.PackageTooLarge]);
                }

                await ms.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
            }

            return ms.ToArray();
        }

        private PreservationComparer Comparer()
        {
            return new PreservationComparer(dbContext, userName, tenantRegistryId, strings, log,
                limits);
        }

        private async Task ReconcileProcessDefinitionsAsync(CancellationToken token)
        {
            var engine = ProcessServiceRegistry.Engine;
            var tenantMapper = ProcessServiceRegistry.TenantMapper;

            if (engine is null || tenantMapper is null)
            {
                return;
            }

            try
            {
                await new ProcessCatalogueReconciler(dbContext, engine, tenantMapper, ProcessGuardProvider.Current,
                    log).ReconcileOnceAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Preservation.Import: the imported process definitions could not be deployed now " +
                             $"and will be deployed by the next catalogue pass ({ex.GetType().Name}).");
                }
            }
        }

        private async Task PublishImportedAsync(CancellationToken token)
        {
            foreach (var area in importedAreas)
            {
                try
                {
                    await serviceChangeBus.PublishAsync(new ServiceChangeEvent(area, tenantRegistryId,
                        ServiceChangeKind.Updated, null, null, userName, DateTimeOffset.UtcNow,
                        Activity.Current?.TraceId.ToString() ?? "-"), token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"Preservation.Import: change-event publish failed for {area}", ex);
                    }
                }
            }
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
    }
}