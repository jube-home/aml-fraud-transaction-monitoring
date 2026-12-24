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

using Jube.BackgroundJobs.PlatformHold;
using Jube.Cryptography.Exceptions;
using Jube.Cryptography.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetNextAskJoobyBenchmarkInstanceQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Query.AskJoobyBenchmark.Probes;
using Jube.Service.Query.JobCancellation;
using log4net;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public sealed class AskJoobyBenchmarkJob(
        BenchmarkRunServices services,
        IModelProfileKeyStore keys,
        Func<AskJoobyBenchmarkInstance, string?, IChatClient>? chatClientFactory = null)
    {
        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);

        private static readonly TimeSpan heartbeatEvery = TimeSpan.FromSeconds(15);

        private ILog Log => services.Log;

        public async Task<bool> RunNextAsync(string claimedBy, CancellationToken token = default)
        {
            long id;

            await using (var dbContext = Open())
            {
                await new AskJoobyBenchmarkInstanceRepository(dbContext)
                    .UpdateStaleToFailedAsync(PlatformHoldStale.Cutoff(DateTime.UtcNow, StaleAfter), token)
                    .ConfigureAwait(false);

                var claimed = await new GetNextAskJoobyBenchmarkInstanceQuery(dbContext, claimedBy)
                    .ExecuteAsync(token).ConfigureAwait(false);

                if (claimed is null)
                {
                    return false;
                }

                id = claimed.Id;
            }

            await RunClaimedAsync(id, token).ConfigureAwait(false);

            return true;
        }

        internal async Task<bool> RunAsync(long id, string claimedBy, CancellationToken token = default)
        {
            await using (var dbContext = Open())
            {
                if (await new AskJoobyBenchmarkInstanceRepository(dbContext)
                        .UpdatePendingToRunningAsync(id, claimedBy, token).ConfigureAwait(false) == 0)
                {
                    return false;
                }
            }

            await RunClaimedAsync(id, token).ConfigureAwait(false);

            return true;
        }

        private DbContext Open()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(services.ConnectionString, Log);
        }

        private async Task RunClaimedAsync(long id, CancellationToken node)
        {
            AskJoobyBenchmarkInstance? instance;
            AskJoobyModelProfile? profile;

            await using (var dbContext = Open())
            {
                instance = await new AskJoobyBenchmarkInstanceRepository(dbContext).GetByIdAsync(id, node)
                    .ConfigureAwait(false);

                if (instance is null)
                {
                    return;
                }

                profile = await new AskJoobyModelProfileRepository(dbContext, instance.CreatedUser)
                    .GetByIdAsync(instance.AskJoobyModelProfileId, node).ConfigureAwait(false);
            }

            if (profile is null)
            {
                await CompleteAsync(id, new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Failed,
                    AskJoobyBenchmarkStopCause.Failed, AskJoobyBenchmarkError.ProfileDeleted)).ConfigureAwait(false);

                return;
            }

            string? apiKey = null;

            if (!string.IsNullOrEmpty(profile.ProtectedApiKey))
            {
                try
                {
                    apiKey = keys.Unprotect(profile.ProtectedApiKey, profile.Guid);
                }
                catch (Exception ex) when (ex is InvalidDecryptionException or InvalidOperationException)
                {
                    Log.Error(
                        $"AskJoobyBenchmarkJob: the key of the profile of run {instance.Guid} could not be opened.");

                    await CompleteAsync(id, new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Failed,
                        AskJoobyBenchmarkStopCause.Failed, AskJoobyBenchmarkError.KeyUnreadable)).ConfigureAwait(false);

                    return;
                }
            }

            await using var heartbeat = new CancellableJobHeartbeat(Log, "AskJoobyBenchmarkJob", heartbeatEvery, node,
                Beat(id), IsCancelRequested(id));

            BenchmarkRunOutcome outcome;

            try
            {
                outcome = await DispatchAsync(instance, profile, apiKey, heartbeat.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (node.IsCancellationRequested)
            {
                await using var dbContext = Open();

                await new AskJoobyBenchmarkInstanceRepository(dbContext)
                    .UpdateRunningToPendingAsync(id, CancellationToken.None).ConfigureAwait(false);

                throw;
            }
            catch (OperationCanceledException) when (heartbeat.CancelRequested)
            {
                outcome = new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Cancelled,
                    AskJoobyBenchmarkStopCause.Cancelled, null);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Log.Error($"AskJoobyBenchmarkJob: run {instance.Guid} failed.", ex);

                outcome = new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Failed, AskJoobyBenchmarkStopCause.Failed,
                    AskJoobyBenchmarkError.Unexpected);
            }

            if (heartbeat.CancelRequested && outcome.Status == AskJoobyBenchmarkStatus.Succeeded)
            {
                outcome = new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Cancelled,
                    AskJoobyBenchmarkStopCause.Cancelled, null);
            }

            await CompleteAsync(id, outcome).ConfigureAwait(false);
        }

        private Task<BenchmarkRunOutcome> DispatchAsync(AskJoobyBenchmarkInstance instance,
            AskJoobyModelProfile profile, string? apiKey, CancellationToken token)
        {
            var chat = chatClientFactory is null
                ? CandidateClientFactory.Build(profile.Endpoint, instance.Model, apiKey,
                    TimeSpan.FromSeconds(services.Limits.AskTimeoutSeconds)).Chat
                : chatClientFactory(instance, apiKey);

            return (AskJoobyBenchmarkKind)instance.KindId switch
            {
                AskJoobyBenchmarkKind.Compatibility => new CompatibilityRun(services, chat,
                        CompatibilityProbeCatalogue.All, ProbeToolbox.Build(), ProbeInstructions.Root(),
                        ProbeInstructions.LargestLeaf())
                    .RunAsync(instance, profile.ContextWindowTokens, token),
                AskJoobyBenchmarkKind.Load => new LoadRun(services, chat).RunAsync(instance, token),
                _ => new BenchmarkRun(services, chat, instance.CreatedUser).RunAsync(instance, token)
            };
        }

        private Func<CancellationToken, Task> Beat(long id)
        {
            return async stop =>
            {
                await using var dbContext = Open();

                await new AskJoobyBenchmarkInstanceRepository(dbContext).UpdateHeartbeatAsync(id, stop)
                    .ConfigureAwait(false);
            };
        }

        private Func<CancellationToken, Task<bool>> IsCancelRequested(long id)
        {
            return async stop =>
            {
                await using var dbContext = Open();

                return await new AskJoobyBenchmarkInstanceRepository(dbContext).IsCancelRequestedAsync(id, stop)
                    .ConfigureAwait(false);
            };
        }

        private async Task CompleteAsync(long id, BenchmarkRunOutcome outcome)
        {
            await using var dbContext = Open();

            await new AskJoobyBenchmarkInstanceRepository(dbContext)
                .UpdateCompletedAsync(id, outcome.Status, outcome.StopCause, outcome.Error, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }
}