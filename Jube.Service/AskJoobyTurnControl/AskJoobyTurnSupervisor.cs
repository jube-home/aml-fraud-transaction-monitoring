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
using System.Globalization;
using Jube.AskJooby.Control;
using Jube.AskJooby.Control.Interfaces;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using log4net;

namespace Jube.Service.AskJoobyTurnControl
{
    public sealed class AskJoobyTurnSupervisor : IAsyncDisposable
    {
        private readonly BackgroundJob job;
        private readonly int conversationId;
        private readonly string claimToken;
        private readonly string connectionString;
        private readonly CancellationTokenSource stop = new();
        private readonly ILiveTurnRegistry registry;
        private readonly ILog log;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly TimeSpan poll;
        private readonly TimeProvider clock;
        private ILiveTurn? live;
        private Task? loop;

        private AskJoobyTurnSupervisor(int conversationId, string claimToken, string connectionString,
            ILiveTurnRegistry registry, ILog log, int tenantRegistryId, string userName, int pollSeconds,
            TimeProvider clock, IBackgroundJobRegistry backgroundJobs)
        {
            job = backgroundJobs.Register("AskJoobyTurnSupervisor");
            this.conversationId = conversationId;
            this.claimToken = claimToken;
            this.connectionString = connectionString;
            this.registry = registry;
            this.log = log;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
            poll = TimeSpan.FromSeconds(Math.Max(1, pollSeconds));
            this.clock = clock;
        }

        private static int StaleSeconds()
        {
            return (int)PlatformHoldStale.Window(DateTime.UtcNow, TimeSpan.FromSeconds(TurnLiveness.StaleSeconds))
                .TotalSeconds;
        }

        public static async Task<AskJoobyTurnSupervisor?> TryBeginAsync(string connectionString,
            ILiveTurnRegistry registry, ILog log, int conversationId, int tenantRegistryId, string userName,
            int pollSeconds, TimeProvider? clock = null,
            IBackgroundJobRegistry? backgroundJobs = null, CancellationToken token = default)
        {
            await using var db = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log);

            var claim = await new AskJoobyConversationRepository(db, tenantRegistryId, userName)
                .TryClaimTurnAsync(conversationId, StaleSeconds(), token).ConfigureAwait(false);

            if (claim is null)
            {
                return null;
            }

            await new AskJoobyTurnCommandRepository(db).ConsumePendingAsync(conversationId, token)
                .ConfigureAwait(false);

            var supervisor = new AskJoobyTurnSupervisor(conversationId, claim, connectionString, registry, log,
                tenantRegistryId, userName, pollSeconds, clock ?? TimeProvider.System,
                backgroundJobs ?? new BackgroundJobRegistry());

            supervisor.loop = Task.Run(() => RunAsync(supervisor, supervisor.stop.Token), CancellationToken.None);

            return supervisor;
        }

        public static async Task<bool> IsHeldAsync(string connectionString, ILog log, int conversationId,
            int tenantRegistryId, CancellationToken token = default)
        {
            await using var db = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log);

            return await new AskJoobyConversationRepository(db, tenantRegistryId)
                .IsTurnClaimedAsync(conversationId, StaleSeconds(), token).ConfigureAwait(false);
        }

        public void Attach(ILiveTurn turn)
        {
            Volatile.Write(ref live, turn);
            registry.Wake(conversationId.ToString(CultureInfo.InvariantCulture));
        }

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync().ConfigureAwait(false);

            var running = loop;

            if (running is not null)
            {
                try
                {
                    await running.ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"AskJoobyTurnSupervisor: loop ended with an error id={conversationId}", ex);
                    }
                }
            }

            if (PlatformHoldShutdown.SkipsStoreWork("AskJoobyTurnSupervisor", message => log.Info(message)))
            {
                stop.Dispose();

                return;
            }

            try
            {
                await using var db = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                    log);

                await new AskJoobyTurnCommandRepository(db).ConsumePendingAsync(conversationId).ConfigureAwait(false);

                await new AskJoobyConversationRepository(db, tenantRegistryId, userName)
                    .ReleaseTurnClaimAsync(conversationId, claimToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyTurnSupervisor: could not release the claim, it will lapse id={conversationId}",
                        ex);
                }
            }

            stop.Dispose();
        }

        private static async Task RunAsync(AskJoobyTurnSupervisor owner, CancellationToken token)
        {
            owner.job.Started();

            Exception? ended = null;

            try
            {
                await RunLoopAsync(owner, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                ended = ex;

                throw;
            }
            finally
            {
                owner.job.Ended(ended, true);
            }
        }

        private static async Task RunLoopAsync(AskJoobyTurnSupervisor owner, CancellationToken token)
        {
            await using var db = DataConnectionDbContext.GetResilientDbContextDataConnection(owner.connectionString,
                owner.log);

            var conversations = new AskJoobyConversationRepository(db, owner.tenantRegistryId, owner.userName);
            var runs = new AskJoobyRunRepository(db);
            var commands = new AskJoobyTurnCommandRepository(db);

            var applier = new AskJoobyTurnCommandApplier(commands, new AskJoobyTurnEventRepository(db),
                owner.tenantRegistryId);

            using var wake = owner.registry.Listen(owner.conversationId.ToString(CultureInfo.InvariantCulture));
            var lastBeat = owner.clock.GetTimestamp();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await PlatformHoldGate.WaitAsync("AskJoobyTurnSupervisor", token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                using (var run = owner.job.Start())
                {
                    try
                    {
                        if (owner.clock.GetElapsedTime(lastBeat) >= TimeSpan.FromSeconds(TurnLiveness.HeartbeatSeconds))
                        {
                            await conversations.RefreshTurnClaimAsync(owner.conversationId, owner.claimToken, token)
                                .ConfigureAwait(false);

                            if (Volatile.Read(ref owner.live) is { } beating)
                            {
                                await runs.HeartbeatAsync(beating.RootRunId, token).ConfigureAwait(false);
                            }

                            lastBeat = owner.clock.GetTimestamp();
                        }

                        if (Volatile.Read(ref owner.live) is { } turn)
                        {
                            foreach (var command in await commands
                                         .GetByAskJoobyConversationIdOrderByIdPendingOnlyAsync(owner.conversationId, token)
                                         .ConfigureAwait(false))
                            {
                                await applier.ApplyAsync(command, turn, token).ConfigureAwait(false);
                                run.Items(1);
                            }
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        run.Failed(ex);

                        if (owner.log.IsWarnEnabled)
                        {
                            owner.log.Warn($"AskJoobyTurnSupervisor: poll failed, will retry id={owner.conversationId}",
                                ex);
                        }
                    }
                }

                await db.CloseAsync().ConfigureAwait(false);

                await wake.WaitAsync(owner.poll, token).ConfigureAwait(false);
            }
        }
    }
}