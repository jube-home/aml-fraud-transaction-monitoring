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

using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Cache.Orchestrator.Etcd
{
    public sealed class EtcdLeaderElection
    {
        private const int DeadlineMarginSeconds = 2;

        private readonly IRespOrchestratorClock clock;
        private readonly IEtcdGateway gateway;
        private readonly Lock gate = new();
        private readonly string instance;
        private readonly int leaseSeconds;
        private readonly IRespOrchestratorStore store;
        private long deadline;
        private CancellationTokenSource leadership;
        private long leaseId;
        private long? term;

        public EtcdLeaderElection(IEtcdGateway gateway, IRespOrchestratorStore store, IRespOrchestratorClock clock,
            string instance, int leaseSeconds)
        {
            ArgumentNullException.ThrowIfNull(gateway);
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(clock);
            ArgumentException.ThrowIfNullOrWhiteSpace(instance);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(leaseSeconds, DeadlineMarginSeconds);

            this.gateway = gateway;
            this.store = store;
            this.clock = clock;
            this.instance = instance;
            this.leaseSeconds = leaseSeconds;
        }

        public bool HoldsValidLease
        {
            get
            {
                lock (gate)
                {
                    Evaluate();

                    return IsLeaseValid();
                }
            }
        }

        public long? LeaseId
        {
            get
            {
                lock (gate)
                {
                    Evaluate();

                    return IsLeaseValid() ? leaseId : null;
                }
            }
        }

        public bool IsLeader => Term.HasValue;

        public TimeSpan LeaseRemaining
        {
            get
            {
                lock (gate)
                {
                    Evaluate();

                    return IsLeaseValid()
                        ? TimeSpan.FromMilliseconds(deadline - clock.MonotonicMilliseconds)
                        : TimeSpan.Zero;
                }
            }
        }

        public long? Term
        {
            get
            {
                lock (gate)
                {
                    Evaluate();

                    return term;
                }
            }
        }

        public CancellationToken LeadershipToken
        {
            get
            {
                lock (gate)
                {
                    Evaluate();

                    return term.HasValue ? leadership.Token : new CancellationToken(true);
                }
            }
        }

        public async Task<bool> RenewAsync(CancellationToken token)
        {
            long renewing;

            lock (gate)
            {
                Evaluate();
                renewing = leaseId;
            }

            var sentAt = clock.MonotonicMilliseconds;

            if (renewing == 0)
            {
                var granted = await gateway.GrantLeaseAsync(leaseSeconds, token).ConfigureAwait(false);

                lock (gate)
                {
                    if (leaseId != 0)
                    {
                        return IsLeaseValid();
                    }

                    leaseId = granted;
                    deadline = DeadlineFrom(sentAt);

                    return IsLeaseValid();
                }
            }

            var alive = await gateway.KeepAliveAsync(renewing, token).ConfigureAwait(false);

            lock (gate)
            {
                Evaluate();

                if (leaseId != renewing)
                {
                    return IsLeaseValid();
                }

                if (!alive)
                {
                    Forget();

                    return false;
                }

                deadline = Math.Max(deadline, DeadlineFrom(sentAt));
                ArmLeadershipTimer();

                return IsLeaseValid();
            }
        }

        public async Task<bool> CampaignAsync(CancellationToken token)
        {
            long campaigning;

            lock (gate)
            {
                Evaluate();

                if (!IsLeaseValid())
                {
                    return false;
                }

                campaigning = leaseId;
            }

            var holder = await store.TryAcquireLeaderAsync(instance, campaigning, clock.UtcNow, token)
                .ConfigureAwait(false);

            lock (gate)
            {
                Evaluate();

                if (leaseId != campaigning || !IsLeaseValid())
                {
                    return false;
                }

                if (holder == null || holder.LeaseId != campaigning || holder.Term <= 0)
                {
                    DropLeadership();

                    return false;
                }

                if (term == holder.Term)
                {
                    return true;
                }

                DropLeadership();
                term = holder.Term;
                leadership = new CancellationTokenSource();
                ArmLeadershipTimer();

                return true;
            }
        }

        public void Observe(RespLeaderRecord leader)
        {
            lock (gate)
            {
                Evaluate();

                if (term.HasValue && (leader == null || leader.LeaseId != leaseId || leader.Term != term.Value))
                {
                    DropLeadership();
                }
            }
        }

        public async Task ReleaseAsync(CancellationToken token)
        {
            long releasing;
            long? releasingTerm;

            lock (gate)
            {
                releasing = leaseId;
                releasingTerm = term;
                Forget();
            }

            if (releasing != 0)
            {
                await store.ReleaseAsync(instance, releasing, releasingTerm, token).ConfigureAwait(false);
            }
        }

        private long DeadlineFrom(long sentAt)
        {
            return sentAt + (leaseSeconds - DeadlineMarginSeconds) * 1000L;
        }

        private bool IsLeaseValid()
        {
            return leaseId != 0 && clock.MonotonicMilliseconds < deadline;
        }

        private void Evaluate()
        {
            if (term.HasValue && (!IsLeaseValid() || leadership.IsCancellationRequested))
            {
                DropLeadership();
            }
        }

        private void ArmLeadershipTimer()
        {
            if (!term.HasValue)
            {
                return;
            }

            leadership.CancelAfter(TimeSpan.FromMilliseconds(Math.Max(0, deadline - clock.MonotonicMilliseconds)));
        }

        private void DropLeadership()
        {
            var dropped = leadership;
            leadership = null;
            term = null;
            dropped?.Cancel();
        }

        private void Forget()
        {
            leaseId = 0;
            deadline = 0;
            DropLeadership();
        }
    }
}
