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
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Xunit;
using static Jube.Test.Cache.Orchestrator.RespOrchestratorScenario;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespOrchestratorQuorumEvaluatorTests
    {
        private static RespTopologyObservation Healthy => Garnet(Primary(1), Replica(2), Replica(3));

        private static RespTopologyObservation Dead => Garnet(Down(1), Replica(2, linkUp: false),
            Replica(3, linkUp: false));

        [Theory]
        [InlineData(1, 1, 2, false, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(2, 2, 2, true, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(2, 1, 2, false, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(3, 2, 2, true, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(4, 3, 3, true, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(4, 2, 2, true, RespOrchestratorQuorumBasis.Degraded)]
        [InlineData(5, 3, 3, true, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(5, 2, 2, true, RespOrchestratorQuorumBasis.Degraded)]
        [InlineData(7, 3, 3, true, RespOrchestratorQuorumBasis.Degraded)]
        [InlineData(7, 1, 4, false, RespOrchestratorQuorumBasis.Roster)]
        [InlineData(5, 0, 3, false, RespOrchestratorQuorumBasis.Roster)]
        public void TheDenominatorIsTheRosterUntilHalfOfItOrMoreHasVanished(int roster, int live, int required,
            bool met, RespOrchestratorQuorumBasis basis)
        {
            var evaluation = Evaluate(Healthy, Snapshot(State(), live, 0, roster));

            evaluation.ObserverRoster.Should().Be(roster);
            evaluation.ObserversLive.Should().Be(live);
            evaluation.ObserverQuorumRequired.Should().Be(required);
            evaluation.ObserverQuorumMet.Should().Be(met);
            evaluation.ObserverQuorumBasisId.Should().Be(basis);
        }

        [Theory]
        [InlineData(5, 5, 2, false)]
        [InlineData(5, 5, 3, true)]
        [InlineData(4, 4, 2, false)]
        [InlineData(4, 4, 3, true)]
        public void AVoteNeedsMoreThanHalfOfTheRoster(int roster, int live, int votes, bool carried)
        {
            RespOrchestratorQuorumEvaluator.VoteCarried(Evaluate(Dead, Snapshot(State(), live, votes, roster)))
                .Should().Be(carried);
        }

        [Fact]
        public void ADegradedQuorumNeedsEveryLiveObserver()
        {
            RespOrchestratorQuorumEvaluator.VoteCarried(Evaluate(Dead, Snapshot(State(), 3, 2, 8)))
                .Should().BeFalse();
            RespOrchestratorQuorumEvaluator.VoteCarried(Evaluate(Dead, Snapshot(State(), 3, 3, 8)))
                .Should().BeTrue();
        }

        [Fact]
        public void AStrictQuorumNeverActsDegraded()
        {
            var evaluation = Evaluate(Dead, Snapshot(State(), 3, 3, 8),
                settings: Settings with { StrictObserverQuorum = true });

            evaluation.ObserverQuorumMet.Should().BeFalse();
            evaluation.ObserverQuorumRequired.Should().Be(5);
            RespOrchestratorQuorumEvaluator.VoteCarried(evaluation).Should().BeFalse();
            RespOrchestratorQuorumEvaluator.ObserverState(evaluation).Should().Be(RespOrchestratorQuorumState.Lost);
        }

        [Fact]
        public void BelowTheMinimumObserverQuorumIsLost()
        {
            var evaluation = Evaluate(Dead, Snapshot(State(), 1, 1, 2));

            evaluation.QuorumStateId.Should().Be(RespOrchestratorQuorumState.Lost);
            RespOrchestratorQuorumEvaluator.VoteCarried(evaluation).Should().BeFalse();
        }

        [Fact]
        public void VotesAboutAnotherPrimaryAreNotCounted()
        {
            var snapshot = Snapshot(State(), 3, 3);
            var stale = snapshot.Observers.ToDictionary(pair => pair.Key,
                pair => pair.Value with { PrimaryNodeKey = Key(9) });

            var evaluation = Evaluate(Dead, snapshot with { Observers = stale });

            evaluation.ObserversReportingPrimaryUnreachable.Should().Be(0);
            evaluation.ObserversLive.Should().Be(3);
        }

        [Theory]
        [InlineData(3, 3, 2, true)]
        [InlineData(3, 7, 3, false)]
        public void AnUnreadableObservationCountsAsALiveObserverThatSeesThePrimary(int live, int roster,
            int required, bool carried)
        {
            var snapshot = Snapshot(State(), live, live - 1, roster);
            var observers = snapshot.Observers.ToDictionary(pair => pair.Key, pair => pair.Value);
            observers[$"app{live}"] = new RespObserverReport { PrimaryReachable = true };

            var evaluation = Evaluate(Dead, snapshot with { Observers = observers });

            evaluation.ObserversLive.Should().Be(live);
            evaluation.ObserverRoster.Should().Be(roster);
            evaluation.ObserverQuorumRequired.Should().Be(required);
            evaluation.ObserversReportingPrimaryUnreachable.Should().Be(live - 1);
            RespOrchestratorQuorumEvaluator.VoteCarried(evaluation).Should().Be(carried);
        }

        [Fact]
        public void ALostRosterNeverLooksLikeAHealthyFullQuorum()
        {
            var snapshot = Snapshot(State(), 3, 3) with { State = State() };

            var evaluation = Evaluate(Dead, snapshot);

            evaluation.ObserverQuorumBasisId.Should().Be(RespOrchestratorQuorumBasis.Degraded);
            evaluation.ObserverQuorumRequired.Should().Be(3);
            RespOrchestratorQuorumEvaluator.VoteCarried(evaluation).Should().BeTrue();
            RespOrchestratorQuorumEvaluator.VoteCarried(Evaluate(Dead, Snapshot(State(), 3, 2) with
            {
                State = State()
            })).Should().BeFalse();
            Evaluate(Dead, snapshot, settings: Settings with { StrictObserverQuorum = true }).ObserverQuorumMet
                .Should().BeFalse();
        }

        [Fact]
        public void TheReportedCandidateFollowsTheSynchronisationRule()
        {
            var empty = Garnet(Down(1), Replica(2, offset: 0), Replica(3, offset: 0));

            Evaluate(empty, Snapshot(State())).CandidateEndpoint.Should().BeNull();
            Evaluate(Garnet(Primary(1, 0), Replica(2, offset: 0)), Snapshot(State())).CandidateEndpoint.Should()
                .Be(At(2).ToString());
        }

        [Fact]
        public void AStatePrimaryThatLostItsRoleIsNoPrimaryForRedundancy()
        {
            var evaluation = Evaluate(Garnet(Replica(1, 9), Replica(2)), Snapshot(State()));

            evaluation.PrimaryRoleLost.Should().BeTrue();
            evaluation.RedundancyId.Should().Be(RespOrchestratorRedundancy.NoPrimary);
            Evaluate(Healthy, Snapshot(State())).PrimaryRoleLost.Should().BeFalse();
        }

        [Fact]
        public void AReportCarriesAVoteAboutTheNodeADemotedStatePrimaryFollows()
        {
            var report = RespOrchestratorQuorumEvaluator.BuildReport(
                Garnet(Replica(1, 9, linkUp: false), Replica(2, 9, linkUp: false)), State(), null, Now);

            report.PrimaryReachable.Should().BeTrue();
            report.FollowedNodeKey.Should().Be(Key(9));
            report.FollowedReachable.Should().BeFalse();
            report.FollowedEvidenceId.Should().Be(RespOrchestratorEvidence.Hard);
            RespOrchestratorQuorumEvaluator.BuildReport(Healthy, State(), null, Now).FollowedNodeKey.Should()
                .BeNull();
        }

        [Fact]
        public void ADepartedInstanceLeavesTheDenominatorAtOnce()
        {
            var snapshot = Snapshot(State(), 2, 0, 4) with { Departed = ["app3", "app4"] };

            var evaluation = Evaluate(Healthy, snapshot);

            evaluation.ObserverRoster.Should().Be(2);
            evaluation.ObserverQuorumBasisId.Should().Be(RespOrchestratorQuorumBasis.Roster);
            evaluation.DepartedInstances.Should().Equal("app3", "app4");
            RespOrchestratorQuorumEvaluator.NextRoster(snapshot, Settings, Now).Keys.Should()
                .BeEquivalentTo("app1", "app2");
        }

        [Fact]
        public void ADepartedMarkerIsOverriddenByALiveObservation()
        {
            var snapshot = Snapshot(State()) with { Departed = ["app2"] };

            Evaluate(Healthy, snapshot).ObserverRoster.Should().Be(3);
            Evaluate(Healthy, snapshot).DepartedInstances.Should().BeEmpty();
            RespOrchestratorQuorumEvaluator.NextRoster(snapshot, Settings, Now).Should().ContainKey("app2");
        }

        [Fact]
        public void AVanishedInstanceLeavesOnlyAfterRetention()
        {
            var snapshot = Snapshot(State(), 2, 0, 3);

            RespOrchestratorQuorumEvaluator.NextRoster(snapshot, Settings, Now.AddSeconds(59)).Should()
                .ContainKey("app3");
            RespOrchestratorQuorumEvaluator.NextRoster(snapshot, Settings, Now.AddSeconds(60)).Should()
                .NotContainKey("app3");
            Evaluate(Healthy, snapshot).ObserverRoster.Should().Be(3);
        }

        [Fact]
        public void ANewLeaderExpiresNobodyUntilALeasePeriodHasPassed()
        {
            var snapshot = Snapshot(State(), 1, 0, 5);
            var fresh = snapshot with
            {
                Leader = snapshot.Leader with { AcquiredUtc = Now.AddMinutes(10) }
            };

            RespOrchestratorQuorumEvaluator.NextRoster(fresh, Settings, Now.AddMinutes(10).AddSeconds(5)).Should()
                .HaveCount(5);
            RespOrchestratorQuorumEvaluator.NextRoster(fresh, Settings, Now.AddMinutes(10).AddSeconds(6)).Should()
                .HaveCount(1);
            RespOrchestratorQuorumEvaluator.NextRoster(fresh with { Leader = null }, Settings, Now.AddHours(1))
                .Should().HaveCount(5);
        }

        [Fact]
        public void TheRosterIsRewrittenForMembershipAndToKeepLastSeenFresh()
        {
            var current = new Dictionary<string, DateTime> { ["app1"] = Now };

            RespOrchestratorQuorumEvaluator.RosterNeedsWrite(current,
                new Dictionary<string, DateTime> { ["app1"] = Now.AddSeconds(14) }, Settings).Should().BeFalse();
            RespOrchestratorQuorumEvaluator.RosterNeedsWrite(current,
                new Dictionary<string, DateTime> { ["app1"] = Now.AddSeconds(15) }, Settings).Should().BeTrue();
            RespOrchestratorQuorumEvaluator.RosterNeedsWrite(current,
                new Dictionary<string, DateTime> { ["app2"] = Now }, Settings).Should().BeTrue();
        }

        [Theory]
        [InlineData(5, true, RespOrchestratorQuorumState.Healthy)]
        [InlineData(3, true, RespOrchestratorQuorumState.Degraded)]
        [InlineData(2, false, RespOrchestratorQuorumState.Lost)]
        [InlineData(0, false, RespOrchestratorQuorumState.Lost)]
        public void EtcdQuorumIsMoreThanHalfOfTheConfiguredMembers(int healthy, bool met,
            RespOrchestratorQuorumState state)
        {
            var evaluation = Evaluate(Healthy, Snapshot(State()), healthyMembers: healthy);

            evaluation.EtcdMembersConfigured.Should().Be(5);
            evaluation.EtcdMembersHealthy.Should().Be(healthy);
            evaluation.EtcdQuorumMet.Should().Be(met);
            RespOrchestratorQuorumEvaluator.EtcdState(evaluation).Should().Be(state);
        }

        [Fact]
        public void AnInstanceCutOffFromEtcdCountsNobodyAndIsNotTheLeader()
        {
            var evaluation = Evaluate(Dead, Snapshot(State(), 3, 3), sinceEtcd: TimeSpan.FromSeconds(3.1));

            evaluation.EtcdReachable.Should().BeFalse();
            evaluation.EtcdQuorumMet.Should().BeFalse();
            evaluation.IsLeader.Should().BeFalse();
            evaluation.LeaderInstance.Should().BeNull();
            evaluation.ObserversLive.Should().Be(0);
            evaluation.ObserverRoster.Should().Be(3);
            evaluation.ObserverQuorumMet.Should().BeFalse();
            Evaluate(Dead, Snapshot(State()), sinceEtcd: TimeSpan.FromSeconds(3)).EtcdReachable.Should().BeTrue();
        }

        [Fact]
        public void RedundancyStatesAreDerivedFromAttachedReplicas()
        {
            Evaluate(Healthy, Snapshot(State())).RedundancyId.Should().Be(RespOrchestratorRedundancy.Full);
            Evaluate(Garnet(Primary(1), Replica(2), Down(3)), Snapshot(State())).RedundancyId.Should()
                .Be(RespOrchestratorRedundancy.Degraded);
            Evaluate(Garnet(Primary(1), Replica(2, linkUp: false), Down(3)), Snapshot(State())).RedundancyId
                .Should().Be(RespOrchestratorRedundancy.None);
            Evaluate(Dead, Snapshot(State())).RedundancyId.Should().Be(RespOrchestratorRedundancy.NoPrimary);
        }

        [Fact]
        public void MaximumLagCandidateAndCountsAreReported()
        {
            var evaluation = Evaluate(Garnet(Primary(1), Replica(2, offset: 400), Replica(3, offset: 900)),
                Snapshot(State()));

            evaluation.MaximumReplicaLagBytes.Should().Be(600);
            evaluation.CandidateEndpoint.Should().Be(At(3).ToString());
            evaluation.NodesConfigured.Should().Be(3);
            evaluation.NodesReachable.Should().Be(3);
            evaluation.ReplicasAttached.Should().Be(2);
        }

        [Fact]
        public void TheOverallStateIsTheWorstParty()
        {
            Evaluate(Healthy, Snapshot(State())).QuorumStateId.Should().Be(RespOrchestratorQuorumState.Healthy);
            Evaluate(Healthy, Snapshot(State()), healthyMembers: 4).QuorumStateId.Should()
                .Be(RespOrchestratorQuorumState.Degraded);
            Evaluate(Healthy, Snapshot(State(), 2, 0, 6)).QuorumStateId.Should()
                .Be(RespOrchestratorQuorumState.Degraded);
            Evaluate(Garnet(Primary(1), Replica(2), Down(3)), Snapshot(State())).QuorumStateId.Should()
                .Be(RespOrchestratorQuorumState.Degraded);
            Evaluate(Healthy, Snapshot(State(), 1, 0, 1)).QuorumStateId.Should()
                .Be(RespOrchestratorQuorumState.Lost);
        }

        [Fact]
        public void ASwitchedOffInstanceIsJudgedOnTheStoreAlone()
        {
            var evaluation = Evaluate(Healthy, new RespOrchestratorSnapshot(),
                settings: Settings with { Enabled = false });

            evaluation.Enabled.Should().BeFalse();
            evaluation.EtcdReachable.Should().BeFalse();
            evaluation.PrimaryEndpoint.Should().Be(At(1).ToString());
            evaluation.QuorumStateId.Should().Be(RespOrchestratorQuorumState.Healthy);
        }

        [Fact]
        public void EvidenceIsHardOnlyWhenEveryReachableReplicaHasLostItsLink()
        {
            RespOrchestratorQuorumEvaluator.BuildReport(Dead, State(), Now, Now).EvidenceId.Should()
                .Be(RespOrchestratorEvidence.Hard);
            RespOrchestratorQuorumEvaluator.BuildReport(Garnet(Down(1), Replica(2, linkUp: false), Replica(3)),
                State(), Now, Now).EvidenceId.Should().Be(RespOrchestratorEvidence.Silent);
            RespOrchestratorQuorumEvaluator.BuildReport(Garnet(Down(1), Down(2), Down(3)), State(), Now, Now)
                .EvidenceId.Should().Be(RespOrchestratorEvidence.Silent);

            var healthy = RespOrchestratorQuorumEvaluator.BuildReport(Healthy, State(), Now, Now);

            healthy.PrimaryReachable.Should().BeTrue();
            healthy.EvidenceId.Should().BeNull();
            healthy.UnreachableSinceUtc.Should().BeNull();
        }

        [Fact]
        public void AChangeOfQuorumStateIsDetectedWithoutComparingLists()
        {
            var first = Evaluate(Healthy, Snapshot(State()));

            RespOrchestratorQuorumEvaluator.StateChanged(null, first).Should().BeTrue();
            RespOrchestratorQuorumEvaluator.StateChanged(first, Evaluate(Healthy, Snapshot(State())))
                .Should().BeFalse();
            RespOrchestratorQuorumEvaluator.StateChanged(first, Evaluate(Dead, Snapshot(State())))
                .Should().BeTrue();
        }
    }
}
