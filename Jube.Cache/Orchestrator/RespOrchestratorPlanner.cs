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
    public static class RespOrchestratorPlanner
    {
        private const int NotConvergingAttempts = 5;
        private static readonly TimeSpan formationHold = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan splitHold = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan reportRepeat = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan maintenanceSpacing = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan sameActionSpacing = TimeSpan.FromSeconds(3);

        public static RespPlannedAction Plan(RespTopologyObservation observation, RespOrchestratorSnapshot snapshot,
            RespQuorumEvaluation quorum, RespLocalWindows localWindows, bool isLeader,
            RespOrchestratorSettings settings)
        {
            if (observation is not { Mode: RespOrchestratorMode.Act }
                || snapshot == null
                || !observation.Nodes.Any(node => node.Reachable))
            {
                return Wait();
            }

            var state = snapshot.State;
            var windows = localWindows ?? new RespLocalWindows();

            if (!quorum.EtcdReachable)
            {
                return RespOrchestratorQuorumEvaluator.HasPrimary(state)
                       && RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state) == null
                    ? Withheld(RespOrchestratorWithheldReason.EtcdUnavailable, windows, settings)
                    : Wait();
            }

            if (state?.Intent != null)
            {
                return IntentInFlight(observation, state, quorum, windows, isLeader, settings);
            }

            if (observation.TopologyKind == RespOrchestratorTopologyKind.RedisReplication)
            {
                return RedisReplication(observation, state, quorum, windows, isLeader, settings);
            }

            var owners = observation.Nodes
                .Where(node => node is { Reachable: true, IsPrimary: true, OwnsData: true })
                .ToList();

            return owners.Count switch
            {
                0 => WithoutOwner(observation, state, quorum, windows, isLeader, settings),
                1 => WithOneOwner(observation, state, owners[0], quorum, windows, isLeader, settings),
                _ => Split(windows)
            };
        }

        private static RespPlannedAction IntentInFlight(RespTopologyObservation observation,
            RespOrchestratorState state, RespQuorumEvaluation quorum, RespLocalWindows windows, bool isLeader,
            RespOrchestratorSettings settings)
        {
            var intent = state.Intent;
            var age = windows.IntentSeenFor ?? TimeSpan.Zero;
            var mayAct = isLeader
                         || intent.ByInstance == settings.InstanceName
                         || age >= TimeSpan.FromMilliseconds(settings.EmergencyGraceMilliseconds);

            if (!mayAct)
            {
                return Wait();
            }

            var target = observation.Nodes.FirstOrDefault(node => node.Reachable
                                                                  && node.NodeKey == intent.TargetNodeKey
                                                                  && RespOrchestratorQuorumEvaluator.IsAt(node,
                                                                      intent.TargetEndpoint));

            if (target is { IsPrimary: true })
            {
                return FromIntent(RespPlannedActionKind.CompletePromotion, intent,
                        RespOrchestratorEventType.FailoverCompleted) with
                    {
                        Generation = target.Generation
                    };
            }

            if (age >= TimeSpan.FromSeconds(settings.FailoverTimeoutSeconds))
            {
                return FromIntent(RespPlannedActionKind.AbandonPromotion, intent,
                    RespOrchestratorEventType.FailoverTimedOut);
            }

            if (target is { PromotionState: RespPromotionState.InProgress })
            {
                return Wait();
            }

            if (intent.TargetNodeKey == state.PrimaryNodeKey)
            {
                return ReseatInFlight(observation, intent, target, quorum, windows, settings);
            }

            var statePrimary = RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state);

            if (!RespOrchestratorQuorumEvaluator.VoteCarried(quorum))
            {
                return statePrimary is { IsPrimary: false }
                    ? Wait()
                    : Abandon(intent, QuorumReason(quorum, settings), windows, settings);
            }

            return statePrimary == null
                   && windows.PrimaryUnreachableFor >= ConfirmWindow(quorum, settings)
                   && target != null
                   && target.PrimaryNodeKey == intent.FromPrimaryNodeKey
                ? FromIntent(RespPlannedActionKind.Promote, intent, null)
                : Wait();
        }

        private static RespPlannedAction ReseatInFlight(RespTopologyObservation observation,
            RespFailoverIntent intent, RespNodeObservation target, RespQuorumEvaluation quorum,
            RespLocalWindows windows, RespOrchestratorSettings settings)
        {
            var followedReachable =
                RespOrchestratorQuorumEvaluator.IsReachable(observation, intent.FromPrimaryNodeKey);

            if (target == null)
            {
                return followedReachable ? Abandon(intent, null, windows, settings) : Wait();
            }

            var redis = observation.TopologyKind == RespOrchestratorTopologyKind.RedisReplication;
            var anotherPrimary = observation.Nodes.Any(node => node is { Reachable: true, IsPrimary: true }
                                                               && (redis || node.OwnsData));

            if (anotherPrimary || target.PrimaryNodeKey != intent.FromPrimaryNodeKey)
            {
                return Abandon(intent, null, windows, settings);
            }

            if (!RespOrchestratorQuorumEvaluator.VoteCarried(quorum))
            {
                return Abandon(intent, QuorumReason(quorum, settings), windows, settings);
            }

            return !followedReachable && windows.FollowedUnreachableFor >= ConfirmWindow(quorum, settings)
                ? FromIntent(RespPlannedActionKind.Promote, intent, null)
                : Wait();
        }

        private static RespPlannedAction Abandon(RespFailoverIntent intent, RespOrchestratorWithheldReason? reason,
            RespLocalWindows windows, RespOrchestratorSettings settings)
        {
            var commandMayBeInFlight = (windows.IntentSeenFor ?? TimeSpan.Zero)
                                       < TimeSpan.FromMilliseconds(settings.CommandTimeoutMilliseconds);

            return commandMayBeInFlight
                ? Wait()
                : FromIntent(RespPlannedActionKind.AbandonPromotion, intent,
                        RespOrchestratorEventType.FailoverTimedOut) with
                    {
                        ReasonId = reason
                    };
        }

        private static TimeSpan ConfirmWindow(RespQuorumEvaluation quorum, RespOrchestratorSettings settings)
        {
            return TimeSpan.FromMilliseconds(quorum.EvidenceId == RespOrchestratorEvidence.Hard
                ? settings.HardConfirmMilliseconds
                : settings.SilentConfirmMilliseconds);
        }

        private static RespPlannedAction FromIntent(RespPlannedActionKind kind, RespFailoverIntent intent,
            RespOrchestratorEventType? eventType)
        {
            _ = RespNodeEndpoint.TryParse(intent.TargetEndpoint, out var target);

            return new RespPlannedAction
            {
                Kind = kind,
                NodeEndpoint = target,
                NodeKey = intent.TargetNodeKey,
                PrimaryNodeKey = intent.FromPrimaryNodeKey,
                EventTypeId = eventType,
                EvidenceId = intent.EvidenceId,
                DegradedQuorum = intent.DegradedQuorum,
                CandidateOffset = intent.CandidateOffset,
                LastPrimaryOffset = intent.LastPrimaryOffset
            };
        }

        private static RespPlannedAction RedisReplication(RespTopologyObservation observation,
            RespOrchestratorState state, RespQuorumEvaluation quorum, RespLocalWindows windows, bool isLeader,
            RespOrchestratorSettings settings)
        {
            var primaries = observation.Nodes.Where(node => node is { Reachable: true, IsPrimary: true }).ToList();

            if (!RespOrchestratorQuorumEvaluator.HasPrimary(state))
            {
                return state is { Formed: true }
                    ? RoleLost(windows, isLeader)
                    : RedisWithoutState(observation, primaries, windows, isLeader, settings);
            }

            var statePrimary = RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state);

            if (statePrimary is { IsPrimary: true })
            {
                var stale = primaries.FirstOrDefault(node => node.NodeKey != statePrimary.NodeKey);

                if (stale == null)
                {
                    return Maintain(observation, statePrimary, windows, isLeader);
                }

                return isLeader ? Demote(stale, statePrimary) : Wait() with { SplitOwnershipSeen = true };
            }

            if (statePrimary != null)
            {
                var followed = primaries.FirstOrDefault(node => node.NodeKey == statePrimary.PrimaryNodeKey);

                if (followed != null)
                {
                    return Adopt(followed, isLeader);
                }

                return primaries.Count > 0
                    ? RoleLost(windows, isLeader)
                    : Reseat(observation, state, statePrimary, quorum, windows, isLeader, settings);
            }

            if (primaries.Count == 0)
            {
                return IsKnown(observation, state)
                    ? Failover(observation, state, quorum, windows, isLeader, settings)
                    : Foreign(windows);
            }

            if (RespOrchestratorQuorumEvaluator.Replicas(observation, state.PrimaryNodeKey).Count > 0)
            {
                return Failover(observation, state, quorum, windows, isLeader, settings) with
                {
                    SplitOwnershipSeen = true
                };
            }

            var followedPrimaries = primaries
                .Where(node => RespOrchestratorQuorumEvaluator.Replicas(observation, node.NodeKey).Count > 0)
                .ToList();

            return followedPrimaries.Count == 1 ? Adopt(followedPrimaries[0], isLeader) : Split(windows);
        }

        private static RespPlannedAction RedisWithoutState(RespTopologyObservation observation,
            List<RespNodeObservation> primaries, RespLocalWindows windows, bool isLeader,
            RespOrchestratorSettings settings)
        {
            var reachable = observation.Nodes.Where(node => node.Reachable).ToList();

            if (primaries.Count == 1
                && reachable.Count > 1
                && RespOrchestratorQuorumEvaluator.Replicas(observation, primaries[0].NodeKey).Count
                == reachable.Count - 1)
            {
                return Adopt(primaries[0], isLeader);
            }

            if (primaries.Count == reachable.Count
                && reachable.All(node => !node.OwnsData)
                && reachable.Count >= Minimum(observation, settings))
            {
                return FormOn(reachable[0], null, windows, isLeader);
            }

            return RoleLost(windows, isLeader) with { SplitOwnershipSeen = primaries.Count > 1 };
        }

        private static RespPlannedAction Demote(RespNodeObservation stale, RespNodeObservation primary)
        {
            return new RespPlannedAction
            {
                Kind = RespPlannedActionKind.DemoteStalePrimary,
                NodeEndpoint = stale.Endpoint,
                NodeKey = stale.NodeKey,
                PrimaryEndpoint = primary.Endpoint,
                PrimaryNodeKey = primary.NodeKey,
                EventTypeId = RespOrchestratorEventType.StalePrimaryDemoted,
                SplitOwnershipSeen = true
            };
        }

        private static RespPlannedAction Split(RespLocalWindows windows)
        {
            return Wait() with
            {
                SplitOwnershipSeen = true,
                EventTypeId = windows.SplitOwnershipFor >= splitHold
                    ? Unreported(RespOrchestratorEventType.SplitOwnership, windows)
                    : null
            };
        }

        private static RespPlannedAction Foreign(RespLocalWindows windows)
        {
            return Wait() with
            {
                EventTypeId = Unreported(RespOrchestratorEventType.StateForeign, windows)
            };
        }

        private static RespPlannedAction RoleLost(RespLocalWindows windows, bool isLeader)
        {
            return Wait() with
            {
                NoOwnerSeen = true,
                EventTypeId = isLeader ? Unreported(RespOrchestratorEventType.PrimaryRoleLost, windows) : null
            };
        }

        private static RespPlannedAction Reseat(RespTopologyObservation observation, RespOrchestratorState state,
            RespNodeObservation statePrimary, RespQuorumEvaluation quorum, RespLocalWindows windows, bool isLeader,
            RespOrchestratorSettings settings)
        {
            var followedUnreachable = statePrimary.PrimaryNodeKey != null
                                      && !RespOrchestratorQuorumEvaluator.IsReachable(observation,
                                          statePrimary.PrimaryNodeKey);

            if (!isLeader
                || !followedUnreachable
                || !(windows.NoOwnerFor >= TimeSpan.FromMilliseconds(settings.SilentConfirmMilliseconds)))
            {
                return RoleLost(windows, isLeader);
            }

            var withheld = ReseatWithheld(observation, state, statePrimary, quorum, windows, settings);

            if (withheld != null)
            {
                return RoleLost(windows, true) with { ReasonId = withheld };
            }

            return new RespPlannedAction
            {
                Kind = RespPlannedActionKind.Promote,
                NodeEndpoint = statePrimary.Endpoint,
                NodeKey = statePrimary.NodeKey,
                PrimaryNodeKey = statePrimary.PrimaryNodeKey,
                EventTypeId = RespOrchestratorEventType.FailoverStarted,
                EvidenceId = quorum.EvidenceId,
                DegradedQuorum = quorum.ObserverQuorumBasisId == RespOrchestratorQuorumBasis.Degraded,
                CandidateOffset = statePrimary.ReplicationOffset,
                LastPrimaryOffset = windows.LastPrimaryOffset,
                NoOwnerSeen = true
            };
        }

        private static RespOrchestratorWithheldReason? ReseatWithheld(RespTopologyObservation observation,
            RespOrchestratorState state, RespNodeObservation statePrimary, RespQuorumEvaluation quorum,
            RespLocalWindows windows, RespOrchestratorSettings settings)
        {
            if (!RespOrchestratorQuorumEvaluator.VoteCarried(quorum))
            {
                return QuorumReason(quorum, settings);
            }

            if (!(windows.FollowedUnreachableFor >= ConfirmWindow(quorum, settings)))
            {
                return RespOrchestratorWithheldReason.ConfirmWindowNotElapsed;
            }

            if (CoolingDown(state, windows, settings))
            {
                return RespOrchestratorWithheldReason.Cooldown;
            }

            if (AbandonedTargetUnsettled(observation, state, windows, settings))
            {
                return RespOrchestratorWithheldReason.AbandonedTargetUnsettled;
            }

            return RespOrchestratorQuorumEvaluator.IsSynchronised(statePrimary, windows.LastPrimaryOffset)
                ? null
                : RespOrchestratorWithheldReason.CandidateNotSynchronised;
        }

        private static bool CoolingDown(RespOrchestratorState state, RespLocalWindows windows,
            RespOrchestratorSettings settings)
        {
            return state.LastFailoverEntry != null
                   && StillHeld(state.LastFailoverEntry, windows.LastFailoverSeenEntry, windows.LastFailoverSeenFor,
                       settings);
        }

        private static bool StillHeld(string entry, string seenEntry, TimeSpan? seenFor,
            RespOrchestratorSettings settings)
        {
            var age = seenEntry == entry ? seenFor ?? TimeSpan.Zero : TimeSpan.Zero;

            return age < TimeSpan.FromSeconds(settings.FailoverCooldownSeconds);
        }

        private static bool AbandonedTargetUnsettled(RespTopologyObservation observation,
            RespOrchestratorState state, RespLocalWindows windows, RespOrchestratorSettings settings)
        {
            if (state.AbandonedTargetNodeKey == null
                || !StillHeld(state.AbandonedEntry, windows.AbandonedSeenEntry, windows.AbandonedSeenFor, settings))
            {
                return false;
            }

            return !observation.Nodes.Any(node => node is { Reachable: true, IsPrimary: false }
                                                  && node.NodeKey == state.AbandonedTargetNodeKey
                                                  && node.PromotionState != RespPromotionState.InProgress);
        }

        private static RespPlannedAction WithOneOwner(RespTopologyObservation observation,
            RespOrchestratorState state, RespNodeObservation owner, RespQuorumEvaluation quorum,
            RespLocalWindows windows, bool isLeader, RespOrchestratorSettings settings)
        {
            if (!RespOrchestratorQuorumEvaluator.HasPrimary(state))
            {
                return Adopt(owner, isLeader);
            }

            var statePrimary = RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state);

            if (statePrimary != null && statePrimary.NodeKey == owner.NodeKey)
            {
                return Maintain(observation, owner, windows, isLeader);
            }

            var higherGeneration = owner.Generation > state.PrimaryGeneration;
            var stateReplicasWaiting = statePrimary == null
                                       && owner.NodeKey != state.PrimaryNodeKey
                                       && RespOrchestratorQuorumEvaluator
                                           .Replicas(observation, state.PrimaryNodeKey).Count > 0
                                       && RespOrchestratorQuorumEvaluator
                                           .Replicas(observation, owner.NodeKey).Count == 0;

            if (!higherGeneration && stateReplicasWaiting)
            {
                return Failover(observation, state, quorum, windows, isLeader, settings);
            }

            return higherGeneration || statePrimary is not { IsPrimary: true, OwnsData: true }
                ? Adopt(owner, isLeader)
                : Wait();
        }

        private static RespPlannedAction Adopt(RespNodeObservation owner, bool isLeader)
        {
            return isLeader
                ? new RespPlannedAction
                {
                    Kind = RespPlannedActionKind.AdoptPrimary,
                    NodeEndpoint = owner.Endpoint,
                    NodeKey = owner.NodeKey,
                    Generation = owner.Generation,
                    EventTypeId = RespOrchestratorEventType.PrimaryAdopted
                }
                : Wait();
        }

        private static RespPlannedAction WithoutOwner(RespTopologyObservation observation,
            RespOrchestratorState state, RespQuorumEvaluation quorum, RespLocalWindows windows, bool isLeader,
            RespOrchestratorSettings settings)
        {
            if (!RespOrchestratorQuorumEvaluator.HasPrimary(state))
            {
                return state is { Formed: true }
                    ? RoleLost(windows, isLeader)
                    : Form(observation, windows, isLeader, settings);
            }

            var statePrimary = RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state);

            if (statePrimary == null)
            {
                return IsKnown(observation, state)
                    ? Failover(observation, state, quorum, windows, isLeader, settings)
                    : Foreign(windows);
            }

            if (!statePrimary.IsPrimary)
            {
                return Reseat(observation, state, statePrimary, quorum, windows, isLeader, settings);
            }

            var anotherOwnerListed = observation.Nodes.Any(node => node.Reachable
                                                                   && node.KnownNodes.Any(known =>
                                                                       known.OwnsData && known.NodeKey !=
                                                                       state.PrimaryNodeKey));

            return isLeader && !anotherOwnerListed
                ? new RespPlannedAction
                {
                    Kind = RespPlannedActionKind.RestoreOwnership,
                    NodeEndpoint = statePrimary.Endpoint,
                    NodeKey = statePrimary.NodeKey,
                    EventTypeId = RespOrchestratorEventType.OwnershipRestored
                }
                : Wait();
        }

        private static bool IsKnown(RespTopologyObservation observation, RespOrchestratorState state)
        {
            if (observation.TopologyKind == RespOrchestratorTopologyKind.RedisReplication
                && observation.Nodes.Any(node => RespOrchestratorQuorumEvaluator.IsAt(node, state.PrimaryEndpoint)))
            {
                return true;
            }

            return observation.Nodes.Any(node => node.Reachable
                                                 && (node.NodeKey == state.PrimaryNodeKey
                                                     || node.PrimaryNodeKey == state.PrimaryNodeKey
                                                     || node.KnownNodes.Any(known =>
                                                         known.NodeKey == state.PrimaryNodeKey)));
        }

        private static int Minimum(RespTopologyObservation observation, RespOrchestratorSettings settings)
        {
            return settings.BootstrapMinimumNodes > 0 ? settings.BootstrapMinimumNodes : observation.Nodes.Count;
        }

        private static RespPlannedAction Form(RespTopologyObservation observation, RespLocalWindows windows,
            bool isLeader, RespOrchestratorSettings settings)
        {
            var reachable = observation.Nodes.Where(node => node.Reachable).ToList();

            if (reachable.Any(node => node.OwnsData || !node.IsPrimary || node.KnownNodes.Any(known => known.OwnsData)))
            {
                return RoleLost(windows, isLeader);
            }

            return reachable.Count < Minimum(observation, settings)
                ? Wait()
                : FormOn(reachable[0], 1, windows, isLeader);
        }

        private static RespPlannedAction FormOn(RespNodeObservation first, long? generation, RespLocalWindows windows,
            bool isLeader)
        {
            if (!isLeader || !(windows.FormationConditionsMetFor >= formationHold))
            {
                return Wait() with { FormationConditionsMet = true };
            }

            return new RespPlannedAction
            {
                Kind = RespPlannedActionKind.FormTopology,
                NodeEndpoint = first.Endpoint,
                NodeKey = first.NodeKey,
                Generation = generation,
                EventTypeId = RespOrchestratorEventType.TopologyFormed,
                FormationConditionsMet = true
            };
        }

        private static RespPlannedAction Failover(RespTopologyObservation observation, RespOrchestratorState state,
            RespQuorumEvaluation quorum, RespLocalWindows windows, bool isLeader, RespOrchestratorSettings settings)
        {
            if (!RespOrchestratorQuorumEvaluator.VoteCarried(quorum))
            {
                return Withheld(QuorumReason(quorum, settings), windows, settings);
            }

            if (!(windows.PrimaryUnreachableFor >= ConfirmWindow(quorum, settings)))
            {
                return Withheld(RespOrchestratorWithheldReason.ConfirmWindowNotElapsed, windows, settings);
            }

            if (CoolingDown(state, windows, settings))
            {
                return Withheld(RespOrchestratorWithheldReason.Cooldown, windows, settings);
            }

            if (AbandonedTargetUnsettled(observation, state, windows, settings))
            {
                return Withheld(RespOrchestratorWithheldReason.AbandonedTargetUnsettled, windows, settings);
            }

            var candidate = RespOrchestratorQuorumEvaluator.SelectCandidate(observation, state.PrimaryNodeKey,
                windows.LastPrimaryOffset);

            if (candidate == null)
            {
                var replicas = RespOrchestratorQuorumEvaluator.Replicas(observation, state.PrimaryNodeKey);

                return Withheld(replicas.Count == 0
                    ? RespOrchestratorWithheldReason.NoCandidate
                    : RespOrchestratorWithheldReason.CandidateNotSynchronised, windows, settings);
            }

            var grace = TimeSpan.FromMilliseconds(settings.EmergencyGraceMilliseconds);

            if (!isLeader && !(windows.FailoverConditionsMetFor >= grace))
            {
                return Wait() with { FailoverConditionsMet = true };
            }

            _ = RespNodeEndpoint.TryParse(state.PrimaryEndpoint, out var primary);

            return new RespPlannedAction
            {
                Kind = RespPlannedActionKind.Promote,
                NodeEndpoint = candidate.Endpoint,
                NodeKey = candidate.NodeKey,
                PrimaryEndpoint = primary,
                PrimaryNodeKey = state.PrimaryNodeKey,
                EventTypeId = RespOrchestratorEventType.FailoverStarted,
                EvidenceId = quorum.EvidenceId,
                DegradedQuorum = quorum.ObserverQuorumBasisId == RespOrchestratorQuorumBasis.Degraded,
                CandidateOffset = candidate.ReplicationOffset,
                LastPrimaryOffset = windows.LastPrimaryOffset,
                FailoverConditionsMet = true
            };
        }

        private static RespOrchestratorWithheldReason QuorumReason(RespQuorumEvaluation quorum,
            RespOrchestratorSettings settings)
        {
            if (quorum.ObserverQuorumMet)
            {
                return RespOrchestratorWithheldReason.ObserversDisagree;
            }

            return settings.StrictObserverQuorum && quorum.ObserversLive >= settings.MinimumObservers
                ? RespOrchestratorWithheldReason.StrictQuorum
                : RespOrchestratorWithheldReason.ObserverQuorumNotMet;
        }

        private static RespPlannedAction Withheld(RespOrchestratorWithheldReason reason, RespLocalWindows windows,
            RespOrchestratorSettings settings)
        {
            var report = windows.PrimaryUnreachableFor
                         >= TimeSpan.FromMilliseconds(settings.SilentConfirmMilliseconds)
                         && (!windows.SinceWithheldReported.TryGetValue(reason, out var since)
                             || since >= reportRepeat);

            return Wait() with
            {
                ReasonId = reason,
                EventTypeId = report ? RespOrchestratorEventType.FailoverWithheld : null
            };
        }

        private static RespPlannedAction Maintain(RespTopologyObservation observation, RespNodeObservation primary,
            RespLocalWindows windows, bool isLeader)
        {
            if (!isLeader || windows.SinceLastMaintenanceAction < maintenanceSpacing)
            {
                return Wait();
            }

            var garnet = observation.TopologyKind == RespOrchestratorTopologyKind.GarnetCluster;

            if (garnet && primary.Generation == 0)
            {
                return Attempt(new RespPlannedAction
                {
                    Kind = RespPlannedActionKind.HardenGeneration,
                    NodeEndpoint = primary.Endpoint,
                    NodeKey = primary.NodeKey,
                    EventTypeId = RespOrchestratorEventType.GenerationHardened
                }, windows) ?? Wait();
            }

            foreach (var node in observation.Nodes.Where(node => node.Reachable && node.NodeKey != primary.NodeKey))
            {
                var action = NodeAction(observation, primary, node, garnet);
                var due = action == null ? null : Attempt(action, windows);

                if (due != null)
                {
                    return due;
                }
            }

            return Wait();
        }

        private static RespPlannedAction NodeAction(RespTopologyObservation observation, RespNodeObservation primary,
            RespNodeObservation node, bool garnet)
        {
            var action = new RespPlannedAction
            {
                NodeEndpoint = node.Endpoint,
                NodeKey = node.NodeKey,
                PrimaryEndpoint = primary.Endpoint,
                PrimaryNodeKey = primary.NodeKey
            };

            if (garnet)
            {
                var ghost = Ghost(observation, primary, node);

                if (ghost != null)
                {
                    return action with
                    {
                        Kind = RespPlannedActionKind.ForgetNode,
                        NodeKey = ghost.NodeKey,
                        OnEndpoints =
                        [
                            .. observation.Nodes.Where(other => other.Reachable).Select(other => other.Endpoint)
                        ],
                        EventTypeId = RespOrchestratorEventType.NodeForgotten
                    };
                }

                if (primary.KnownNodes.All(known => known.NodeKey != node.NodeKey))
                {
                    return action with
                    {
                        Kind = RespPlannedActionKind.MeetNode,
                        EventTypeId = RespOrchestratorEventType.NodeMet
                    };
                }
            }

            var emptyPrimary = node is { IsPrimary: true, OwnsData: false };
            var replicaOfAnother = node is { IsPrimary: false, OwnsData: false }
                                   && node.PrimaryNodeKey != primary.NodeKey;

            return emptyPrimary || replicaOfAnother
                ? action with
                {
                    Kind = RespPlannedActionKind.AttachReplica,
                    EventTypeId = RespOrchestratorEventType.ReplicaAttached
                }
                : null;
        }

        private static RespKnownNode Ghost(RespTopologyObservation observation, RespNodeObservation primary,
            RespNodeObservation node)
        {
            var self = node.KnownNodes.FirstOrDefault(known => known.IsSelf);

            return primary.KnownNodes.FirstOrDefault(known =>
                !known.IsSelf
                && !known.OwnsData
                && observation.Nodes.All(other => !other.Reachable || other.NodeKey != known.NodeKey)
                && (SameAddress(known.Endpoint, node.Endpoint)
                    || SameAddress(known.Endpoint, self?.Endpoint)
                    || (known.Endpoint != null
                        && SameAddress(known.Endpoint with { Host = known.Hostname }, node.Endpoint))));
        }

        private static bool SameAddress(RespNodeEndpoint first, RespNodeEndpoint second)
        {
            return first?.Host != null
                   && second != null
                   && first.Port == second.Port
                   && string.Equals(first.Host, second.Host, StringComparison.OrdinalIgnoreCase);
        }

        private static RespPlannedAction Attempt(RespPlannedAction action, RespLocalWindows windows)
        {
            var previous = windows.MaintenanceAttempts.FirstOrDefault(attempt => attempt.Kind == action.Kind
                && (attempt.NodeEndpoint != null
                    ? attempt.NodeEndpoint == action.NodeEndpoint
                    : attempt.NodeKey == action.NodeKey));

            if (previous == null)
            {
                return action;
            }

            if (previous.SinceLastAttempt < sameActionSpacing)
            {
                return null;
            }

            if (previous.Attempts < NotConvergingAttempts)
            {
                return action;
            }

            return action with
            {
                EventTypeId = Unreported(RespOrchestratorEventType.ActionNotConverging, windows) ?? action.EventTypeId
            };
        }

        private static RespOrchestratorEventType? Unreported(RespOrchestratorEventType eventType,
            RespLocalWindows windows)
        {
            return windows.SinceEventReported.TryGetValue(eventType, out var since) && since < reportRepeat
                ? null
                : eventType;
        }

        private static RespPlannedAction Wait()
        {
            return new RespPlannedAction { Kind = RespPlannedActionKind.Wait };
        }
    }
}