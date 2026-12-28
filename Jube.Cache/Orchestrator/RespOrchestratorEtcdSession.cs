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

using Jube.Cache.Orchestrator.Etcd;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Cache.Orchestrator
{
    public sealed class RespOrchestratorEtcdSession : IDisposable
    {
        private const int RenewIntervalMilliseconds = 2000;
        private const int StaleMarginSeconds = 2;

        private readonly IRespOrchestratorClock clock;
        private readonly IEtcdGateway gateway;
        private readonly Lock gate = new();
        private readonly string instance;
        private readonly int leaseSeconds;
        private readonly SemaphoreSlim leaseGate = new(1, 1);
        private readonly CancellationTokenSource lifetime = new();
        private readonly EtcdOrchestratorStore store;
        private long appliedRead;
        private long? lastRenewed;
        private long? lastSuccess;
        private long readsStarted;
        private long? snapshotReadAt;
        private RespOrchestratorSnapshot snapshot = new();
        private long writes;

        public RespOrchestratorEtcdSession(IEtcdGateway gateway, IRespOrchestratorClock clock, string instance,
            string clusterName, int leaseSeconds)
        {
            this.gateway = gateway;
            this.clock = clock;
            this.instance = instance;
            this.leaseSeconds = leaseSeconds;
            store = new EtcdOrchestratorStore(gateway, clusterName);
            Election = new EtcdLeaderElection(gateway, store, clock, instance, leaseSeconds);
            Lifetime = lifetime.Token;
        }

        public EtcdLeaderElection Election { get; }
        public CancellationToken Lifetime { get; }
        public bool IsClosed { get; private set; }
        public bool EverLeased { get; private set; }
        public int HealthyMembers { get; private set; }
        public long? HealthSampledAt { get; private set; }

        public RespOrchestratorSnapshot Snapshot
        {
            get
            {
                lock (gate)
                {
                    return snapshot;
                }
            }
        }

        public long ReadsStarted => Interlocked.Read(ref readsStarted);

        public long AppliedRead
        {
            get
            {
                lock (gate)
                {
                    return appliedRead;
                }
            }
        }

        public TimeSpan? SinceLastSuccess
        {
            get
            {
                lock (gate)
                {
                    var now = clock.MonotonicMilliseconds;

                    if (snapshotReadAt == null
                        || lastSuccess == null
                        || now - snapshotReadAt.Value > (leaseSeconds - StaleMarginSeconds) * 1000L)
                    {
                        return null;
                    }

                    return TimeSpan.FromMilliseconds(now - lastSuccess.Value);
                }
            }
        }

        public async Task<bool> RenewAsync(bool probeAlive, CancellationToken token)
        {
            await leaseGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                var sentAt = clock.MonotonicMilliseconds;

                if (IsClosed
                    || !probeAlive
                    || (Election.HoldsValidLease && sentAt - lastRenewed < RenewIntervalMilliseconds))
                {
                    return false;
                }

                var held = Election.LeaseId;

                if (!await Election.RenewAsync(token).ConfigureAwait(false))
                {
                    return held != Election.LeaseId;
                }

                lastRenewed = sentAt;
                EverLeased = true;
                Succeeded(sentAt);
                await Election.CampaignAsync(token).ConfigureAwait(false);

                return held != Election.LeaseId;
            }
            finally
            {
                leaseGate.Release();
            }
        }

        public async Task CampaignAsync(CancellationToken token)
        {
            await leaseGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                if (!IsClosed)
                {
                    await Election.CampaignAsync(token).ConfigureAwait(false);
                }
            }
            finally
            {
                leaseGate.Release();
            }
        }

        public async Task ReadAsync(CancellationToken token)
        {
            var read = Interlocked.Increment(ref readsStarted);
            long writesBefore;

            lock (gate)
            {
                writesBefore = writes;
            }

            var sentAt = clock.MonotonicMilliseconds;
            var result = await store.ReadAsync(token).ConfigureAwait(false);

            lock (gate)
            {
                if (writes != writesBefore || read <= appliedRead)
                {
                    return;
                }

                snapshot = result;
                snapshotReadAt = sentAt;
                appliedRead = read;
                Succeeded(sentAt);
            }

            if (result.Revision >= Election.Term)
            {
                Election.Observe(result.Leader);
            }
        }

        public async Task SampleHealthAsync(CancellationToken token)
        {
            var sentAt = clock.MonotonicMilliseconds;
            var members = await gateway.HealthyMembersAsync(token).ConfigureAwait(false);

            HealthyMembers = members.Count;
            HealthSampledAt = sentAt;
        }

        public async Task PublishAsync(long leaseId, RespObserverReport report, CancellationToken token)
        {
            var sentAt = clock.MonotonicMilliseconds;
            await store.PublishObservationAsync(instance, leaseId, report, token).ConfigureAwait(false);
            Succeeded(sentAt);
        }

        public async Task<RespOrchestratorSnapshot> TryWriteStateAsync(RespOrchestratorSnapshot basis, long? term,
            RespOrchestratorState state, CancellationToken token)
        {
            var sentAt = clock.MonotonicMilliseconds;
            var revision = await store.TryWriteStateAsync(basis.StateModRevision, term, state, token)
                .ConfigureAwait(false);
            Succeeded(sentAt);

            if (revision == null)
            {
                return null;
            }

            lock (gate)
            {
                writes++;
                snapshot = basis with { State = state, StateModRevision = revision.Value };

                return snapshot;
            }
        }

        public Task ClearDepartedAsync(string departed, CancellationToken token)
        {
            return store.ClearDepartedAsync(departed, token);
        }

        public IAsyncEnumerable<EtcdWatchEvent> WatchAsync(long startRevision, CancellationToken token)
        {
            return store.WatchAsync(startRevision, token);
        }

        public async Task LeaveAsync(bool departed, CancellationToken token)
        {
            await leaseGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                if (IsClosed)
                {
                    return;
                }

                IsClosed = true;
                await lifetime.CancelAsync().ConfigureAwait(false);

                if (departed && EverLeased)
                {
                    try
                    {
                        await store.MarkDepartedAsync(instance, clock.UtcNow, token).ConfigureAwait(false);
                    }
                    // codeql[cs/empty-catch-block]
                    catch (EtcdUnavailableException)
                    {
                    }
                }

                try
                {
                    await Election.ReleaseAsync(token).ConfigureAwait(false);
                }
                // codeql[cs/empty-catch-block]
                catch (EtcdUnavailableException)
                {
                }
            }
            finally
            {
                leaseGate.Release();
            }
        }

        public void Dispose()
        {
            IsClosed = true;
            lifetime.Cancel();
            lifetime.Dispose();
            gateway.Dispose();
        }

        private void Succeeded(long sentAt)
        {
            lock (gate)
            {
                lastSuccess = Math.Max(lastSuccess ?? sentAt, sentAt);
            }
        }
    }
}