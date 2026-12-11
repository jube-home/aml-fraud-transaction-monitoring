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
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator
{
    public sealed class RespOrchestratorWindowTracker(IRespOrchestratorClock clock)
    {
        private const int AttemptExpiryMilliseconds = 15000;

        private readonly Dictionary<(RespPlannedActionKind Kind, RespNodeEndpoint Endpoint), (long At, int Count,
            string NodeKey)> attempts = new();

        private readonly Dictionary<RespOrchestratorEventType, long> events = new();
        private readonly Dictionary<RespOrchestratorWithheldReason, long> withheld = new();
        private (string Entry, long Since)? abandoned;
        private long? failoverConditions;
        private (string NodeKey, long Since)? followedUnreachable;
        private long? formationConditions;
        private ((string Target, long Ticks) Key, long Since)? intent;
        private ((string Target, long Ticks) Key, long At)? issued;
        private (string Entry, long Since)? lastFailover;
        private long? lastMaintenance;
        private long? noOwner;
        private (string NodeKey, string Endpoint) primary;
        private long? primaryUnreachable;
        private DateTime primaryUnreachableUtc;
        private long? splitOwnership;
        private bool intentFirstSight;

        public long? LastPrimaryOffset { get; private set; }
        public TimeSpan? PrimaryUnreachableFor => Since(primaryUnreachable);
        public DateTime? PrimaryUnreachableSinceUtc => primaryUnreachable == null ? null : primaryUnreachableUtc;
        public TimeSpan? FollowedUnreachableFor => Since(followedUnreachable?.Since);
        public TimeSpan? IntentSeenFor => intentFirstSight ? null : Since(intent?.Since);

        public void Observe(RespTopologyObservation observation, RespOrchestratorState state)
        {
            var now = clock.MonotonicMilliseconds;
            var current = (state?.PrimaryNodeKey, state?.PrimaryEndpoint);

            if (current != primary)
            {
                primary = current;
                primaryUnreachable = null;
                LastPrimaryOffset = null;
                attempts.Clear();
            }

            var statePrimary = RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state);

            if (RespOrchestratorQuorumEvaluator.HasPrimary(state) && statePrimary == null)
            {
                if (primaryUnreachable == null)
                {
                    primaryUnreachable = now;
                    primaryUnreachableUtc = clock.UtcNow;
                }
            }
            else
            {
                primaryUnreachable = null;
            }

            if (statePrimary is { IsPrimary: true, ReplicationOffset: not null })
            {
                LastPrimaryOffset = statePrimary.ReplicationOffset;
            }

            var followed = RespOrchestratorQuorumEvaluator.FollowedNodeKey(observation, state);

            if (followed == null || RespOrchestratorQuorumEvaluator.IsReachable(observation, followed))
            {
                followedUnreachable = null;
            }
            else if (followedUnreachable?.NodeKey != followed)
            {
                followedUnreachable = (followed, now);
            }

            abandoned = Entry(abandoned, state?.AbandonedEntry, now);
            lastFailover = Entry(lastFailover, state?.LastFailoverEntry, now);
            Intent(state?.Intent, now);
        }

        public RespLocalWindows Current()
        {
            var now = clock.MonotonicMilliseconds;

            foreach (var expired in attempts.Where(item => now - item.Value.At >= AttemptExpiryMilliseconds)
                         .Select(item => item.Key).ToList())
            {
                attempts.Remove(expired);
            }

            return new RespLocalWindows
            {
                PrimaryUnreachableFor = PrimaryUnreachableFor,
                FailoverConditionsMetFor = Since(failoverConditions),
                FormationConditionsMetFor = Since(formationConditions),
                SplitOwnershipFor = Since(splitOwnership),
                LastPrimaryOffset = LastPrimaryOffset,
                NoOwnerFor = Since(noOwner),
                IntentSeenFor = IntentSeenFor,
                FollowedUnreachableFor = FollowedUnreachableFor,
                AbandonedSeenEntry = abandoned?.Entry,
                AbandonedSeenFor = Since(abandoned?.Since),
                LastFailoverSeenEntry = lastFailover?.Entry,
                LastFailoverSeenFor = Since(lastFailover?.Since),
                SinceLastMaintenanceAction = Since(lastMaintenance),
                MaintenanceAttempts =
                [
                    .. attempts.Select(item => new RespActionAttempt
                    {
                        Kind = item.Key.Kind,
                        NodeEndpoint = item.Key.Endpoint,
                        NodeKey = item.Value.NodeKey,
                        Attempts = item.Value.Count,
                        SinceLastAttempt = TimeSpan.FromMilliseconds(now - item.Value.At)
                    })
                ],
                SinceWithheldReported =
                    withheld.ToDictionary(item => item.Key, item => TimeSpan.FromMilliseconds(now - item.Value)),
                SinceEventReported =
                    events.ToDictionary(item => item.Key, item => TimeSpan.FromMilliseconds(now - item.Value))
            };
        }

        public void Planned(RespPlannedAction action)
        {
            var now = clock.MonotonicMilliseconds;

            failoverConditions = action.FailoverConditionsMet ? failoverConditions ?? now : null;
            formationConditions = action.FormationConditionsMet ? formationConditions ?? now : null;
            splitOwnership = action.SplitOwnershipSeen ? splitOwnership ?? now : null;
            noOwner = action.NoOwnerSeen ? noOwner ?? now : null;
        }

        public void Reported(RespOrchestratorEventType eventType, RespOrchestratorWithheldReason? reason)
        {
            if (eventType == RespOrchestratorEventType.FailoverWithheld && reason != null)
            {
                withheld[reason.Value] = clock.MonotonicMilliseconds;

                return;
            }

            events[eventType] = clock.MonotonicMilliseconds;
        }

        public void Attempted(RespPlannedAction action)
        {
            var now = clock.MonotonicMilliseconds;
            var key = (action.Kind, action.NodeEndpoint);
            var count = attempts.TryGetValue(key, out var previous) ? previous.Count : 0;

            attempts[key] = (now, count + 1, action.NodeKey);
            lastMaintenance = now;
        }

        public void IntentWritten(RespFailoverIntent written)
        {
            intent = (Key(written), clock.MonotonicMilliseconds);
            intentFirstSight = false;
        }

        public void Issued(RespFailoverIntent command)
        {
            issued = (Key(command), clock.MonotonicMilliseconds);
        }

        public bool MayRetry(RespFailoverIntent retried, string instance, TimeSpan spacing)
        {
            if (issued is { } last && last.Key == Key(retried))
            {
                return clock.MonotonicMilliseconds - last.At >= spacing.TotalMilliseconds;
            }

            return retried.ByInstance == instance || IntentSeenFor >= spacing;
        }

        public void Interrupted()
        {
            primaryUnreachable = null;
            followedUnreachable = null;
            failoverConditions = null;
            formationConditions = null;
            splitOwnership = null;
            noOwner = null;
        }

        private void Intent(RespFailoverIntent current, long now)
        {
            intentFirstSight = false;

            if (current == null)
            {
                intent = null;
            }
            else if (intent?.Key != Key(current))
            {
                intent = (Key(current), now);
                intentFirstSight = true;
            }
        }

        private TimeSpan? Since(long? start)
        {
            return start == null ? null : TimeSpan.FromMilliseconds(clock.MonotonicMilliseconds - start.Value);
        }

        private static (string Entry, long Since)? Entry((string Entry, long Since)? seen, string entry, long now)
        {
            if (entry == null)
            {
                return null;
            }

            return seen?.Entry == entry ? seen : (entry, now);
        }

        private static (string Target, long Ticks) Key(RespFailoverIntent value)
        {
            return (value.TargetNodeKey, value.IssuedUtc.Ticks);
        }
    }
}
