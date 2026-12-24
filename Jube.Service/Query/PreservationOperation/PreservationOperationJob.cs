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

using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Jube.Data.Context;
using Jube.Data.Query.GetNextPreservationOperationQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.Preservation;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationOperation;
using Jube.Service.Repository.PreservationOperation.Models;
using Jube.Service.Repository.PreservationPackage;
using log4net;
using Microsoft.Extensions.Localization;
using OperationRow = Jube.Data.Poco.PreservationOperation;

namespace Jube.Service.Query.PreservationOperation
{
    public sealed class PreservationOperationJob(
        ConnectionStringSource connectionString,
        ILog log,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus,
        PreservationLimits limits,
        string? serverSecret)
    {
        private const int ExpiredPerCycle = 5;
        private const string SweepUser = "PreservationOperationJob";

        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);

        private static readonly TimeSpan heartbeatEvery = TimeSpan.FromSeconds(10);

        public async Task<bool> RunNextAsync(string claimedBy, CancellationToken token = default)
        {
            await using var dbContext = OpenContext();

            await FailStaleAsync(dbContext, token).ConfigureAwait(false);
            await EmptyExpiredAsync(dbContext, token).ConfigureAwait(false);

            var claimed = await new GetNextPreservationOperationQuery(dbContext, claimedBy)
                .ExecuteAsync(token).ConfigureAwait(false);

            if (claimed is null)
            {
                return false;
            }

            await RunClaimedAsync(claimed.Id, token).ConfigureAwait(false);

            return true;
        }

        internal async Task<bool> RunAsync(int id, string claimedBy, CancellationToken token = default)
        {
            await using (var dbContext = OpenContext())
            {
                if (await new PreservationOperationRepository(dbContext)
                        .UpdatePendingToRunningAsync(id, claimedBy, token).ConfigureAwait(false) == 0)
                {
                    return false;
                }
            }

            await RunClaimedAsync(id, token).ConfigureAwait(false);

            return true;
        }

        private DbContext OpenContext()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log);
        }

        private async Task FailStaleAsync(DbContext dbContext, CancellationToken token)
        {
            var operations = new PreservationOperationRepository(dbContext);
            var cutoff = PlatformHoldStale.Cutoff(DateTime.UtcNow, StaleAfter);

            foreach (var stale in await operations.GetStaleAsync(cutoff, token).ConfigureAwait(false))
            {
                SetCulture(stale.Culture);

                await operations.UpdateStaleToFailedAsync(stale.Id, cutoff,
                    Strings()[PreservationResources.OperationStale], token).ConfigureAwait(false);
            }
        }

        private static async Task EmptyExpiredAsync(DbContext dbContext, CancellationToken token)
        {
            var inUse = await new PreservationOperationRepository(dbContext)
                .GetPackageIdsPendingOrRunningAsync(token).ConfigureAwait(false);

            var expired = await new PreservationPackageRepository(dbContext)
                .GetExpiredIdsAsync(DateTime.UtcNow, inUse, ExpiredPerCycle, token).ConfigureAwait(false);

            foreach (var packageId in expired)
            {
                await new PreservationPackageStore(dbContext).EmptyAsync(packageId, SweepUser, token)
                    .ConfigureAwait(false);
            }
        }

        private async Task RunClaimedAsync(int id, CancellationToken token)
        {
            await using var dbContext = OpenContext();

            var row = await new PreservationOperationRepository(dbContext).GetByIdAsync(id, token)
                .ConfigureAwait(false);

            if (row is null)
            {
                return;
            }

            SetCulture(row.Culture);

            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(token);
            using var stopHeartbeat = new CancellationTokenSource();
            var heartbeat = HeartbeatAsync(id, cancel, stopHeartbeat.Token);

            try
            {
                await RunKindAsync(dbContext, row, cancel.Token, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                var outcome = PreservationOperationOutcomes.Of(ex, token.IsCancellationRequested,
                    cancel.IsCancellationRequested);

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (outcome.Status)
                {
                    case PreservationOperationStatus.Pending:
                        await ReturnToPendingAsync(id).ConfigureAwait(false);

                        throw;
                    case PreservationOperationStatus.Failed:
                        log.Error($"PreservationOperationJob: operation {row.Guid} failed.", ex);

                        break;
                }

                await CompleteAsync(row, outcome.Status,
                    outcome.Refusal is null ? null : new PreservationOperationResult { Refusal = outcome.Refusal },
                    outcome.ErrorResource).ConfigureAwait(false);
            }
            finally
            {
                await stopHeartbeat.CancelAsync().ConfigureAwait(false);
                await heartbeat.ConfigureAwait(false);
            }
        }

        private async Task RunKindAsync(DbContext dbContext, OperationRow row, CancellationToken cancel,
            CancellationToken node)
        {
            var service = (await PreservationService.CreateAsync(dbContext, row.CreatedUser, log,
                stringLocalizerFactory, serviceChangeBus, cancel).ConfigureAwait(false)).WithLimits(limits);

            if (!service.ActiveUser || service.TenantRegistryId != row.TenantRegistryId)
            {
                throw new ForbiddenException(Strings()[PreservationResources.PermissionDenied],
                    [.. PreservationService.RequiredPermissions]);
            }

            byte[] key;

            try
            {
                key = OperationKeyProtector.Unprotect(row.ProtectedKey, serverSecret, row.Guid);
            }
            catch (Exception ex) when (ex is InvalidDecryptionException or InvalidOperationException
                                           or ArgumentNullException)
            {
                log.Error($"PreservationOperationJob: the key of operation {row.Guid} could not be opened.");

                await CompleteAsync(row, PreservationOperationStatus.Failed, null,
                    PreservationResources.OperationStartAgain).ConfigureAwait(false);

                return;
            }

            var options = JsonSerializer.Deserialize<PreservationOperationOptions>(row.OptionsJson ?? "{}")
                          ?? new PreservationOperationOptions();

            try
            {
                switch ((PreservationOperationKind)row.PreservationOperationKindId)
                {
                    case PreservationOperationKind.ImportPreview:
                        var preview = await service.ImportPreviewStoredAsync(
                            ct => ReadPackageAsync(dbContext, row, ct), key, options.SkipInvalidProcessDefinitions,
                            cancel).ConfigureAwait(false);

                        await CompleteAsync(row, PreservationOperationStatus.Succeeded,
                            new PreservationOperationResult { Preview = preview }, null).ConfigureAwait(false);

                        break;
                    case PreservationOperationKind.Import:
                        await ImportAsync(dbContext, service, row, key, options, cancel, node).ConfigureAwait(false);

                        break;
                    case PreservationOperationKind.Export:
                        await ExportAsync(dbContext, service, row, key, options, cancel).ConfigureAwait(false);

                        break;
                    default:
                        throw new InvalidOperationException("Unknown Preservation operation kind.");
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        private async Task ImportAsync(DbContext dbContext, PreservationService service, OperationRow row, byte[] key,
            PreservationOperationOptions options, CancellationToken cancel, CancellationToken node)
        {
            var (result, importId) = await service.ImportStoredAsync(ct => ReadPackageAsync(dbContext, row, ct), key,
                options.SkipInvalidProcessDefinitions, cancel, node).ConfigureAwait(false);

            row.ImportId = importId;

            try
            {
                await CompleteAsync(row, PreservationOperationStatus.Succeeded,
                    new PreservationOperationResult { Import = result }, null).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"PreservationOperationJob: the result of operation {row.Guid} could not be recorded.", ex);

                await CompleteAsync(row, PreservationOperationStatus.Succeeded, null, null).ConfigureAwait(false);
            }

            await EmptyQuietlyAsync(row.PreservationPackageId, row.CreatedUser).ConfigureAwait(false);
        }

        private async Task ExportAsync(DbContext dbContext, PreservationService service, OperationRow row, byte[] key,
            PreservationOperationOptions options, CancellationToken cancel)
        {
            var switches = options.Export ?? throw new InvalidOperationException("The export options are missing.");

            var (export, exportId) = await service.ExportStoredAsync(new PreservationImportExportOptionsDto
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
                }, key, options.Header ?? throw new InvalidOperationException("The package header is missing."), cancel)
                .ConfigureAwait(false);

            var store = new PreservationPackageStore(dbContext);

            var package = await store.CreateExportAsync(row.TenantRegistryId, row.CreatedUser, export.FileName,
                export.EncryptedBytes.Length, limits, cancel).ConfigureAwait(false);

            try
            {
                await store.WriteAsync(package, export.EncryptedBytes, cancel).ConfigureAwait(false);
                cancel.ThrowIfCancellationRequested();
            }
            catch
            {
                await EmptyQuietlyAsync(package.Id, row.CreatedUser).ConfigureAwait(false);

                throw;
            }

            row.ExportId = exportId;
            row.PreservationPackageId = package.Id;

            await CompleteAsync(row, PreservationOperationStatus.Succeeded,
                new PreservationOperationResult { ExportWarnings = export.Warnings }, null).ConfigureAwait(false);
        }

        private async Task<byte[]> ReadPackageAsync(DbContext dbContext, OperationRow row, CancellationToken token)
        {
            var package = row.PreservationPackageId is { } packageId
                ? await new PreservationPackageRepository(dbContext).GetByIdAsync(packageId, token)
                    .ConfigureAwait(false)
                : null;

            if (package is null || package.TenantRegistryId != row.TenantRegistryId
                                || package.CreatedUser != row.CreatedUser
                                || package.PreservationPackageSourceId != (byte)PreservationPackageSource.Upload
                                || package.StatusId != (byte)PreservationPackageStatus.Complete)
            {
                throw new InvalidPreservationFileException(Strings()[PreservationResources.PackageNotFound],
                    new InvalidOperationException("The stored package is no longer held."));
            }

            if (package.SizeBytes > limits.MaximumPackageBytes)
            {
                throw new PackageTooLargeException(Strings()[PreservationResources.PackageTooLarge]);
            }

            return await new PreservationPackageStore(dbContext).AssembleAsync(package, token).ConfigureAwait(false)
                   ?? throw new InvalidPreservationFileException(
                       Strings()[PreservationResources.InvalidPreservationFile],
                       new InvalidOperationException("The stored package is incomplete."));
        }

        private async Task HeartbeatAsync(int id, CancellationTokenSource cancel, CancellationToken stop)
        {
            try
            {
                while (true)
                {
                    await BeatAsync(id, cancel, stop).ConfigureAwait(false);
                    await Task.Delay(heartbeatEvery, stop).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"PreservationOperationJob: the heartbeat of operation {id} stopped.");
                }
            }
        }

        private async Task BeatAsync(int id, CancellationTokenSource cancel, CancellationToken stop)
        {
            try
            {
                await using var dbContext = OpenContext();
                var operations = new PreservationOperationRepository(dbContext);

                await operations.UpdateHeartbeatAsync(id, stop).ConfigureAwait(false);

                if (await operations.IsCancelRequestedAsync(id, stop).ConfigureAwait(false))
                {
                    await cancel.CancelAsync().ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"PreservationOperationJob: the heartbeat of operation {id} failed.", ex);
            }
        }

        private async Task ReturnToPendingAsync(int id)
        {
            await using var dbContext = OpenContext();

            await new PreservationOperationRepository(dbContext)
                .UpdateRunningToPendingAsync(id, CancellationToken.None).ConfigureAwait(false);
        }

        private async Task CompleteAsync(OperationRow row, PreservationOperationStatus status,
            PreservationOperationResult? result, string? errorResource)
        {
            await using var dbContext = OpenContext();

            row.StatusId = (byte)status;
            row.ResultJson = result is null ? null : JsonSerializer.Serialize(result);
            row.ErrorMessage = errorResource is null ? null : Strings()[errorResource].Value;

            await new PreservationOperationRepository(dbContext)
                .UpdateRunningToFinalAsync(row, CancellationToken.None).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info($"PreservationOperationJob: operation {row.Guid} ended {status}.");
            }
        }

        private async Task EmptyQuietlyAsync(int? packageId, string userName)
        {
            if (packageId is not { } id)
            {
                return;
            }

            try
            {
                await using var dbContext = OpenContext();

                await new PreservationPackageStore(dbContext).EmptyAsync(id, userName, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"PreservationOperationJob: package {id} could not be emptied and will expire.", ex);
            }
        }

        private IStringLocalizer Strings()
        {
            return stringLocalizerFactory.Create(typeof(PreservationResources));
        }

        private static void SetCulture(string? name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            var culture = CultureInfo.GetCultureInfo(name);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }
}