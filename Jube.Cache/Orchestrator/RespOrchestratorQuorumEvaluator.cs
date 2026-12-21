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

using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator
{
    public static class RespOrchestratorQuorumEvaluator
    {
        private const int RosterRefreshesPerRetention = 4;

        public static RespQuorumEvaluation Evaluate(RespQuorumInputs inputs, RespOrchestratorSettings settings,
            DateTime utcNow)
        {
            var observation = inputs.Observation ?? new RespTopologyObservation();
            var snapshot = inputs.Snapshot ?? new RespOrchestratorSnapshot();
            var state = snapshot.State;

            var etcdReachable = settings.Enabled && IsEtcdReachable(inputs.SinceLastEtcdSuccess, settings);
            var membersConfigured = settings.EtcdEndpoints?.Count ?? 0;
            var membersHealthy = settings.Enabled ? inputs.EtcdMembersHealthy : 0;

            var roster = Roster(snapshot);
            var live = etcdReachable ? snapshot.Observers.Count : 0;
            var votes = etcdReachable ? Votes(snapshot, FollowedNodeKey(observation, state)) : [];
            var rosterLost = HasPrimary(state) && state.Roster.Count == 0 && live > 0;
            var degraded = (rosterLost || live * 2 <= roster.Count)
                           && live >= Math.Max(1, settings.MinimumObservers)
                           && !settings.StrictObserverQuorum;
            var majority = Math.Max(roster.Count / 2 + 1, settings.MinimumObservers);
            var required = degraded ? live : majority;
            var observerQuorumMet = etcdReachable && live >= Math.Max(1, required)
                                                  && !(rosterLost && settings.StrictObserverQuorum);

            var primary = PrimaryNode(observation, state) ?? SolePrimary(observation, state);
            var primaryNodeKey = HasPrimary(state) ? state.PrimaryNodeKey : primary?.NodeKey;
            var replicas = Replicas(observation, primaryNodeKey);
            var attached = replicas.Count(replica => replica.PrimaryLinkUp == true);

            var evaluation = new RespQuorumEvaluation
            {
                CreatedDate = utcNow,
                Instance = settings.InstanceName,
                ClusterName = settings.ClusterName,
                Enabled = settings.Enabled,
                TopologyKindId = observation.TopologyKind,
                ModeId = observation.Mode,
                IsLeader = etcdReachable && inputs.IsLeader,
                LeaderInstance = etcdReachable ? snapshot.Leader?.Instance : null,
                Term = etcdReachable ? snapshot.Leader?.Term : null,
                EtcdReachable = etcdReachable,
                EtcdMembersConfigured = membersConfigured,
                EtcdMembersHealthy = membersHealthy,
                EtcdQuorumMet = etcdReachable && membersHealthy * 2 > membersConfigured,
                ObserverRoster = roster.Count,
                ObserversLive = live,
                ObserverQuorumRequired = Math.Max(1, required),
                ObserverQuorumBasisId = etcdReachable && degraded
                    ? RespOrchestratorQuorumBasis.Degraded
                    : RespOrchestratorQuorumBasis.Roster,
                ObserverQuorumMet = observerQuorumMet,
                ObserversReportingPrimaryUnreachable = votes.Count,
                PrimaryEndpoint = HasPrimary(state) ? state.PrimaryEndpoint : primary?.Endpoint.ToString(),
                PrimaryReachable = primary != null,
                EvidenceId = Evidence(votes),
                NodesConfigured = observation.Nodes.Count,
                NodesReachable = observation.Nodes.Count(node => node.Reachable),
                ReplicasAttached = attached,
                RedundancyId = Redundancy(primary is { IsPrimary: true }, attached, observation.Nodes.Count),
                PrimaryRoleLost = IsPrimaryRoleLost(observation, state),
                PromotionInFlight = state?.Intent != null,
                MaximumReplicaLagBytes = MaximumLag(primary, replicas),
                CandidateEndpoint = SelectCandidate(observation, primaryNodeKey,
                        primary is { IsPrimary: true } ? primary.ReplicationOffset : inputs.LastPrimaryOffset)?.Endpoint
                    .ToString(),
                RosterInstances = roster,
                DepartedInstances =
                [
                    .. snapshot.Departed.Where(instance => !snapshot.Observers.ContainsKey(instance))
                ]
            };

            return evaluation with
            {
                QuorumStateId = OverallState(evaluation, replicas)
            };
        }

        public static bool VoteCarried(RespQuorumEvaluation evaluation)
        {
            return evaluation is { EtcdReachable: true, ObserverQuorumMet: true }
                   && evaluation.ObserversReportingPrimaryUnreachable >= evaluation.ObserverQuorumRequired;
        }

        public static RespOrchestratorQuorumState EtcdState(RespQuorumEvaluation evaluation)
        {
            if (!evaluation.EtcdQuorumMet)
            {
                return RespOrchestratorQuorumState.Lost;
            }

            return evaluation.EtcdMembersHealthy < evaluation.EtcdMembersConfigured
                ? RespOrchestratorQuorumState.Degraded
                : RespOrchestratorQuorumState.Healthy;
        }

        public static RespOrchestratorQuorumState ObserverState(RespQuorumEvaluation evaluation)
        {
            if (!evaluation.ObserverQuorumMet)
            {
                return RespOrchestratorQuorumState.Lost;
            }

            return evaluation.ObserverQuorumBasisId == RespOrchestratorQuorumBasis.Degraded
                ? RespOrchestratorQuorumState.Degraded
                : RespOrchestratorQuorumState.Healthy;
        }

        public static RespOrchestratorQuorumState RedundancyState(RespQuorumEvaluation evaluation)
        {
            return evaluation.RedundancyId switch
            {
                RespOrchestratorRedundancy.Full => RespOrchestratorQuorumState.Healthy,
                RespOrchestratorRedundancy.Degraded => RespOrchestratorQuorumState.Degraded,
                _ => RespOrchestratorQuorumState.Lost
            };
        }

        public static bool StateChanged(RespQuorumEvaluation previous, RespQuorumEvaluation current)
        {
            return previous == null
                   || previous.Enabled != current.Enabled
                   || previous.ModeId != current.ModeId
                   || previous.IsLeader != current.IsLeader
                   || previous.LeaderInstance != current.LeaderInstance
                   || previous.EtcdReachable != current.EtcdReachable
                   || EtcdState(previous) != EtcdState(current)
                   || ObserverState(previous) != ObserverState(current)
                   || previous.ObserverQuorumBasisId != current.ObserverQuorumBasisId
                   || previous.ObserverRoster != current.ObserverRoster
                   || previous.PrimaryReachable != current.PrimaryReachable
                   || previous.PrimaryEndpoint != current.PrimaryEndpoint
                   || previous.EvidenceId != current.EvidenceId
                   || previous.RedundancyId != current.RedundancyId
                   || previous.PrimaryRoleLost != current.PrimaryRoleLost
                   || previous.QuorumStateId != current.QuorumStateId;
        }

        public static IReadOnlyDictionary<string, DateTime> NextRoster(RespOrchestratorSnapshot snapshot,
            RespOrchestratorSettings settings, DateTime utcNow)
        {
            var next = new Dictionary<string, DateTime>(StringComparer.Ordinal);
            var retention = TimeSpan.FromSeconds(settings.RosterRetentionSeconds);
            var mayExpire = snapshot.Leader != null
                            && utcNow - snapshot.Leader.AcquiredUtc >= TimeSpan.FromSeconds(settings.LeaseSeconds);

            foreach (var (instance, lastSeen) in snapshot.State?.Roster ?? new Dictionary<string, DateTime>())
            {
                if (!snapshot.Departed.Contains(instance) && (!mayExpire || utcNow - lastSeen < retention))
                {
                    next[instance] = lastSeen;
                }
            }

            foreach (var instance in snapshot.Observers.Keys)
            {
                next[instance] = utcNow;
            }

            return next;
        }

        public static bool RosterNeedsWrite(IReadOnlyDictionary<string, DateTime> current,
            IReadOnlyDictionary<string, DateTime> next, RespOrchestratorSettings settings)
        {
            if (current == null || current.Count != next.Count)
            {
                return true;
            }

            var refresh = TimeSpan.FromSeconds((double)settings.RosterRetentionSeconds / RosterRefreshesPerRetention);

            return next.Any(member => !current.TryGetValue(member.Key, out var lastSeen)
                                      || member.Value - lastSeen >= refresh);
        }

        public static RespObserverReport BuildReport(RespTopologyObservation observation, RespOrchestratorState state,
            DateTime? unreachableSinceUtc, DateTime utcNow)
        {
            var reachable = PrimaryNode(observation, state) != null;
            var replicas = Replicas(observation, state?.PrimaryNodeKey);
            var linksDown = replicas.Count(replica => replica.PrimaryLinkUp == false);
            var evidence = !reachable && HasPrimary(state) ? EvidenceFrom(replicas) : null;
            var followed = FollowedNodeKey(observation, state);
            var followedReachable = followed != null && IsReachable(observation, followed);

            return new RespObserverReport
            {
                PrimaryNodeKey = state?.PrimaryNodeKey,
                PrimaryReachable = reachable,
                EvidenceId = evidence,
                UnreachableSinceUtc = evidence == null ? null : unreachableSinceUtc,
                ReplicaLinksDown = linksDown,
                ReplicasReachable = replicas.Count,
                ReachableEndpoints =
                [
                    .. observation.Nodes.Where(node => node.Reachable).Select(node => node.Endpoint.ToString())
                ],
                FollowedNodeKey = followed,
                FollowedReachable = followedReachable,
                FollowedEvidenceId = followed == null || followedReachable
                    ? null
                    : EvidenceFrom(Replicas(observation, followed)),
                ReportedUtc = utcNow
            };
        }

        public static bool HasPrimary(RespOrchestratorState state)
        {
            return !string.IsNullOrEmpty(state?.PrimaryNodeKey);
        }

        public static RespNodeObservation PrimaryNode(RespTopologyObservation observation, RespOrchestratorState state)
        {
            return HasPrimary(state)
                ? observation.Nodes.FirstOrDefault(node => node.Reachable
                                                           && node.NodeKey == state.PrimaryNodeKey
                                                           && IsAt(node, state.PrimaryEndpoint))
                : null;
        }

        public static string FollowedNodeKey(RespTopologyObservation observation, RespOrchestratorState state)
        {
            return PrimaryNode(observation, state) is { IsPrimary: false } demoted ? demoted.PrimaryNodeKey : null;
        }

        public static bool IsReachable(RespTopologyObservation observation, string nodeKey)
        {
            return observation.Nodes.Any(node => node.Reachable && node.NodeKey == nodeKey);
        }

        public static bool IsSynchronised(RespNodeObservation node, long? lastPrimaryOffset)
        {
            return node.ReplicationOffset > 0 || (node.ReplicationOffset == 0 && lastPrimaryOffset == 0);
        }

        public static bool IsAt(RespNodeObservation node, string endpoint)
        {
            return string.Equals(node.Endpoint?.ToString(), endpoint, StringComparison.OrdinalIgnoreCase);
        }

        public static IReadOnlyList<RespNodeObservation> Replicas(RespTopologyObservation observation,
            string primaryNodeKey)
        {
            return string.IsNullOrEmpty(primaryNodeKey)
                ? []
                :
                [
                    .. observation.Nodes.Where(node => node.Reachable
                                                       && !node.IsPrimary
                                                       && node.NodeKey != primaryNodeKey
                                                       && node.PrimaryNodeKey == primaryNodeKey)
                ];
        }

        public static RespNodeObservation SelectCandidate(RespTopologyObservation observation, string primaryNodeKey,
            long? lastPrimaryOffset)
        {
            return Replicas(observation, primaryNodeKey)
                .Where(replica => IsSynchronised(replica, lastPrimaryOffset))
                .OrderByDescending(replica => replica.ReplicationOffset)
                .FirstOrDefault();
        }

        private static bool IsPrimaryRoleLost(RespTopologyObservation observation, RespOrchestratorState state)
        {
            var reachable = observation.Nodes.Where(node => node.Reachable).ToList();
            var owners = reachable.Count(node => node is { IsPrimary: true, OwnsData: true });

            if (HasPrimary(state))
            {
                return owners == 0 && PrimaryNode(observation, state) is { IsPrimary: false };
            }

            return reachable.Count > 0 && owners != 1
                                       && (owners > 1 || state is { Formed: true }
                                                      || reachable.Any(node => !node.IsPrimary));
        }

        private static RespNodeObservation SolePrimary(RespTopologyObservation observation, RespOrchestratorState state)
        {
            if (HasPrimary(state))
            {
                return null;
            }

            var owners = observation.Nodes
                .Where(node => node is { Reachable: true, IsPrimary: true, OwnsData: true })
                .ToList();

            return owners.Count == 1 ? owners[0] : null;
        }

        private static bool IsEtcdReachable(TimeSpan? sinceLastSuccess, RespOrchestratorSettings settings)
        {
            var window = TimeSpan.FromSeconds(settings.LeaseSeconds / 3d)
                         + TimeSpan.FromMilliseconds(settings.CommandTimeoutMilliseconds);

            return sinceLastSuccess <= window;
        }

        private static List<string> Roster(RespOrchestratorSnapshot snapshot)
        {
            return
            [
                .. (snapshot.State?.Roster.Keys ?? [])
                .Where(instance => !snapshot.Departed.Contains(instance))
                .Concat(snapshot.Observers.Keys)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
            ];
        }

        private static List<RespOrchestratorEvidence?> Votes(RespOrchestratorSnapshot snapshot, string followed)
        {
            if (!HasPrimary(snapshot.State))
            {
                return [];
            }

            return followed == null
                ?
                [
                    .. snapshot.Observers.Values.Where(report => !report.PrimaryReachable
                                                                 && report.PrimaryNodeKey ==
                                                                 snapshot.State.PrimaryNodeKey)
                        .Select(report => report.EvidenceId)
                ]
                :
                [
                    .. snapshot.Observers.Values.Where(report => !report.FollowedReachable
                                                                 && report.FollowedNodeKey == followed)
                        .Select(report => report.FollowedEvidenceId)
                ];
        }

        private static RespOrchestratorEvidence? Evidence(List<RespOrchestratorEvidence?> votes)
        {
            if (votes.Count == 0)
            {
                return null;
            }

            return votes.All(vote => vote == RespOrchestratorEvidence.Hard)
                ? RespOrchestratorEvidence.Hard
                : RespOrchestratorEvidence.Silent;
        }

        private static RespOrchestratorEvidence? EvidenceFrom(IReadOnlyList<RespNodeObservation> replicas)
        {
            return replicas.Count > 0 && replicas.All(replica => replica.PrimaryLinkUp == false)
                ? RespOrchestratorEvidence.Hard
                : RespOrchestratorEvidence.Silent;
        }

        private static RespOrchestratorRedundancy Redundancy(bool primaryReachable, int attached, int configured)
        {
            if (!primaryReachable)
            {
                return RespOrchestratorRedundancy.NoPrimary;
            }

            if (attached == 0)
            {
                return RespOrchestratorRedundancy.None;
            }

            return attached >= configured - 1
                ? RespOrchestratorRedundancy.Full
                : RespOrchestratorRedundancy.Degraded;
        }

        private static long? MaximumLag(RespNodeObservation primary, IReadOnlyList<RespNodeObservation> replicas)
        {
            if (primary?.ReplicationOffset == null)
            {
                return null;
            }

            return replicas
                .Where(replica => replica.ReplicationOffset != null)
                .Select(replica =>
                    (long?)Math.Max(0, primary.ReplicationOffset.Value - replica.ReplicationOffset!.Value))
                .Max();
        }

        private static RespOrchestratorQuorumState OverallState(RespQuorumEvaluation evaluation,
            IReadOnlyList<RespNodeObservation> replicas)
        {
            var witnesses = replicas.Count == 0
                ? RespOrchestratorQuorumState.Lost
                : replicas.Any(replica => replica.PrimaryLinkUp != true)
                    ? RespOrchestratorQuorumState.Degraded
                    : RespOrchestratorQuorumState.Healthy;

            var worst = Worst(witnesses, RedundancyState(evaluation));

            return evaluation is
            {
                Enabled: true, ModeId: RespOrchestratorMode.Act or RespOrchestratorMode.ObserveOnly
            }
                ? Worst(worst, Worst(EtcdState(evaluation), ObserverState(evaluation)))
                : worst;
        }

        private static RespOrchestratorQuorumState Worst(RespOrchestratorQuorumState first,
            RespOrchestratorQuorumState second)
        {
            return first > second ? first : second;
        }
    }
}