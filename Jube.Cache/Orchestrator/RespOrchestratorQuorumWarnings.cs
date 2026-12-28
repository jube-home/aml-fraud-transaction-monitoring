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
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator
{
    public static class RespOrchestratorQuorumWarnings
    {
        private const string Prefix = "Cache RESP orchestrator: ";
        private const int LeaderlessLeasePeriods = 2;
        private static readonly TimeSpan lagHold = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan settleHold = TimeSpan.FromSeconds(10);

        public static RespQuorumWarningResult Evaluate(RespQuorumEvaluation previous, RespQuorumEvaluation current,
            RespQuorumWarningHistory history, RespOrchestratorSettings settings, DateTime utcNow)
        {
            var before = history?.Entries ?? new RespQuorumWarningHistory().Entries;
            var entries = new Dictionary<RespQuorumCondition, RespQuorumWarningHistoryEntry>();
            var instance = new List<RespQuorumWarning>();
            var leader = new List<RespQuorumWarning>();
            var context = new RespQuorumWarningContext(before, entries, settings, utcNow);

            var managed = current.TopologyKindId is RespOrchestratorTopologyKind.GarnetCluster
                or RespOrchestratorTopologyKind.RedisReplication;
            var running = current is
            {
                Enabled: true, ModeId: RespOrchestratorMode.Act or RespOrchestratorMode.ObserveOnly
            };

            Track(RespQuorumCondition.SwitchedOff,
                !current.Enabled && managed ? RespOrchestratorQuorumState.Lost : RespOrchestratorQuorumState.Healthy,
                TimeSpan.Zero, null, RespOrchestratorEventType.DisabledOnInstance,
                "RESP high availability is switched off on this instance", instance, context);

            Track(RespQuorumCondition.ExternalManager,
                current.ModeId == RespOrchestratorMode.Refused
                    ? RespOrchestratorQuorumState.Lost
                    : RespOrchestratorQuorumState.Healthy,
                TimeSpan.Zero, null, RespOrchestratorEventType.ExternalManagerDetected,
                "an external manager is present, so no command is issued", instance, context);

            if (!running)
            {
                return new RespQuorumWarningResult
                {
                    ThisInstance = instance,
                    LeaderOnly = leader,
                    History = new RespQuorumWarningHistory { Entries = entries }
                };
            }

            TrackInstance(current, instance, context);

            if (current is { IsLeader: true, EtcdReachable: true })
            {
                TrackLeader(previous, current, leader, context);
            }

            return new RespQuorumWarningResult
            {
                ThisInstance = instance,
                LeaderOnly = leader,
                History = new RespQuorumWarningHistory { Entries = entries }
            };
        }

        private static void TrackInstance(RespQuorumEvaluation current, List<RespQuorumWarning> warnings,
            RespQuorumWarningContext context)
        {
            var etcd = RespOrchestratorQuorumEvaluator.EtcdState(current);
            var etcdDetail = current.EtcdMembersHealthy * 2 > current.EtcdMembersConfigured
                ? "this instance cannot reach etcd"
                : Text(
                    $"etcd has no quorum from this instance, {current.EtcdMembersHealthy} of {current.EtcdMembersConfigured} members healthy");

            Track(RespQuorumCondition.EtcdLost,
                etcd == RespOrchestratorQuorumState.Lost ? etcd : RespOrchestratorQuorumState.Healthy,
                TimeSpan.Zero, RespOrchestratorQuorumParty.Etcd, null, etcdDetail, warnings, context);

            if (!current.EtcdReachable)
            {
                Carry(RespQuorumCondition.NoLeader, context);
                Carry(RespQuorumCondition.PrimaryUnreachableHere, context);
                return;
            }

            Track(RespQuorumCondition.NoLeader,
                current.LeaderInstance == null
                    ? RespOrchestratorQuorumState.Lost
                    : RespOrchestratorQuorumState.Healthy,
                TimeSpan.FromSeconds(LeaderlessLeasePeriods * context.Settings.LeaseSeconds),
                RespOrchestratorQuorumParty.Leader, null, "no leader has existed for two lease periods", warnings,
                context);

            var aloneInNotReaching = !current.PrimaryReachable
                                     && current.PrimaryEndpoint != null
                                     && current.ObserversLive > current.ObserversReportingPrimaryUnreachable
                                     && !RespOrchestratorQuorumEvaluator.VoteCarried(current);

            Track(RespQuorumCondition.PrimaryUnreachableHere,
                aloneInNotReaching ? RespOrchestratorQuorumState.Degraded : RespOrchestratorQuorumState.Healthy,
                TimeSpan.FromMilliseconds(context.Settings.SilentConfirmMilliseconds), null, null,
                Text($"this instance cannot reach the primary {current.PrimaryEndpoint} while other observers can"),
                warnings, context);
        }

        private static void TrackLeader(RespQuorumEvaluation previous, RespQuorumEvaluation current,
            List<RespQuorumWarning> warnings,
            RespQuorumWarningContext context)
        {
            var etcd = RespOrchestratorQuorumEvaluator.EtcdState(current);

            if (etcd != RespOrchestratorQuorumState.Lost)
            {
                Track(RespQuorumCondition.EtcdDegraded, etcd, TimeSpan.Zero, RespOrchestratorQuorumParty.Etcd, null,
                    Text($"etcd members healthy {current.EtcdMembersHealthy} of {current.EtcdMembersConfigured}"),
                    warnings, context);
            }

            var unformed = current is { PrimaryEndpoint: null, PrimaryRoleLost: false };

            Track(RespQuorumCondition.ObserverQuorum, RespOrchestratorQuorumEvaluator.ObserverState(current),
                TimeSpan.Zero, RespOrchestratorQuorumParty.Observers, null,
                Text(
                    $"observers live {current.ObserversLive} of a roster of {current.ObserverRoster}, {current.ObserverQuorumRequired} required"),
                warnings, context, current.ObserversLive == current.ObserverRoster);

            Track(RespQuorumCondition.Redundancy, RespOrchestratorQuorumEvaluator.RedundancyState(current),
                TimeSpan.Zero, RespOrchestratorQuorumParty.Redundancy, null,
                Text(
                    $"redundancy {current.RedundancyId}, {current.ReplicasAttached} replicas attached of {current.NodesConfigured} nodes"),
                warnings, context, unformed);

            Track(RespQuorumCondition.PrimaryRoleLost,
                current.PrimaryRoleLost ? RespOrchestratorQuorumState.Lost : RespOrchestratorQuorumState.Healthy,
                TimeSpan.Zero, null, null, "no node holds the primary role", warnings, context);

            TrackCandidate(current, warnings, context);

            if (current.MaximumReplicaLagBytes is { } lag)
            {
                Track(RespQuorumCondition.ReplicaLagging,
                    lag > context.Settings.ReplicaLagWarnBytes
                        ? RespOrchestratorQuorumState.Degraded
                        : RespOrchestratorQuorumState.Healthy,
                    lagHold, RespOrchestratorQuorumParty.Redundancy, RespOrchestratorEventType.ReplicaLagging,
                    Text($"a replica lags the primary by {lag} bytes"), warnings, context);
            }
            else
            {
                Carry(RespQuorumCondition.ReplicaLagging, context);
            }

            var vanished = previous?.RosterInstances
                .Except(current.RosterInstances)
                .Except(current.DepartedInstances)
                .ToList();

            if (vanished is { Count: > 0 })
            {
                warnings.Add(new RespQuorumWarning
                {
                    Condition = RespQuorumCondition.RosterShrunk,
                    EventTypeId = RespOrchestratorEventType.RosterShrunk,
                    PartyId = RespOrchestratorQuorumParty.Observers,
                    Message = Prefix + "the observer roster shrank without notice, losing "
                                     + string.Join(", ", vanished)
                });
            }
        }

        private static void TrackCandidate(RespQuorumEvaluation current, List<RespQuorumWarning> warnings,
            RespQuorumWarningContext context)
        {
            var serving = current.RedundancyId != RespOrchestratorRedundancy.NoPrimary;
            var missing = current.CandidateEndpoint == null;
            var spokenByRedundancy = current.RedundancyId == RespOrchestratorRedundancy.None;

            if (current.PrimaryEndpoint == null || current.PromotionInFlight || (missing && spokenByRedundancy))
            {
                Carry(RespQuorumCondition.NoCandidate, context);

                return;
            }

            Track(RespQuorumCondition.NoCandidate,
                missing ? RespOrchestratorQuorumState.Lost : RespOrchestratorQuorumState.Healthy,
                serving ? TimeSpan.FromMilliseconds(context.Settings.SilentConfirmMilliseconds) : TimeSpan.Zero,
                RespOrchestratorQuorumParty.StoreWitnesses, null, "there is no failover candidate", warnings, context);
        }

        private static void Track(RespQuorumCondition condition, RespOrchestratorQuorumState state, TimeSpan hold,
            RespOrchestratorQuorumParty? party, RespOrchestratorEventType? eventType, string detail,
            List<RespQuorumWarning> warnings,
            RespQuorumWarningContext context, bool assembling = false)
        {
            context.Before.TryGetValue(condition, out var entry);

            if (state == RespOrchestratorQuorumState.Healthy)
            {
                if (entry?.LastWarnedUtc != null)
                {
                    warnings.Add(new RespQuorumWarning
                    {
                        Condition = condition,
                        IsRecovery = true,
                        EventTypeId = party == null ? null : RespOrchestratorEventType.QuorumRestored,
                        PartyId = party,
                        Message = Prefix + "recovered from " + condition
                    });
                }

                return;
            }

            var since = entry?.SinceUtc ?? context.UtcNow;
            var warned = entry?.LastWarnedUtc != null;
            // codeql[cs/constant-condition]
            var stillAssembling = !warned && (entry?.Assembling ?? assembling);
            var improvedSince = warned && state < entry.State
                ? entry.ImprovedSinceUtc ?? context.UtcNow
                : (DateTime?)null;
            var settling = improvedSince != null && context.UtcNow - improvedSince < settleHold;
            var transition = !warned || (entry.State != state && !settling);
            var reminder = warned && entry.State == state
                                  && context.UtcNow - entry.LastWarnedUtc
                                  >= TimeSpan.FromSeconds(context.Settings.QuorumWarnRepeatSeconds);
            var due = context.UtcNow - since >= (stillAssembling ? settleHold : hold) && (transition || reminder);

            if (due)
            {
                var transitionEvent = eventType ?? (party == null
                    ? null
                    : state == RespOrchestratorQuorumState.Lost
                        ? RespOrchestratorEventType.QuorumLost
                        : RespOrchestratorEventType.QuorumDegraded);

                warnings.Add(new RespQuorumWarning
                {
                    Condition = condition,
                    EventTypeId = transition ? transitionEvent : null,
                    PartyId = party,
                    Message = Prefix + detail
                });
            }

            context.Entries[condition] = new RespQuorumWarningHistoryEntry
            {
                State = settling ? entry.State : state,
                SinceUtc = since,
                LastWarnedUtc = due ? context.UtcNow : entry?.LastWarnedUtc,
                Assembling = stillAssembling && !due,
                ImprovedSinceUtc = settling ? improvedSince : null
            };
        }

        private static void Carry(RespQuorumCondition condition,
            RespQuorumWarningContext context)
        {
            if (context.Before.TryGetValue(condition, out var entry))
            {
                context.Entries[condition] = entry;
            }
        }

        private static string Text(FormattableString text)
        {
            return text.ToString(CultureInfo.InvariantCulture);
        }
    }
}