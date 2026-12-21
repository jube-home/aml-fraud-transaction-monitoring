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

using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using log4net;

namespace Jube.Cache.Orchestrator
{
    public sealed class RespOrchestratorExecutor(
        RespOrchestratorEtcdSession session,
        RespOrchestratorWindowTracker tracker,
        IRespOrchestratorClock clock,
        ILog log)
    {
        private const string Prefix = "Cache RESP orchestrator: ";
        private static readonly TimeSpan repeatEvery = TimeSpan.FromSeconds(60);

        private readonly Dictionary<(RespOrchestratorEventType?, string, bool), long> repeated = new();
        private (string Target, long Ticks) announced;

        public async Task<RespExecutionOutcome> ExecuteAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            return action.Kind switch
            {
                RespPlannedActionKind.Wait => RespExecutionOutcome.Nothing,
                RespPlannedActionKind.Promote => await PromoteAsync(action, observation, snapshot, admin, settings,
                    token).ConfigureAwait(false),
                RespPlannedActionKind.CompletePromotion => await CompleteAsync(action, observation, snapshot, admin,
                    settings, token).ConfigureAwait(false),
                RespPlannedActionKind.AbandonPromotion => await AbandonAsync(action, observation, snapshot, admin,
                    settings, token).ConfigureAwait(false),
                RespPlannedActionKind.AdoptPrimary => await AdoptAsync(action, observation, snapshot, admin,
                    settings, token).ConfigureAwait(false),
                RespPlannedActionKind.FormTopology => await FormAsync(action, observation, snapshot, admin,
                    settings, token).ConfigureAwait(false),
                RespPlannedActionKind.RestoreOwnership or RespPlannedActionKind.HardenGeneration =>
                    await RepairPrimaryAsync(action, observation, snapshot, admin, settings, token)
                        .ConfigureAwait(false),
                RespPlannedActionKind.ForgetNode or RespPlannedActionKind.MeetNode
                    or RespPlannedActionKind.AttachReplica or RespPlannedActionKind.DemoteStalePrimary =>
                    await MaintainAsync(action, observation, snapshot, admin, settings, token)
                        .ConfigureAwait(false),
                _ => RespExecutionOutcome.Nothing
            };
        }

        public Task<RespOrchestratorSnapshot> WriteRosterAsync(RespTopologyObservation observation,
            RespOrchestratorSnapshot snapshot, RespOrchestratorSettings settings, CancellationToken token)
        {
            var term = LeaderTerm();

            return WriteAsync(snapshot, snapshot.State ?? new RespOrchestratorState(), term, observation,
                settings, token);
        }

        private async Task<RespExecutionOutcome> PromoteAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            EnsureVoter(snapshot, settings);

            var state = snapshot.State ?? throw new LeadershipLostException("There is no state to promote from.");
            var intent = state.Intent;
            var retry = intent != null;

            if (retry)
            {
                if (intent.TargetNodeKey != action.NodeKey
                    || !tracker.MayRetry(intent, settings.InstanceName,
                        TimeSpan.FromMilliseconds(settings.CommandTimeoutMilliseconds)))
                {
                    return RespExecutionOutcome.Deferred;
                }

                await WriteAsync(snapshot, state, null, observation, settings, token).ConfigureAwait(false);

                if (intent.ByInstance == settings.InstanceName)
                {
                    Announce(intent, state, action, settings);
                }
            }
            else
            {
                var reseat = action.NodeKey == state.PrimaryNodeKey;
                var term = reseat ? LeaderTerm() : (long?)null;

                intent = new RespFailoverIntent
                {
                    KindId = RespPlannedActionKind.Promote,
                    ByInstance = settings.InstanceName,
                    Term = session.Election.Term,
                    TargetNodeKey = action.NodeKey,
                    TargetEndpoint = action.NodeEndpoint.ToString(),
                    FromPrimaryNodeKey = action.PrimaryNodeKey,
                    CandidateOffset = action.CandidateOffset,
                    LastPrimaryOffset = action.LastPrimaryOffset,
                    EvidenceId = action.EvidenceId,
                    DegradedQuorum = action.DegradedQuorum,
                    IssuedUtc = clock.UtcNow
                };

                await WriteAsync(snapshot, state with { Intent = intent }, term, observation, settings, token)
                    .ConfigureAwait(false);
                tracker.IntentWritten(intent);
                Announce(intent, state, action, settings);
            }

            var target = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);

            if (target is not { Reachable: true, IsPrimary: false }
                || target.NodeKey != intent.TargetNodeKey
                || target.PrimaryNodeKey != intent.FromPrimaryNodeKey
                || (retry && target.PromotionState == RespPromotionState.InProgress))
            {
                log.Warn(
                    $"{Prefix}the promotion of {intent.TargetEndpoint} was not issued as the node no longer qualifies.");

                return RespExecutionOutcome.PreconditionFailed;
            }

            EnsureLease();
            tracker.Issued(intent);

            return await CommandAsync(action with { EventTypeId = null }, settings,
                    commandToken => admin.PromoteAsync(action.NodeEndpoint, commandToken), false, token)
                .ConfigureAwait(false);
        }

        private void Announce(RespFailoverIntent intent, RespOrchestratorState state, RespPlannedAction action,
            RespOrchestratorSettings settings)
        {
            if (announced == (intent.TargetNodeKey, intent.IssuedUtc.Ticks))
            {
                return;
            }

            announced = (intent.TargetNodeKey, intent.IssuedUtc.Ticks);

            Capture(Event(RespOrchestratorEventType.FailoverStarted, action, settings) with
            {
                PreviousValue = state.PrimaryEndpoint,
                NewValue = intent.TargetEndpoint,
                EstimatedLossBytes = Loss(intent)
            });
            log.Warn($"{Prefix}failover started from {state.PrimaryEndpoint} to {intent.TargetEndpoint}, " +
                     $"evidence {intent.EvidenceId}, degraded quorum {intent.DegradedQuorum}, estimated loss {Loss(intent)} bytes.");
        }

        private async Task<RespExecutionOutcome> CompleteAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            EnsureVoter(snapshot, settings);

            var state = snapshot.State;
            var intent = state?.Intent;

            if (intent == null || intent.TargetNodeKey != action.NodeKey)
            {
                return RespExecutionOutcome.Nothing;
            }

            var target = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);
            var overdue = tracker.IntentSeenFor >= TimeSpan.FromSeconds(settings.FailoverTimeoutSeconds);

            if (target is not { Reachable: true, IsPrimary: true }
                || target.NodeKey != intent.TargetNodeKey
                || (!overdue && target.PromotionState == RespPromotionState.InProgress))
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            EnsureLease();

            if (admin.Kind == RespOrchestratorTopologyKind.RedisReplication)
            {
                await CommandAsync(action with { EventTypeId = null }, settings,
                        commandToken => admin.PromoteAsync(action.NodeEndpoint, commandToken), false, token)
                    .ConfigureAwait(false);
                EnsureLease();
            }

            var next = state.WithoutAbandonedTarget() with
            {
                Formed = true,
                PrimaryNodeKey = intent.TargetNodeKey,
                PrimaryEndpoint = intent.TargetEndpoint,
                PrimaryGeneration = target.Generation ?? 0,
                LastFailoverUtc = clock.UtcNow,
                FailoverCount = state.FailoverCount + 1,
                Intent = null
            };

            await WriteAsync(snapshot, next, null, observation, settings, token).ConfigureAwait(false);

            Capture(Event(RespOrchestratorEventType.FailoverCompleted, action, settings) with
            {
                PreviousValue = state.PrimaryEndpoint,
                NewValue = intent.TargetEndpoint,
                EstimatedLossBytes = Loss(intent)
            });
            log.Warn(
                $"{Prefix}failover completed, the primary is {intent.TargetEndpoint}, estimated loss {Loss(intent)} bytes.");

            return RespExecutionOutcome.Done;
        }

        private async Task<RespExecutionOutcome> AbandonAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            EnsureVoter(snapshot, settings);

            var state = snapshot.State;
            var intent = state?.Intent;

            if (intent == null || intent.TargetNodeKey != action.NodeKey)
            {
                return RespExecutionOutcome.Nothing;
            }

            if (action.NodeEndpoint != null)
            {
                await CommandAsync(action with { EventTypeId = null }, settings,
                        commandToken => admin.AbortPromotionAsync(action.NodeEndpoint, commandToken), false, token)
                    .ConfigureAwait(false);
            }

            EnsureLease();

            await WriteAsync(snapshot,
                state.WithAbandonedTarget(action.NodeKey, intent.TargetEndpoint, clock.UtcNow), null, observation,
                settings, token).ConfigureAwait(false);

            Capture(Event(RespOrchestratorEventType.FailoverTimedOut, action, settings) with
            {
                PreviousValue = state.PrimaryEndpoint,
                NewValue = intent.TargetEndpoint
            });
            log.Warn($"{Prefix}the promotion of {intent.TargetEndpoint} was abandoned.");

            return RespExecutionOutcome.Done;
        }

        private async Task<RespExecutionOutcome> AdoptAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            var term = LeaderTerm();
            var node = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);

            if (node is not { Reachable: true, IsPrimary: true }
                || node.NodeKey != action.NodeKey
                || node.PromotionState == RespPromotionState.InProgress)
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            EnsureLease();

            var state = snapshot.State ?? new RespOrchestratorState();
            var next = state.WithoutAbandonedTarget() with
            {
                Formed = true,
                PrimaryNodeKey = node.NodeKey,
                PrimaryEndpoint = action.NodeEndpoint.ToString(),
                PrimaryGeneration = node.Generation ?? 0,
                Intent = null
            };

            await WriteAsync(snapshot, next, term, observation, settings, token).ConfigureAwait(false);

            Capture(Event(RespOrchestratorEventType.PrimaryAdopted, action, settings) with
            {
                PreviousValue = state.PrimaryEndpoint,
                NewValue = next.PrimaryEndpoint
            });
            log.Warn($"{Prefix}adopted {next.PrimaryEndpoint} as the primary.");

            return RespExecutionOutcome.Done;
        }

        private async Task<RespExecutionOutcome> FormAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            var term = LeaderTerm();

            if (RespOrchestratorQuorumEvaluator.HasPrimary(snapshot.State) || snapshot.State is { Formed: true })
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            var nodes = await Task
                .WhenAll(observation.Nodes.Select(node => admin.ObserveAsync(node.Endpoint, token)))
                .ConfigureAwait(false);

            if (nodes.Any(node => node is { Reachable: true, OwnsData: true })
                || !nodes.Any(node => node is { Reachable: true, IsPrimary: true }
                                      && node.Endpoint == action.NodeEndpoint))
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            var guarded = await WriteAsync(snapshot, snapshot.State ?? new RespOrchestratorState(), term, observation,
                settings, token).ConfigureAwait(false);

            EnsureLease();

            var outcome = await CommandAsync(action, settings,
                    commandToken => admin.FormAsync(action.NodeEndpoint, commandToken), false, token)
                .ConfigureAwait(false);

            if (outcome != RespExecutionOutcome.Done)
            {
                return outcome;
            }

            var formed = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);

            if (formed is not { Reachable: true, IsPrimary: true }
                || (observation.TopologyKind == RespOrchestratorTopologyKind.GarnetCluster && !formed.OwnsData))
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            EnsureLease();

            await WriteAsync(guarded, guarded.State with
            {
                Formed = true,
                PrimaryNodeKey = formed.NodeKey,
                PrimaryEndpoint = action.NodeEndpoint.ToString(),
                PrimaryGeneration = formed.Generation ?? 0
            }, term, observation, settings, token).ConfigureAwait(false);

            Capture(Event(RespOrchestratorEventType.TopologyFormed, action, settings) with
            {
                NewValue = action.NodeEndpoint.ToString()
            });
            log.Warn($"{Prefix}formed the topology with {action.NodeEndpoint} as the primary.");

            return RespExecutionOutcome.Done;
        }

        private async Task<RespExecutionOutcome> RepairPrimaryAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            var term = LeaderTerm();
            tracker.Attempted(action);

            var restore = action.Kind == RespPlannedActionKind.RestoreOwnership;
            var node = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);

            if (node is not { Reachable: true, IsPrimary: true }
                || node.NodeKey != action.NodeKey
                || snapshot.State?.PrimaryNodeKey != action.NodeKey
                || (restore ? node.OwnsData : node.Generation != 0))
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            var guarded = await WriteAsync(snapshot, snapshot.State, term, observation, settings, token)
                .ConfigureAwait(false);

            EnsureLease();

            var outcome = await CommandAsync(action, settings,
                    commandToken => restore
                        ? admin.RestoreOwnershipAsync(action.NodeEndpoint, commandToken)
                        : admin.HardenGenerationAsync(action.NodeEndpoint, commandToken), true, token)
                .ConfigureAwait(false);

            if (outcome != RespExecutionOutcome.Done)
            {
                return outcome;
            }

            var after = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);

            if (after is not { Reachable: true, Generation: { } generation } || after.NodeKey != action.NodeKey)
            {
                return RespExecutionOutcome.Done;
            }

            EnsureLease();
            await WriteAsync(guarded, guarded.State with { PrimaryGeneration = generation }, term, observation,
                settings, token).ConfigureAwait(false);

            return RespExecutionOutcome.Done;
        }

        private async Task<RespExecutionOutcome> MaintainAsync(RespPlannedAction action,
            RespTopologyObservation observation, RespOrchestratorSnapshot snapshot, IRespTopologyAdmin admin,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            var term = LeaderTerm();
            tracker.Attempted(action);

            var node = await admin.ObserveAsync(action.NodeEndpoint, token).ConfigureAwait(false);
            var primary = await admin.ObserveAsync(action.PrimaryEndpoint, token).ConfigureAwait(false);

            if (snapshot.State?.PrimaryNodeKey != action.PrimaryNodeKey
                || primary is not { Reachable: true, IsPrimary: true }
                || primary.NodeKey != action.PrimaryNodeKey
                || !node.Reachable
                || node.NodeKey == action.PrimaryNodeKey
                || !Qualifies(action, node, primary))
            {
                return RespExecutionOutcome.PreconditionFailed;
            }

            await WriteAsync(snapshot, snapshot.State, term, observation, settings, token).ConfigureAwait(false);

            var outcome = RespExecutionOutcome.Done;

            if (action.Kind == RespPlannedActionKind.ForgetNode)
            {
                foreach (var on in action.OnEndpoints)
                {
                    EnsureLease();

                    var forgotten = await CommandAsync(action with { EventTypeId = null }, settings,
                            commandToken => admin.ForgetAsync(on, action.NodeKey, commandToken), true, token)
                        .ConfigureAwait(false);

                    if (forgotten != RespExecutionOutcome.Done)
                    {
                        outcome = forgotten;
                    }
                }

                CaptureMaintenance(action, settings, outcome != RespExecutionOutcome.Done);

                return outcome;
            }

            EnsureLease();

            return await CommandAsync(action, settings, commandToken => action.Kind switch
            {
                RespPlannedActionKind.MeetNode =>
                    admin.MeetAsync(action.PrimaryEndpoint, action.NodeEndpoint, commandToken),
                RespPlannedActionKind.AttachReplica => admin.AttachReplicaAsync(action.NodeEndpoint,
                    action.PrimaryEndpoint, action.PrimaryNodeKey, commandToken),
                _ => admin.DemoteAsync(action.NodeEndpoint, action.PrimaryEndpoint, commandToken)
            }, true, token).ConfigureAwait(false);
        }

        private static bool Qualifies(RespPlannedAction action, RespNodeObservation node, RespNodeObservation primary)
        {
            return action.Kind switch
            {
                RespPlannedActionKind.ForgetNode => node.NodeKey != action.NodeKey
                                                    && primary.KnownNodes.Any(known => known.NodeKey == action.NodeKey),
                RespPlannedActionKind.MeetNode => node.NodeKey == action.NodeKey,
                RespPlannedActionKind.AttachReplica => node.NodeKey == action.NodeKey
                                                       && !node.OwnsData
                                                       && (node.IsPrimary
                                                           || node.PrimaryNodeKey != action.PrimaryNodeKey),
                RespPlannedActionKind.DemoteStalePrimary => node.NodeKey == action.NodeKey && node.IsPrimary,
                _ => false
            };
        }

        private async Task<RespExecutionOutcome> CommandAsync(RespPlannedAction action,
            RespOrchestratorSettings settings, Func<CancellationToken, Task> command, bool maintenance,
            CancellationToken token)
        {
            using var bounded = CancellationTokenSource.CreateLinkedTokenSource(token);
            var remaining = session.Election.LeaseRemaining;

            if (remaining <= TimeSpan.Zero)
            {
                throw new LeadershipLostException("The lease deadline has passed.");
            }

            bounded.CancelAfter(remaining);

            try
            {
                await command(bounded.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                var detail = ex is RespNodeCommandException
                    ? ex.Message
                    : $"The command did not complete ({ex.GetType().Name}).";

                if (!Due(action.EventTypeId, $"{action.Kind} {action.NodeEndpoint}", true))
                {
                    return RespExecutionOutcome.CommandFailed;
                }

                if (action.EventTypeId is { } failed)
                {
                    Capture(Event(failed, action, settings) with { Detail = detail });
                }

                log.Warn($"{Prefix}{action.Kind} on {action.NodeEndpoint} failed. {detail}");

                return RespExecutionOutcome.CommandFailed;
            }

            if (maintenance && action.Kind != RespPlannedActionKind.ForgetNode)
            {
                CaptureMaintenance(action, settings, false);
            }

            return RespExecutionOutcome.Done;
        }

        private void CaptureMaintenance(RespPlannedAction action, RespOrchestratorSettings settings, bool failed)
        {
            if (action.EventTypeId is not { } eventType)
            {
                return;
            }

            if (eventType == RespOrchestratorEventType.StalePrimaryDemoted
                && !Due(eventType, action.NodeEndpoint?.ToString(), failed))
            {
                return;
            }

            Capture(Event(eventType, action, settings));
            tracker.Reported(eventType, action.ReasonId);
            log.Warn($"{Prefix}{action.Kind} issued for {action.NodeEndpoint}.");
        }

        private bool Due(RespOrchestratorEventType? eventType, string node, bool failed)
        {
            var now = clock.MonotonicMilliseconds;
            var key = (eventType, node, failed);

            if (repeated.TryGetValue(key, out var last) && now - last < repeatEvery.TotalMilliseconds)
            {
                return false;
            }

            repeated[key] = now;

            return true;
        }

        private async Task<RespOrchestratorSnapshot> WriteAsync(RespOrchestratorSnapshot snapshot,
            RespOrchestratorState state, long? term, RespTopologyObservation observation,
            RespOrchestratorSettings settings, CancellationToken token)
        {
            EnsureLease();

            var leaderTerm = session.Election.Term;
            var mayWriteRoster = leaderTerm != null
                                 && snapshot.Leader?.Term == leaderTerm
                                 && snapshot.Observers.ContainsKey(settings.InstanceName);

            var next = state with
            {
                TopologyKindId = observation.TopologyKind,
                Roster = mayWriteRoster
                    ? RespOrchestratorQuorumEvaluator.NextRoster(snapshot, settings, clock.UtcNow)
                    : snapshot.State?.Roster ?? new Dictionary<string, DateTime>(),
                UpdatedByInstance = settings.InstanceName
            };

            return await session.TryWriteStateAsync(snapshot, term, next, token).ConfigureAwait(false)
                   ?? throw new LeadershipLostException("The state changed or leadership was lost before the write.");
        }

        private void EnsureLease()
        {
            if (!session.Election.HoldsValidLease)
            {
                throw new LeadershipLostException("The lease deadline has passed.");
            }
        }

        private long LeaderTerm()
        {
            EnsureLease();

            return session.Election.Term ?? throw new LeadershipLostException("This instance is not the leader.");
        }

        private void EnsureVoter(RespOrchestratorSnapshot snapshot, RespOrchestratorSettings settings)
        {
            EnsureLease();

            if (!snapshot.Observers.ContainsKey(settings.InstanceName))
            {
                throw new LeadershipLostException("The observation of this instance is not present.");
            }
        }

        private RespOrchestratorEventRecord Event(RespOrchestratorEventType eventType, RespPlannedAction action,
            RespOrchestratorSettings settings)
        {
            return new RespOrchestratorEventRecord
            {
                OccurredDate = clock.UtcNow,
                Instance = settings.InstanceName,
                ClusterName = settings.ClusterName,
                Term = session.Election.Term,
                EventTypeId = eventType,
                NodeEndpoint = action.NodeEndpoint?.ToString(),
                NodeKey = action.NodeKey,
                ReasonId = action.ReasonId,
                EvidenceId = action.EvidenceId,
                DegradedQuorum = action.DegradedQuorum,
                CandidateOffset = action.CandidateOffset,
                LastPrimaryOffset = action.LastPrimaryOffset
            };
        }

        private static void Capture(RespOrchestratorEventRecord record)
        {
            RespOrchestratorEventCapture.Enqueue(record);
        }

        private static long? Loss(RespFailoverIntent intent)
        {
            return intent.LastPrimaryOffset is { } last && intent.CandidateOffset is { } candidate
                ? Math.Max(0, last - candidate)
                : null;
        }
    }
}