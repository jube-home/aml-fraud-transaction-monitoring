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
    public sealed class RespOrchestratorQuorumWarningsTests
    {
        private static RespTopologyObservation Healthy => Garnet(Primary(1), Replica(2), Replica(3));

        private static RespQuorumWarningResult Warn(RespQuorumEvaluation current, RespQuorumWarningResult? last = null,
            int seconds = 0, RespQuorumEvaluation? previous = null)
        {
            return RespOrchestratorQuorumWarnings.Evaluate(previous, current, last?.History, Settings,
                Now.AddSeconds(seconds));
        }

        [Fact]
        public void AHealthyEvaluationSaysNothing()
        {
            var result = Warn(Evaluate(Healthy, Snapshot(State())));

            result.ThisInstance.Should().BeEmpty();
            result.LeaderOnly.Should().BeEmpty();
        }

        [Fact]
        public void OneWarningOnTransitionNonePerTickAReminderAndOneRestore()
        {
            var degraded = Evaluate(Garnet(Primary(1), Replica(2), Down(3)), Snapshot(State()));

            var first = Warn(degraded);
            var tick = Warn(degraded, first, 1);
            var reminder = Warn(degraded, tick, 300);
            var after = Warn(degraded, reminder, 301);
            var restored = Warn(Evaluate(Healthy, Snapshot(State())), after, 302);
            var quiet = Warn(Evaluate(Healthy, Snapshot(State())), restored, 303);

            first.LeaderOnly.Should().ContainSingle().Which.EventTypeId.Should()
                .Be(RespOrchestratorEventType.QuorumDegraded);
            tick.LeaderOnly.Should().BeEmpty();
            reminder.LeaderOnly.Should().ContainSingle().Which.EventTypeId.Should().BeNull();
            after.LeaderOnly.Should().BeEmpty();
            var recovery = restored.LeaderOnly.Should().ContainSingle().Which;
            recovery.IsRecovery.Should().BeTrue();
            recovery.EventTypeId.Should().Be(RespOrchestratorEventType.QuorumRestored);
            recovery.PartyId.Should().Be(RespOrchestratorQuorumParty.Redundancy);
            quiet.LeaderOnly.Should().BeEmpty();
        }

        [Fact]
        public void AWorseningStateWarnsAgainAtOnce()
        {
            var first = Warn(Evaluate(Garnet(Primary(1), Replica(2), Down(3)), Snapshot(State())));
            var worse = Warn(Evaluate(Garnet(Primary(1), Down(2), Down(3)), Snapshot(State())), first, 1);

            worse.LeaderOnly.Should().Contain(warning => warning.PartyId == RespOrchestratorQuorumParty.Redundancy
                                                         && warning.EventTypeId ==
                                                         RespOrchestratorEventType.QuorumLost);
            worse.LeaderOnly.Should().NotContain(warning => warning.IsRecovery);
        }

        [Fact]
        public void AFollowerSaysNoneOfTheLeaderOnlyFacts()
        {
            var result = Warn(Evaluate(Garnet(Primary(1), Down(2), Down(3)), Snapshot(State(), 1, 0, 5), false));

            result.LeaderOnly.Should().BeEmpty();
            result.ThisInstance.Should().BeEmpty();
        }

        [Fact]
        public void TheLeaderReportsLostAndDegradedObserverQuorum()
        {
            Warn(Evaluate(Healthy, Snapshot(State(), 2, 0, 6))).LeaderOnly.Should().ContainSingle().Which
                .EventTypeId.Should().Be(RespOrchestratorEventType.QuorumDegraded);

            var lost = Warn(Evaluate(Healthy, Snapshot(State(), 1, 0, 6))).LeaderOnly.Should().ContainSingle().Which;

            lost.EventTypeId.Should().Be(RespOrchestratorEventType.QuorumLost);
            lost.PartyId.Should().Be(RespOrchestratorQuorumParty.Observers);
        }

        [Fact]
        public void EtcdUnreachableIsSaidByTheInstanceItselfAndRestored()
        {
            var cut = Evaluate(Healthy, Snapshot(State()), false, sinceEtcd: TimeSpan.FromSeconds(10));

            var first = Warn(cut);
            var tick = Warn(cut, first, 1);
            var back = Warn(Evaluate(Healthy, Snapshot(State()), false), tick, 30);

            var warning = first.ThisInstance.Should().ContainSingle().Which;
            warning.PartyId.Should().Be(RespOrchestratorQuorumParty.Etcd);
            warning.EventTypeId.Should().Be(RespOrchestratorEventType.QuorumLost);
            warning.Message.Should().Contain("cannot reach etcd");
            first.LeaderOnly.Should().BeEmpty();
            tick.ThisInstance.Should().BeEmpty();
            back.ThisInstance.Should().ContainSingle().Which.EventTypeId.Should()
                .Be(RespOrchestratorEventType.QuorumRestored);
        }

        [Fact]
        public void NoEtcdQuorumNamesTheMembers()
        {
            Warn(Evaluate(Healthy, Snapshot(State()), false, healthyMembers: 2)).ThisInstance.Should()
                .ContainSingle().Which.Message.Should().Contain("2 of 5");
        }

        [Fact]
        public void NoLeaderIsSaidAfterTwoLeasePeriods()
        {
            var leaderless = Evaluate(Healthy, Snapshot(State()) with { Leader = null }, false);

            var first = Warn(leaderless);
            var early = Warn(leaderless, first, 11);
            var due = Warn(leaderless, early, 12);

            first.ThisInstance.Should().BeEmpty();
            early.ThisInstance.Should().BeEmpty();
            due.ThisInstance.Should().ContainSingle().Which.PartyId.Should().Be(RespOrchestratorQuorumParty.Leader);
        }

        [Fact]
        public void AnInstanceAloneInNotReachingThePrimarySaysSoAfterTheSilentWindow()
        {
            var alone = Evaluate(Garnet(Down(1), Replica(2), Replica(3)), Snapshot(State(), 3, 1), false);

            var first = Warn(alone);
            var due = Warn(alone, first, 3);

            first.ThisInstance.Should().BeEmpty();
            due.ThisInstance.Should().ContainSingle().Which.Condition.Should()
                .Be(RespQuorumCondition.PrimaryUnreachableHere);
        }

        [Fact]
        public void SwitchedOffAndExternalManagerAreSaidByEveryInstance()
        {
            var off = Evaluate(Healthy, new RespOrchestratorSnapshot(), false,
                Settings with { Enabled = false });
            var refused = Evaluate(Healthy with { Mode = RespOrchestratorMode.Refused }, new RespOrchestratorSnapshot(),
                false);

            var first = Warn(off);

            first.ThisInstance.Should().ContainSingle().Which.EventTypeId.Should()
                .Be(RespOrchestratorEventType.DisabledOnInstance);
            Warn(off, first, 299).ThisInstance.Should().BeEmpty();
            Warn(off, first, 300).ThisInstance.Should().ContainSingle();
            Warn(refused).ThisInstance.Should().ContainSingle().Which.EventTypeId.Should()
                .Be(RespOrchestratorEventType.ExternalManagerDetected);
        }

        [Fact]
        public void ReplicaLagIsReportedWhenItLastsTenSeconds()
        {
            var lagging = Evaluate(Garnet(Primary(1, 5000000), Replica(2, offset: 1), Replica(3, offset: 5000000)),
                Snapshot(State()));

            var first = Warn(lagging);
            var early = Warn(lagging, first, 9);
            var due = Warn(lagging, early, 10);

            first.LeaderOnly.Should().BeEmpty();
            early.LeaderOnly.Should().BeEmpty();
            due.LeaderOnly.Should().ContainSingle().Which.EventTypeId.Should()
                .Be(RespOrchestratorEventType.ReplicaLagging);
        }

        [Fact]
        public void ALostPrimaryRoleIsSaidByTheLeaderOnlyWithoutASecondEvent()
        {
            var observation = Garnet(Replica(1, 9), Replica(2));

            var warning = Warn(Evaluate(observation, Snapshot(State()))).LeaderOnly.Should()
                .ContainSingle(item => item.Condition == RespQuorumCondition.PrimaryRoleLost).Which;

            warning.EventTypeId.Should().BeNull();
            Warn(Evaluate(observation, Snapshot(State()), false)).LeaderOnly.Should().BeEmpty();
        }

        private static List<RespQuorumWarning> Run(params (int Seconds, RespQuorumEvaluation Evaluation)[] steps)
        {
            var warnings = new List<RespQuorumWarning>();
            RespQuorumWarningResult? last = null;
            RespQuorumEvaluation? previous = null;

            foreach (var (seconds, evaluation) in steps)
            {
                last = Warn(evaluation, last, seconds, previous);
                previous = evaluation;
                warnings.AddRange(last.ThisInstance);
                warnings.AddRange(last.LeaderOnly);
            }

            return warnings;
        }

        private static RespQuorumEvaluation Formed(params RespNodeObservation[] nodes)
        {
            return Evaluate(Garnet(nodes), Snapshot(State()));
        }

        [Fact]
        public void AFormationRaisesNothing()
        {
            var unformed = Unjoined(Empty(1), Empty(2), Empty(3));

            Run((0, Evaluate(unformed, Snapshot(null, 1))),
                    (1, Evaluate(unformed, Snapshot(null))),
                    (3, Formed(Primary(1, 0), Empty(2), Empty(3))),
                    (4, Formed(Primary(1, 0), Replica(2, offset: 0), Empty(3))),
                    (6, Formed(Primary(1, 0), Replica(2, offset: 0), Replica(3, offset: 0))))
                .Should().BeEmpty();
        }

        [Fact]
        public void AFormationThatStallsIsStillWarned()
        {
            var alone = Evaluate(Unjoined(Empty(1), Down(2)), Snapshot(null, 1));

            Run((0, alone), (9, alone)).Should().BeEmpty();
            Run((0, alone), (10, alone)).Select(warning => warning.PartyId).Should().BeEquivalentTo(
                [RespOrchestratorQuorumParty.Observers, RespOrchestratorQuorumParty.Redundancy]);
        }

        [Fact]
        public void ANormalFailoverWarnsOfTheLostPrimaryAndNothingElse()
        {
            var dead = Garnet(Down(1), Replica(2, linkUp: false), Replica(3, linkUp: false));
            var promoting = Garnet(Down(1), Primary(2, generation: 2), Replica(3, 2));
            var inFlight = State() with
            {
                Intent = new RespFailoverIntent { TargetNodeKey = Key(2), FromPrimaryNodeKey = Key(1) }
            };
            var after = State(2) with { PrimaryGeneration = 2 };

            var warnings = Run((0, Formed(Primary(1), Replica(2), Replica(3))),
                (1, Evaluate(dead, Snapshot(State(), unreachable: 3))),
                (2, Evaluate(promoting, Snapshot(inFlight, unreachable: 3))),
                (3, Evaluate(Garnet(Down(1), Primary(2), Empty(3)), Snapshot(after))),
                (4, Evaluate(Garnet(Down(1), Primary(2), Replica(3, 2)), Snapshot(after))),
                (5, Evaluate(Garnet(Replica(1, 2), Primary(2), Replica(3, 2)), Snapshot(after))));

            warnings.Select(warning => (warning.PartyId, warning.EventTypeId, warning.IsRecovery)).Should().Equal(
                (RespOrchestratorQuorumParty.Redundancy, RespOrchestratorEventType.QuorumLost, false),
                (RespOrchestratorQuorumParty.Redundancy, RespOrchestratorEventType.QuorumRestored, true));
        }

        [Fact]
        public void ARedundancyThatStaysDegradedAfterAFailoverIsSaidOnceItSettles()
        {
            var lost = Formed(Down(1), Replica(2), Replica(3));
            var degraded = Formed(Primary(1), Replica(2), Down(3));

            Run((0, lost), (1, degraded), (10, degraded)).Should().ContainSingle();

            var warnings = Run((0, lost), (1, degraded), (11, degraded), (12, degraded));

            warnings.Should().HaveCount(2);
            warnings[1].EventTypeId.Should().Be(RespOrchestratorEventType.QuorumDegraded);
        }

        [Fact]
        public void LosingEveryReplicaWarnsAtOnce()
        {
            var warnings = Run((0, Formed(Primary(1), Replica(2), Replica(3))),
                (1, Formed(Primary(1), Down(2), Down(3))));

            var warning = warnings.Should().ContainSingle().Which;
            warning.PartyId.Should().Be(RespOrchestratorQuorumParty.Redundancy);
            warning.EventTypeId.Should().Be(RespOrchestratorEventType.QuorumLost);
        }

        [Fact]
        public void ADeadPrimaryWithoutACandidateWarnsAtOnce()
        {
            var warnings = Run((0, Formed(Primary(1), Replica(2), Replica(3))),
                (1, Formed(Down(1), Down(2), Down(3))));

            warnings.Select(warning => warning.Condition).Should().BeEquivalentTo(
                [RespQuorumCondition.Redundancy, RespQuorumCondition.NoCandidate]);
        }

        [Fact]
        public void AnObserverQuorumLostOnAnEstablishedClusterWarnsAtOnce()
        {
            Run((0, Evaluate(Healthy, Snapshot(State(), 1, 0, 3)))).Should().ContainSingle()
                .Which.PartyId.Should().Be(RespOrchestratorQuorumParty.Observers);
        }

        [Fact]
        public void InstancesJoiningAnEstablishedClusterRaiseNothing()
        {
            Run((0, Evaluate(Healthy, Snapshot(State(), 1, 0, 1))), (1, Formed(Primary(1), Replica(2), Replica(3))))
                .Should().BeEmpty();
        }

        [Fact]
        public void AnInstanceThatStaysAloneWithNobodyVanishedIsStillWarned()
        {
            var alone = Evaluate(Healthy, Snapshot(State(), 1, 0, 1));

            Run((0, alone), (9, alone)).Should().BeEmpty();
            Run((0, alone), (10, alone)).Should().ContainSingle()
                .Which.PartyId.Should().Be(RespOrchestratorQuorumParty.Observers);
        }

        [Fact]
        public void NoCandidateIsReported()
        {
            Warn(Evaluate(Garnet(Down(1), Down(2), Down(3)), Snapshot(State()))).LeaderOnly.Should()
                .Contain(warning => warning.Condition == RespQuorumCondition.NoCandidate);
        }

        [Fact]
        public void ARosterShrinkingWithoutNoticeIsNamedOnceAndADepartureIsNot()
        {
            var before = Evaluate(Healthy, Snapshot(State()));
            var vanished = Evaluate(Healthy, Snapshot(State(), 2));
            var departed = Evaluate(Healthy, Snapshot(State(), 2) with { Departed = ["app3"] });

            var warning = Warn(vanished, previous: before).LeaderOnly.Should().ContainSingle().Which;

            warning.EventTypeId.Should().Be(RespOrchestratorEventType.RosterShrunk);
            warning.Message.Should().Contain("app3");
            Warn(vanished, previous: vanished).LeaderOnly.Should().BeEmpty();
            Warn(departed, previous: before).LeaderOnly.Should().BeEmpty();
        }
    }
}
