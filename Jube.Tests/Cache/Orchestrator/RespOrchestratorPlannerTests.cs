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

using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Xunit;
using static Jube.Test.Cache.Orchestrator.RespOrchestratorScenario;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespOrchestratorPlannerTests
    {
        private static RespTopologyObservation Healthy => Garnet(Primary(1), Replica(2), Replica(3));

        private static RespTopologyObservation Dead => Garnet(Down(1), Replica(2, linkUp: false, offset: 900),
            Replica(3, linkUp: false, offset: 950));

        private static RespFailoverIntent Intent(int issuedSecondsAgo = 1, string by = "app9")
        {
            return new RespFailoverIntent
            {
                KindId = RespPlannedActionKind.Promote,
                ByInstance = by,
                TargetNodeKey = Key(2),
                TargetEndpoint = At(2).ToString(),
                FromPrimaryNodeKey = Key(1),
                CandidateOffset = 900,
                LastPrimaryOffset = 1000,
                EvidenceId = RespOrchestratorEvidence.Hard,
                IssuedUtc = Now.AddSeconds(-issuedSecondsAgo)
            };
        }

        [Fact]
        public void PrimaryDiesAndTheBestReplicaIsPromotedWithHardEvidence()
        {
            var action = Plan(Dead, Snapshot(State(), unreachable: 3), Unreachable(500) with
            {
                LastPrimaryOffset = 1000
            });

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(Key(3));
            action.PrimaryNodeKey.Should().Be(Key(1));
            action.EvidenceId.Should().Be(RespOrchestratorEvidence.Hard);
            action.DegradedQuorum.Should().BeFalse();
            action.CandidateOffset.Should().Be(950);
            action.LastPrimaryOffset.Should().Be(1000);
            action.EventTypeId.Should().Be(RespOrchestratorEventType.FailoverStarted);
        }

        [Fact]
        public void FrozenPrimaryWaitsForTheSilentWindow()
        {
            var frozen = Garnet(Down(1), Replica(2), Replica(3));
            var snapshot = Snapshot(State(), unreachable: 3, evidence: RespOrchestratorEvidence.Silent);

            Plan(frozen, snapshot, Unreachable(2999)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.ConfirmWindowNotElapsed);

            var action = Plan(frozen, snapshot, Unreachable(3000));

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.EvidenceId.Should().Be(RespOrchestratorEvidence.Silent);
        }

        [Fact]
        public void HardEvidenceUsesTheHardWindow()
        {
            var snapshot = Snapshot(State(), unreachable: 3);

            Plan(Dead, snapshot, Unreachable(499)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.ConfirmWindowNotElapsed);
            Plan(Dead, snapshot, Unreachable(500)).Kind.Should().Be(RespPlannedActionKind.Promote);
        }

        [Fact]
        public void OneSilentVoteAmongHardOnesUsesTheSilentWindow()
        {
            var snapshot = Snapshot(State(), unreachable: 3);
            var observers = snapshot.Observers.ToDictionary(pair => pair.Key, pair => pair.Value);
            observers["app2"] = observers["app2"] with { EvidenceId = RespOrchestratorEvidence.Silent };

            Plan(Dead, snapshot with { Observers = observers }, Unreachable(1000)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.ConfirmWindowNotElapsed);
        }

        [Fact]
        public void LeaderDiesWithThePrimaryAndAFollowerActsOnlyAfterTheGrace()
        {
            var snapshot = Snapshot(State(), unreachable: 3);

            var first = Plan(Dead, snapshot, Unreachable(), false);
            first.Kind.Should().Be(RespPlannedActionKind.Wait);
            first.FailoverConditionsMet.Should().BeTrue();

            Plan(Dead, snapshot, Unreachable() with
            {
                FailoverConditionsMetFor = TimeSpan.FromMilliseconds(499)
            }, false).Kind.Should().Be(RespPlannedActionKind.Wait);

            Plan(Dead, snapshot, Unreachable() with
            {
                FailoverConditionsMetFor = TimeSpan.FromMilliseconds(500)
            }, false).Kind.Should().Be(RespPlannedActionKind.Promote);
        }

        [Fact]
        public void FollowerNeverProposesASecondPromotionWhileAnIntentExists()
        {
            var action = Plan(Dead, Snapshot(State() with { Intent = Intent() }, unreachable: 3), Seen(100) with
            {
                FailoverConditionsMetFor = TimeSpan.FromSeconds(5)
            }, false);

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void ZoneLostPromotesOnADegradedQuorumAndSaysSo()
        {
            var action = Plan(Dead, Snapshot(State(), 2, 2, 7), Unreachable());

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.DegradedQuorum.Should().BeTrue();
        }

        [Fact]
        public void ZoneLostWithTheStrictSettingIsWithheld()
        {
            var action = Plan(Dead, Snapshot(State(), 2, 2, 7), Unreachable(),
                settings: Settings with { StrictObserverQuorum = true });

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.ReasonId.Should().Be(RespOrchestratorWithheldReason.StrictQuorum);
            action.EventTypeId.Should().Be(RespOrchestratorEventType.FailoverWithheld);
        }

        [Fact]
        public void OneInstanceThatCannotReachThePrimaryCausesNoFailover()
        {
            var action = Plan(Garnet(Down(1), Replica(2), Replica(3)), Snapshot(State(), unreachable: 1),
                Unreachable());

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.ReasonId.Should().Be(RespOrchestratorWithheldReason.ObserversDisagree);
        }

        [Fact]
        public void NoInstanceReachingALivePrimaryFailsOverAfterTheSilentWindow()
        {
            var action = Plan(Garnet(Down(1), Replica(2), Replica(3)),
                Snapshot(State(), unreachable: 3, evidence: RespOrchestratorEvidence.Silent), Unreachable(3000));

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
        }

        [Fact]
        public void ReplicaDiesAndNothingIsDone()
        {
            Plan(Garnet(Primary(1), Replica(2), Down(3)), Snapshot(State())).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void PartitionBetweenStoreNodesCausesNoFailover()
        {
            Plan(Garnet(Primary(1), Replica(2, linkUp: false), Replica(3, linkUp: false)), Snapshot(State()))
                .Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void AllInstancesRestartedAndTheIntentInFlightIsResumedOnTheSameTarget()
        {
            var action = Plan(Garnet(Down(1), Replica(2, offset: 100), Replica(3, offset: 999)),
                Snapshot(State() with { Intent = Intent() }, unreachable: 3), Seen(1000));

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(Key(2));
        }

        [Fact]
        public void ActorDiesMidPromotionAndTheNextCompletesIt()
        {
            var action = Plan(Garnet(Down(1), Primary(2, generation: 2), Replica(3, 2)),
                Snapshot(State() with { Intent = Intent() }, unreachable: 3), Seen(1000), false);

            action.Kind.Should().Be(RespPlannedActionKind.CompletePromotion);
            action.NodeKey.Should().Be(Key(2));
            action.Generation.Should().Be(2);
            action.EventTypeId.Should().Be(RespOrchestratorEventType.FailoverCompleted);
        }

        [Fact]
        public void IntentIsLeftAloneWhileThePromotionIsInProgress()
        {
            var target = Replica(2) with { PromotionState = RespPromotionState.InProgress };

            Plan(Garnet(Down(1), target, Replica(3)), Snapshot(State() with { Intent = Intent() }), Seen(1000))
                .Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void ALateCommittedIntentNeverFailsOverARecoveredPrimary()
        {
            var action = Plan(Healthy, Snapshot(State() with { Intent = Intent() }), Seen(5000));

            action.Kind.Should().Be(RespPlannedActionKind.AbandonPromotion);
            action.NodeKey.Should().Be(Key(2));
            action.NodeEndpoint.Should().Be(At(2));
            action.ReasonId.Should().Be(RespOrchestratorWithheldReason.ObserversDisagree);
        }

        [Fact]
        public void AnIntentIsAbandonedWhenTheObserversNoLongerJudgeThePrimaryDead()
        {
            Plan(Dead, Snapshot(State() with { Intent = Intent() }, unreachable: 1), Seen(1000)).Kind.Should()
                .Be(RespPlannedActionKind.AbandonPromotion);
        }

        [Fact]
        public void AnIntentIsAbandonedWhenNoObserverQuorumCanBeFormed()
        {
            var action = Plan(Dead, Snapshot(State() with { Intent = Intent() }, 1, 1, 5), Seen(1000));

            action.Kind.Should().Be(RespPlannedActionKind.AbandonPromotion);
            action.ReasonId.Should().Be(RespOrchestratorWithheldReason.ObserverQuorumNotMet);
        }

        [Fact]
        public void AnIntentIsNotAbandonedWhileItsCommandMayStillBeInFlight()
        {
            Plan(Healthy, Snapshot(State() with { Intent = Intent() }), Seen(999)).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void APromotionInProgressIsNotAbandonedWhenThePrimaryReturns()
        {
            var target = Replica(2) with { PromotionState = RespPromotionState.InProgress };

            Plan(Garnet(Primary(1), target, Replica(3)), Snapshot(State() with { Intent = Intent() }), Seen(5000)).Kind
                .Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void ACompletedPromotionIsCompletedEvenWhenThePrimaryReturns()
        {
            Plan(Garnet(Primary(1), Primary(2, generation: 2), Replica(3)),
                    Snapshot(State() with { Intent = Intent() }), Seen(30000)).Kind.Should()
                .Be(RespPlannedActionKind.CompletePromotion);
        }

        [Fact]
        public void AnOldPrimaryBackAsAReplicaDoesNotAbandonAPromotionNotYetSeen()
        {
            Plan(Garnet(Replica(1, 2), Down(2), Replica(3, 2)), Snapshot(State() with { Intent = Intent() }),
                Seen(1000)).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void ASuccessorWaitsForItsOwnConfirmWindowBeforeReissuing()
        {
            var snapshot = Snapshot(State() with { Intent = Intent() }, unreachable: 3);

            Plan(Dead, snapshot, Seen(1000, 499)).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(Dead, snapshot, Seen(1000, 500)).Kind.Should().Be(RespPlannedActionKind.Promote);
        }

        [Fact]
        public void AnInstanceThatStillReachesThePrimaryNeitherReissuesNorAbandonsAgainstTheQuorum()
        {
            Plan(Healthy, Snapshot(State() with { Intent = Intent() }, unreachable: 3), Seen(1000)).Kind
                .Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void IntentIsAbandonedAfterTheTimeout()
        {
            var action = Plan(Dead, Snapshot(State() with { Intent = Intent() }), Seen(10000));

            action.Kind.Should().Be(RespPlannedActionKind.AbandonPromotion);
            action.EventTypeId.Should().Be(RespOrchestratorEventType.FailoverTimedOut);
        }

        [Fact]
        public void NewGarnetClusterIsFormedOnTheFirstNodeAfterThreeSeconds()
        {
            var unformed = Unjoined(Empty(1), Empty(2), Empty(3), Empty(4));
            var snapshot = Snapshot(null);

            var waiting = Plan(unformed, snapshot);
            waiting.Kind.Should().Be(RespPlannedActionKind.Wait);
            waiting.FormationConditionsMet.Should().BeTrue();

            var windows = new RespLocalWindows { FormationConditionsMetFor = TimeSpan.FromSeconds(3) };
            var action = Plan(unformed, snapshot, windows);

            action.Kind.Should().Be(RespPlannedActionKind.FormTopology);
            action.NodeKey.Should().Be(Key(1));
            action.Generation.Should().Be(1);
            Plan(unformed, snapshot, windows, false).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void FormationWaitsForEveryNodeUnlessTheMinimumIsLowered()
        {
            var unformed = Unjoined(Empty(1), Empty(2), Down(3));
            var windows = new RespLocalWindows { FormationConditionsMetFor = TimeSpan.FromSeconds(5) };

            var waiting = Plan(unformed, Snapshot(null), windows);
            waiting.Kind.Should().Be(RespPlannedActionKind.Wait);
            waiting.FormationConditionsMet.Should().BeFalse();

            Plan(unformed, Snapshot(null), windows, settings: Settings with { BootstrapMinimumNodes = 2 })
                .Kind.Should().Be(RespPlannedActionKind.FormTopology);
        }

        [Fact]
        public void StateHoldingOnlyARosterStillAllowsFormation()
        {
            Plan(Unjoined(Empty(1), Empty(2)), Snapshot(new RespOrchestratorState()), new RespLocalWindows
            {
                FormationConditionsMetFor = TimeSpan.FromSeconds(3)
            }).Kind.Should().Be(RespPlannedActionKind.FormTopology);
        }

        [Fact]
        public void NeverFormsWhenStateNamesAPrimary()
        {
            var action = Plan(Unjoined(Empty(2), Empty(3)), Snapshot(State()), new RespLocalWindows
            {
                FormationConditionsMetFor = TimeSpan.FromMinutes(1)
            });

            action.Kind.Should().NotBe(RespPlannedActionKind.FormTopology);
        }

        [Fact]
        public void SeveralEmptyRedisPrimariesAreFormed()
        {
            var action = Plan(Redis(Empty(1), Empty(2), Empty(3)), Snapshot(null), new RespLocalWindows
            {
                FormationConditionsMetFor = TimeSpan.FromSeconds(3)
            });

            action.Kind.Should().Be(RespPlannedActionKind.FormTopology);
            action.NodeKey.Should().Be(At(1).ToString());
            action.Generation.Should().BeNull();
        }

        [Fact]
        public void RedisReplicasOfAMissingPrimaryAreNeverFormedOver()
        {
            Plan(Redis(Down(1), Replica(2, linkUp: false), Replica(3, linkUp: false)), Snapshot(null),
                new RespLocalWindows { FormationConditionsMetFor = TimeSpan.FromSeconds(30) },
                settings: Settings with { BootstrapMinimumNodes = 2 }).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void FreshlyFormedRedisPrimaryWithoutKeysHasItsReplicasAttached()
        {
            var action = Plan(Redis(Empty(1), Empty(2)), Snapshot(RedisState()));

            action.Kind.Should().Be(RespPlannedActionKind.DemoteStalePrimary);
            action.NodeKey.Should().Be(At(2).ToString());
        }

        [Fact]
        public void AnIntentWithAnOldWriterClockIsNeitherTakenOverNorAbandonedOnFirstSight()
        {
            var snapshot = Snapshot(State() with { Intent = Intent(600) }, unreachable: 3);

            Plan(Dead, snapshot, Seen(100), false).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(Dead, snapshot, Unreachable(), false).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(Healthy, Snapshot(State() with { Intent = Intent(600) }), Seen(100)).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
            Plan(Dead, snapshot, Seen(10000), false).Kind.Should().Be(RespPlannedActionKind.AbandonPromotion);
        }

        private static RespOrchestratorState Abandoned(int secondsAgo = 1)
        {
            return State().WithAbandonedTarget(Key(2), At(2).ToString(), Now.AddSeconds(-secondsAgo));
        }

        private static RespLocalWindows AbandonedSeen(RespOrchestratorState state, int seconds)
        {
            return Unreachable() with
            {
                AbandonedSeenEntry = state.AbandonedEntry,
                AbandonedSeenFor = TimeSpan.FromSeconds(seconds)
            };
        }

        [Fact]
        public void AnUnreachableAbandonedTargetHoldsTheNextFailoverUntilTheLocalCooldownPasses()
        {
            var observation = Garnet(Down(1), Down(2), Replica(3, linkUp: false));
            var state = Abandoned(600);
            var snapshot = Snapshot(state, unreachable: 3);

            Plan(observation, snapshot, AbandonedSeen(state, 29)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.AbandonedTargetUnsettled);

            var action = Plan(observation, snapshot, AbandonedSeen(state, 30));

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(Key(3));
        }

        [Fact]
        public void ANewLeaderWaitsTheFullCooldownAndAChangedEntryRestartsIt()
        {
            var observation = Garnet(Down(1), Down(2), Replica(3, linkUp: false));
            var state = Abandoned(600);

            Plan(observation, Snapshot(state, unreachable: 3), Unreachable()).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.AbandonedTargetUnsettled);
            Plan(observation, Snapshot(Abandoned(599), unreachable: 3), AbandonedSeen(state, 60)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.AbandonedTargetUnsettled);
        }

        [Fact]
        public void ASettledAbandonedTargetIsAnOrdinaryCandidateAtOnce()
        {
            var action = Plan(Garnet(Down(1), Replica(2, linkUp: false), Down(3)),
                Snapshot(Abandoned(), unreachable: 3), Unreachable());

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(Key(2));
        }

        [Fact]
        public void AnAbandonedTargetStillInProgressHoldsTheFailover()
        {
            var target = Replica(2, linkUp: false) with { PromotionState = RespPromotionState.InProgress };

            Plan(Garnet(Down(1), target, Replica(3, linkUp: false)), Snapshot(Abandoned(), unreachable: 3),
                Unreachable()).ReasonId.Should().Be(RespOrchestratorWithheldReason.AbandonedTargetUnsettled);
        }

        [Fact]
        public void AbandonedFieldsAreSetByAbandonmentAndClearedByCompletion()
        {
            var abandoned = (State() with { Intent = Intent() }).WithAbandonedTarget(Key(2), At(2).ToString(), Now);

            abandoned.Intent.Should().BeNull();
            abandoned.AbandonedTargetNodeKey.Should().Be(Key(2));
            abandoned.AbandonedTargetEndpoint.Should().Be(At(2).ToString());
            abandoned.AbandonedUtc.Should().Be(Now);
            abandoned.WithoutAbandonedTarget().Should().Match<RespOrchestratorState>(state =>
                state.AbandonedTargetNodeKey == null && state.AbandonedTargetEndpoint == null
                                                     && state.AbandonedUtc == null);
        }

        [Fact]
        public void AnEmptyRedisStatePrimaryDemotesAReturningNodeWithKeysAndNeverAdoptsIt()
        {
            var action = Plan(Redis(Primary(1), Empty(2)), Snapshot(RedisState(2)));

            action.Kind.Should().Be(RespPlannedActionKind.DemoteStalePrimary);
            action.NodeKey.Should().Be(At(1).ToString());
            Plan(Redis(Primary(1), Empty(2)), Snapshot(RedisState(2)), isLeader: false).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void ARedisStatePrimaryThatNowReplicatesAnotherHasThatPrimaryAdopted()
        {
            var action = Plan(Redis(Replica(1, 2), Primary(2)), Snapshot(RedisState()));

            action.Kind.Should().Be(RespPlannedActionKind.AdoptPrimary);
            action.NodeKey.Should().Be(At(2).ToString());
        }

        [Fact]
        public void AnUnreachableRedisStatePrimaryIsSupersededOnlyByAPrimaryWithAFollower()
        {
            var followed = Plan(Redis(Down(1), Primary(2), Replica(3, 2)), Snapshot(RedisState()));

            followed.Kind.Should().Be(RespPlannedActionKind.AdoptPrimary);
            followed.NodeKey.Should().Be(At(2).ToString());

            var alone = Plan(Redis(Down(1), Primary(2), Down(3)), Snapshot(RedisState()), new RespLocalWindows
            {
                SplitOwnershipFor = TimeSpan.FromSeconds(3)
            });

            alone.Kind.Should().Be(RespPlannedActionKind.Wait);
            alone.EventTypeId.Should().Be(RespOrchestratorEventType.SplitOwnership);
        }

        [Fact]
        public void ALoneRedisPrimaryWithKeysAndNoStateIsNotAdoptedWhileOthersAreUnseen()
        {
            var action = Plan(Redis(Primary(1), Down(2)), Snapshot(null));

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.EventTypeId.Should().Be(RespOrchestratorEventType.PrimaryRoleLost);
        }

        [Fact]
        public void ReplicasAtZeroAndAheadChooseTheOneAhead()
        {
            Plan(Garnet(Down(1), Replica(2, offset: 0, linkUp: false), Replica(3, offset: 500, linkUp: false)),
                Snapshot(State(), unreachable: 3), Unreachable()).NodeKey.Should().Be(Key(3));
        }

        [Theory]
        [InlineData(0L, true)]
        [InlineData(9000L, false)]
        [InlineData(null, false)]
        public void ReplicasAtZeroArePromotedOnlyForAnEmptyStore(long? lastPrimaryOffset, bool promoted)
        {
            var observation = Garnet(Down(1), Replica(2, offset: 0, linkUp: false),
                Replica(3, offset: 0, linkUp: false));

            var action = Plan(observation, Snapshot(State(), unreachable: 3),
                Unreachable() with { LastPrimaryOffset = lastPrimaryOffset });

            action.Kind.Should().Be(promoted ? RespPlannedActionKind.Promote : RespPlannedActionKind.Wait);
            action.NodeKey.Should().Be(promoted ? Key(2) : null);
            action.ReasonId.Should().Be(promoted
                ? null
                : RespOrchestratorWithheldReason.CandidateNotSynchronised);
        }

        [Fact]
        public void AnUnknownOffsetIsNeverChosenOverAPositiveOne()
        {
            var unknown = Replica(2, linkUp: false) with { ReplicationOffset = null };

            Plan(Garnet(Down(1), unknown, Replica(3, offset: 1, linkUp: false)), Snapshot(State(), unreachable: 3),
                Unreachable()).NodeKey.Should().Be(Key(3));
        }

        private static RespTopologyObservation Orphaned => Garnet(Replica(1, 9, linkUp: false),
            Replica(2, 9, linkUp: false));

        private static RespLocalWindows Orphan(int followedMilliseconds = 3000, int noOwnerMilliseconds = 3000)
        {
            return new RespLocalWindows
            {
                NoOwnerFor = TimeSpan.FromMilliseconds(noOwnerMilliseconds),
                FollowedUnreachableFor = TimeSpan.FromMilliseconds(followedMilliseconds),
                LastPrimaryOffset = 1000
            };
        }

        [Fact]
        public void AStatePrimaryFollowingADeadNodeIsReseatedOnACarriedVoteAfterTheWindows()
        {
            var snapshot = FollowedSnapshot(State(), 9);

            var action = Plan(Orphaned, snapshot, Orphan());

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(Key(1));
            action.PrimaryNodeKey.Should().Be(Key(9));
            action.EvidenceId.Should().Be(RespOrchestratorEvidence.Silent);
            Plan(Orphaned, snapshot, Orphan(noOwnerMilliseconds: 2999)).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(Orphaned, snapshot, Orphan(2999)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.ConfirmWindowNotElapsed);
            Plan(Orphaned, snapshot, Orphan(), false).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(Orphaned, FollowedSnapshot(State() with { LastFailoverUtc = Now.AddHours(-1) }, 9), Orphan())
                .ReasonId.Should().Be(RespOrchestratorWithheldReason.Cooldown);
        }

        [Theory]
        [InlineData(3, 1, 3, RespOrchestratorWithheldReason.ObserversDisagree)]
        [InlineData(3, 0, 3, RespOrchestratorWithheldReason.ObserversDisagree)]
        [InlineData(1, 1, 5, RespOrchestratorWithheldReason.ObserverQuorumNotMet)]
        public void TheLeaderAloneNeverReseats(int live, int unreachable, int roster,
            RespOrchestratorWithheldReason reason)
        {
            var action = Plan(Orphaned, FollowedSnapshot(State(), 9, live, unreachable, roster), Orphan());

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.ReasonId.Should().Be(reason);
        }

        [Fact]
        public void AReseatNeedsTheNodeToBeSynchronised()
        {
            var empty = Garnet(Replica(1, 9, 0, false), Replica(2, 9, linkUp: false));

            Plan(empty, FollowedSnapshot(State(), 9), Orphan()).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.CandidateNotSynchronised);
            Plan(empty, FollowedSnapshot(State(), 9), Orphan() with { LastPrimaryOffset = 0 }).Kind.Should()
                .Be(RespPlannedActionKind.Promote);
        }

        private static RespOrchestratorState Reseating => State() with
        {
            Intent = new RespFailoverIntent
            {
                KindId = RespPlannedActionKind.Promote,
                ByInstance = "app9",
                TargetNodeKey = Key(1),
                TargetEndpoint = At(1).ToString(),
                FromPrimaryNodeKey = Key(9),
                IssuedUtc = Now
            }
        };

        private static RespLocalWindows ReseatSeen(int milliseconds, int followedMilliseconds = 3000)
        {
            return Orphan(followedMilliseconds) with { IntentSeenFor = TimeSpan.FromMilliseconds(milliseconds) };
        }

        [Fact]
        public void AReseatIntentIsReissuedOnlyWhileTheVoteAndWindowStillHold()
        {
            var snapshot = FollowedSnapshot(Reseating, 9);

            Plan(Orphaned, snapshot, ReseatSeen(1000)).Kind.Should().Be(RespPlannedActionKind.Promote);
            Plan(Orphaned, snapshot, ReseatSeen(1000, 2999)).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void AReseatIntentIsAbandonedWhenTheVoteIsLostOrTheFollowedNodeReturns()
        {
            Plan(Orphaned, FollowedSnapshot(Reseating, 9, unreachable: 1), ReseatSeen(1000)).Kind.Should()
                .Be(RespPlannedActionKind.AbandonPromotion);
            Plan(Orphaned, FollowedSnapshot(Reseating, 9, unreachable: 1), ReseatSeen(999)).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
            Plan(Garnet(Replica(1, 9), Primary(9)), FollowedSnapshot(Reseating, 9), ReseatSeen(1000)).Kind
                .Should().Be(RespPlannedActionKind.AbandonPromotion);
        }

        [Fact]
        public void AReseatIntentWhoseTargetBecamePrimaryIsCompleted()
        {
            Plan(Garnet(Primary(1, generation: 2), Replica(2)), FollowedSnapshot(Reseating, 9), ReseatSeen(1000))
                .Kind.Should().Be(RespPlannedActionKind.CompletePromotion);
        }

        [Fact]
        public void AStatePrimaryFollowingAReachableNodeWaitsAndReportsOncePerMinute()
        {
            var observation = Garnet(Replica(1, 2), Replica(2, 9));
            var windows = new RespLocalWindows { NoOwnerFor = TimeSpan.FromMinutes(1) };

            var first = Plan(observation, Snapshot(State()), windows);

            first.Kind.Should().Be(RespPlannedActionKind.Wait);
            first.EventTypeId.Should().Be(RespOrchestratorEventType.PrimaryRoleLost);
            Plan(observation, Snapshot(State()), windows with
            {
                SinceEventReported = new Dictionary<RespOrchestratorEventType, TimeSpan>
                {
                    [RespOrchestratorEventType.PrimaryRoleLost] = TimeSpan.FromSeconds(59)
                }
            }).EventTypeId.Should().BeNull();
        }

        [Fact]
        public void FormationBlockedByAReplicaOrALostPrimaryKeyIsReported()
        {
            var blocked = Plan(Unjoined(Empty(1), Replica(2, 9)), Snapshot(null));

            blocked.NoOwnerSeen.Should().BeTrue();
            blocked.EventTypeId.Should().Be(RespOrchestratorEventType.PrimaryRoleLost);
            Plan(Unjoined(Empty(1), Empty(2)), Snapshot(new RespOrchestratorState { Formed = true })).EventTypeId
                .Should().Be(RespOrchestratorEventType.PrimaryRoleLost);
        }

        [Fact]
        public void LostStateIsRebuiltByAdoptingTheObservedPrimaryOnFirstSight()
        {
            var action = Plan(Healthy, Snapshot(null));

            action.Kind.Should().Be(RespPlannedActionKind.AdoptPrimary);
            action.NodeKey.Should().Be(Key(1));
            action.EventTypeId.Should().Be(RespOrchestratorEventType.PrimaryAdopted);
            Plan(Healthy, Snapshot(null), isLeader: false).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void APrimaryAtAHigherGenerationIsAdopted()
        {
            var action = Plan(Garnet(Down(1), Primary(2, generation: 5), Replica(3, 2)), Snapshot(State()));

            action.Kind.Should().Be(RespPlannedActionKind.AdoptPrimary);
            action.NodeKey.Should().Be(Key(2));
        }

        [Fact]
        public void EtcdDownStopsEveryAction()
        {
            var action = Plan(Dead, Snapshot(State(), unreachable: 3), Unreachable(),
                sinceEtcd: TimeSpan.FromSeconds(10));

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.ReasonId.Should().Be(RespOrchestratorWithheldReason.EtcdUnavailable);
            Plan(Healthy, Snapshot(null), sinceEtcd: TimeSpan.FromSeconds(10)).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void WipedReplicaIsForgottenBeforeItIsMet()
        {
            var healthy = Garnet(Primary(1), Replica(2), Replica(3));
            var wiped = Empty(3) with
            {
                NodeKey = "fresh",
                KnownNodes = [new RespKnownNode { NodeKey = "fresh", Endpoint = At(3), IsSelf = true }]
            };
            var observation = healthy with { Nodes = [healthy.Nodes[0], healthy.Nodes[1], wiped] };

            var action = Plan(observation, Snapshot(State()));

            action.Kind.Should().Be(RespPlannedActionKind.ForgetNode);
            action.NodeKey.Should().Be(Key(3));
            action.OnEndpoints.Should().Equal(At(1), At(2), At(3));

            var forgotten = healthy.Nodes[0] with
            {
                KnownNodes = [.. healthy.Nodes[0].KnownNodes.Where(known => known.NodeKey != Key(3))]
            };

            var meet = Plan(observation with { Nodes = [forgotten, healthy.Nodes[1], wiped] }, Snapshot(State()));

            meet.Kind.Should().Be(RespPlannedActionKind.MeetNode);
            meet.NodeKey.Should().Be("fresh");
        }

        [Fact]
        public void WipedPrimaryIsUnreachableByIdentityAndReplaced()
        {
            var observation = Garnet(Down(1), Replica(2, linkUp: false), Replica(3, linkUp: false));
            var wiped = Empty(1) with { NodeKey = "fresh" };

            var action = Plan(observation with { Nodes = [wiped, observation.Nodes[1], observation.Nodes[2]] },
                Snapshot(State(), unreachable: 3), Unreachable());

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(Key(2));
        }

        [Fact]
        public void ReturnedStaleGarnetPrimaryIsAttachedOnceEmpty()
        {
            var action = Plan(Garnet(Empty(1), Primary(2, generation: 2), Replica(3, 2)),
                Snapshot(State(2) with { PrimaryGeneration = 2 }));

            action.Kind.Should().Be(RespPlannedActionKind.AttachReplica);
            action.NodeKey.Should().Be(Key(1));
            action.PrimaryNodeKey.Should().Be(Key(2));
        }

        [Fact]
        public void RedisStalePrimaryIsDemotedAtOnce()
        {
            var action = Plan(Redis(Primary(1), Primary(2), Replica(3, 2)), Snapshot(RedisState(2)),
                new RespLocalWindows { SinceLastMaintenanceAction = TimeSpan.Zero });

            action.Kind.Should().Be(RespPlannedActionKind.DemoteStalePrimary);
            action.NodeKey.Should().Be(At(1).ToString());
            action.PrimaryNodeKey.Should().Be(At(2).ToString());
        }

        [Fact]
        public void RedisPrimariesAreNotDemotedWithoutStateToChooseBetweenThem()
        {
            var action = Plan(Redis(Primary(1), Primary(2)), Snapshot(null));

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.SplitOwnershipSeen.Should().BeTrue();
            action.EventTypeId.Should().Be(RespOrchestratorEventType.PrimaryRoleLost);
        }

        [Fact]
        public void ReturnedRedisPrimaryIsNotAdoptedWhileReplicasWaitOnTheStatePrimary()
        {
            var action = Plan(Redis(Primary(1), Down(2), Replica(3, 2, linkUp: false)),
                Snapshot(RedisState(2), unreachable: 3), Unreachable());

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.NodeKey.Should().Be(At(3).ToString());
        }

        [Fact]
        public void LaggingReplicaIsPromotedWithoutDelay()
        {
            var action = Plan(Garnet(Down(1), Replica(2, offset: 1, linkUp: false)),
                Snapshot(State(), unreachable: 3), Unreachable() with { LastPrimaryOffset = 5000000 });

            action.Kind.Should().Be(RespPlannedActionKind.Promote);
            action.CandidateOffset.Should().Be(1);
            action.LastPrimaryOffset.Should().Be(5000000);
        }

        private static RespLocalWindows FailoverSeen(RespOrchestratorState state, int seconds)
        {
            return Unreachable() with
            {
                LastFailoverSeenEntry = state.LastFailoverEntry,
                LastFailoverSeenFor = TimeSpan.FromSeconds(seconds)
            };
        }

        [Fact]
        public void FlappingPrimaryIsHeldByTheLocallyTimedCooldown()
        {
            var state = State() with { LastFailoverUtc = Now.AddHours(-1), FailoverCount = 1 };
            var snapshot = Snapshot(state, unreachable: 3);

            Plan(Dead, snapshot, FailoverSeen(state, 29)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.Cooldown);
            Plan(Dead, snapshot, FailoverSeen(state, 30)).Kind.Should().Be(RespPlannedActionKind.Promote);
        }

        [Fact]
        public void AnUnseenOrChangedLastFailoverStartsTheCooldownAgain()
        {
            var state = State() with { LastFailoverUtc = Now.AddHours(-1), FailoverCount = 1 };
            var changed = state with { FailoverCount = 2 };

            Plan(Dead, Snapshot(state, unreachable: 3), Unreachable()).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.Cooldown);
            Plan(Dead, Snapshot(changed, unreachable: 3), FailoverSeen(state, 60)).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.Cooldown);
        }

        [Theory]
        [InlineData(RespOrchestratorMode.Refused)]
        [InlineData(RespOrchestratorMode.ObserveOnly)]
        [InlineData(RespOrchestratorMode.Idle)]
        public void NothingIsDoneForSentinelRedisClusterOrAnIdleTopology(RespOrchestratorMode mode)
        {
            Plan(Dead with { Mode = mode }, Snapshot(State(), unreachable: 3), Unreachable()).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void SwitchedOffNothingIsDone()
        {
            Plan(Unjoined(Empty(1), Empty(2)), Snapshot(null), new RespLocalWindows
            {
                FormationConditionsMetFor = TimeSpan.FromMinutes(1)
            }, settings: Settings with { Enabled = false }).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void PromotionIsWithheldBelowTheMinimumObservers()
        {
            Plan(Dead, Snapshot(State(), 1, 1, 5), Unreachable()).ReasonId.Should()
                .Be(RespOrchestratorWithheldReason.ObserverQuorumNotMet);
        }

        [Fact]
        public void PromotionIsWithheldWithoutACandidate()
        {
            var observation = Garnet(Down(1), Replica(2), Down(3));
            var orphan = observation.Nodes[1] with { IsPrimary = true, PrimaryNodeKey = null };

            Plan(observation with { Nodes = [observation.Nodes[0], orphan] }, Snapshot(State(), unreachable: 3),
                Unreachable()).ReasonId.Should().Be(RespOrchestratorWithheldReason.NoCandidate);
        }

        [Fact]
        public void AWithheldFailoverIsReportedOncePerReasonPerMinute()
        {
            var snapshot = Snapshot(State(), 1, 1, 5);
            var reported = Unreachable() with
            {
                SinceWithheldReported = new Dictionary<RespOrchestratorWithheldReason, TimeSpan>
                {
                    [RespOrchestratorWithheldReason.ObserverQuorumNotMet] = TimeSpan.FromSeconds(59)
                }
            };

            Plan(Dead, snapshot, Unreachable()).EventTypeId.Should()
                .Be(RespOrchestratorEventType.FailoverWithheld);
            Plan(Dead, snapshot, reported).EventTypeId.Should().BeNull();
            Plan(Dead, snapshot, Unreachable(1000)).EventTypeId.Should().BeNull();
        }

        [Fact]
        public void CandidateTiesGoToConfiguredOrder()
        {
            Plan(Garnet(Down(1), Replica(3, linkUp: false), Replica(2, linkUp: false)),
                Snapshot(State(), unreachable: 3), Unreachable()).NodeKey.Should().Be(Key(3));
        }

        [Fact]
        public void OwnershipIsRestoredOnlyWhenTheIdentityMatches()
        {
            var bare = Garnet(Primary(1, ownsData: false), Replica(2));

            Plan(bare, Snapshot(State())).Kind.Should().Be(RespPlannedActionKind.RestoreOwnership);

            var stranger = Unjoined(Empty(1) with { NodeKey = "fresh" }, Empty(2));
            var action = Plan(stranger, Snapshot(State()));

            action.Kind.Should().Be(RespPlannedActionKind.Wait);
            action.EventTypeId.Should().Be(RespOrchestratorEventType.StateForeign);
        }

        [Fact]
        public void AReplicaThatOwnsDataIsNeverAttached()
        {
            var observation = Garnet(Primary(1), Replica(2, 9));
            var owner = observation.Nodes[1] with { OwnsData = true };

            Plan(observation with { Nodes = [observation.Nodes[0], owner] }, Snapshot(State())).Kind.Should()
                .Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void GenerationIsHardenedBeforeAnyOtherMaintenance()
        {
            var observation = Garnet(Primary(1, generation: 0), Empty(2));

            Plan(observation, Snapshot(State())).Kind.Should().Be(RespPlannedActionKind.HardenGeneration);
            Plan(observation, Snapshot(State()), new RespLocalWindows
            {
                MaintenanceAttempts =
                [
                    new RespActionAttempt
                    {
                        Kind = RespPlannedActionKind.HardenGeneration, NodeEndpoint = At(1),
                        SinceLastAttempt = TimeSpan.FromSeconds(2), Attempts = 1
                    }
                ]
            }).Kind.Should().Be(RespPlannedActionKind.Wait);
        }

        [Fact]
        public void MaintenanceIsForTheLeaderOnlyAndOnePerSecond()
        {
            var observation = Garnet(Primary(1), Empty(2), Empty(3));

            Plan(observation, Snapshot(State()), isLeader: false).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(observation, Snapshot(State()), new RespLocalWindows
            {
                SinceLastMaintenanceAction = TimeSpan.FromMilliseconds(999)
            }).Kind.Should().Be(RespPlannedActionKind.Wait);
            Plan(observation, Snapshot(State())).NodeKey.Should().Be(Key(2));
        }

        [Fact]
        public void TheSameActionIsSpacedAndReportedWhenNotConverging()
        {
            var observation = Garnet(Primary(1), Empty(2), Empty(3));
            var attempt = new RespActionAttempt
            {
                Kind = RespPlannedActionKind.AttachReplica, NodeEndpoint = At(2),
                SinceLastAttempt = TimeSpan.FromSeconds(2), Attempts = 5
            };

            Plan(observation, Snapshot(State()), new RespLocalWindows { MaintenanceAttempts = [attempt] })
                .NodeKey.Should().Be(Key(3));

            var action = Plan(observation, Snapshot(State()), new RespLocalWindows
            {
                MaintenanceAttempts = [attempt with { SinceLastAttempt = TimeSpan.FromSeconds(3) }]
            });

            action.NodeKey.Should().Be(Key(2));
            action.EventTypeId.Should().Be(RespOrchestratorEventType.ActionNotConverging);
        }
    }
}