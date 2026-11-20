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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Planning.Models;
using Xunit;

namespace Jube.Test.AskJooby.Drift
{
    [Trait("Category", "AskJooby")]
    public sealed class TurnGovernorDriftTests
    {
        private const string Ask = "How many EntityAnalysisModel rows are there?";

        private sealed class Harness
        {
            public Harness(DriftMode mode, int window = 4)
            {
                Ledger = new TurnActivityLedger();

                Governor = new TurnGovernor(
                    new TurnGovernorOptions(Drift: new DriftOptions(mode, SteerWindowCalls: window)), Ledger, null,
                    new ManualTimeProvider());

                Governor.AttachSink(new TurnEventSink(Ask,
                    (kind, json) =>
                    {
                        Events.Add((kind, json));

                        return Task.CompletedTask;
                    }, Steers.Add));
            }

            public TurnActivityLedger Ledger { get; }
            public TurnGovernor Governor { get; }
            public List<(DriftEventKind Kind, string Json)> Events { get; } = [];
            public List<string> Steers { get; } = [];

            public async Task<DriftVerdict> CallAsync()
            {
                Governor.RecordModelCall();

                return await Governor.EvaluateDriftAsync();
            }

            public void Plan(params PlanStepStatus[] statuses)
            {
                Ledger.PlanOf(null).Apply(
                    [.. statuses.Select((status, index) => new PlanStepState(index + 1, $"Step {index + 1}", null,
                        null, "Check", status))], null, 2);
            }

            public void Wander()
            {
                Governor.RecordSpawn("assistant-admin", SpawnAlignment.OffPlan, true);
                Governor.RecordToolOutcome("SpawnAgent", true, "report", false);
            }
        }

        [Fact]
        public async Task ObserveRecordsTheDetectionAndNeverSteersOrStops()
        {
            var harness = new Harness(DriftMode.Observe);

            harness.Plan(PlanStepStatus.InProgress, PlanStepStatus.Pending);

            for (var i = 0; i < 14; i++)
            {
                harness.Wander();

                await harness.CallAsync();
            }

            harness.Events.Should().Contain(e => e.Kind == DriftEventKind.DriftDetected);
            harness.Events.Should().NotContain(e => e.Kind == DriftEventKind.DriftSteer);
            harness.Steers.Should().BeEmpty();
            harness.Governor.HardReason.Should().BeNull();
        }

        [Fact]
        public async Task SteerSendsOneSteerNamingTheAskAndTheCurrentStep()
        {
            var harness = new Harness(DriftMode.Steer);

            harness.Plan(PlanStepStatus.Done, PlanStepStatus.InProgress);

            for (var i = 0; i < 14; i++)
            {
                harness.Wander();

                await harness.CallAsync();
            }

            harness.Steers.Should().ContainSingle().Which.Should()
                .Contain("You have moved away from the request: " + Ask).And.Contain("You are on step 2: Step 2");

            harness.Events.Count(e => e.Kind == DriftEventKind.DriftSteer).Should().Be(1);
            harness.Governor.HardReason.Should().BeNull();
        }

        [Fact]
        public async Task EnforceForcesTheDriftStopOnceTheWindowHasPassedAndThenStaysStopped()
        {
            var harness = new Harness(DriftMode.Enforce, 3);

            harness.Plan(PlanStepStatus.InProgress);

            var stoppedAt = 0;

            for (var i = 1; i <= 20 && stoppedAt == 0; i++)
            {
                harness.Wander();

                if ((await harness.CallAsync()).Action == DriftAction.Stop)
                {
                    stoppedAt = i;
                }
            }

            stoppedAt.Should().BeGreaterThan(0);
            harness.Governor.HardReason.Should().Be(TurnStopReason.Drift);
            harness.Governor.Assess().Should().Be(new TurnAssessment(TurnLevel.Hard, TurnStopReason.Drift));
            harness.Steers.Should().ContainSingle();

            harness.Events.Should().Contain(e => e.Kind == DriftEventKind.DriftDetected && e.Json.Contains("\"Stop\""));
        }

        [Fact]
        public async Task ATrainingSpecialistExemptsTheTurn()
        {
            var harness = new Harness(DriftMode.Enforce);

            harness.Governor.RecordSpawn("advanced-analytics-training-classifier-trees", SpawnAlignment.None, true);
            harness.Plan(PlanStepStatus.InProgress);

            for (var i = 0; i < 30; i++)
            {
                harness.Wander();

                await harness.CallAsync();
            }

            harness.Events.Should().BeEmpty();
            harness.Governor.HardReason.Should().BeNull();
        }

        [Fact]
        public async Task ExemptFromDriftSilencesTheDetector()
        {
            var harness = new Harness(DriftMode.Enforce);

            harness.Governor.ExemptFromDrift();
            harness.Plan(PlanStepStatus.InProgress);

            for (var i = 0; i < 30; i++)
            {
                harness.Wander();

                await harness.CallAsync();
            }

            harness.Events.Should().BeEmpty();
        }

        [Fact]
        public async Task AGovernorWithNoDriftOptionsDoesNothing()
        {
            var governor = new TurnGovernor(TurnGovernorOptions.Default, new TurnActivityLedger(), null,
                new ManualTimeProvider());

            for (var i = 0; i < 30; i++)
            {
                governor.RecordSpawn("assistant-admin", SpawnAlignment.OffPlan, true);
                governor.RecordModelCall();

                (await governor.EvaluateDriftAsync()).Should().Be(DriftVerdict.None);
            }
        }

        [Fact]
        public async Task ARefusedOffPlanSpawnIsNotCounted()
        {
            var harness = new Harness(DriftMode.Observe);

            harness.Plan(PlanStepStatus.InProgress);

            for (var i = 0; i < 6; i++)
            {
                harness.Governor.RecordSpawn("assistant-admin", SpawnAlignment.OffPlan, false);

                await harness.CallAsync();
            }

            harness.Events.Should().BeEmpty();
        }

        [Fact]
        public async Task AlignedSpawnsKeepAPlanFromStalling()
        {
            var harness = new Harness(DriftMode.Observe);

            harness.Plan(PlanStepStatus.InProgress);

            for (var i = 0; i < 20; i++)
            {
                if (i % 5 == 0)
                {
                    harness.Governor.RecordSpawn("assistant-admin", SpawnAlignment.OnPlan, true);
                }

                harness.Governor.RecordToolOutcome("RunSqlQuery", false, "row " + i, false);

                await harness.CallAsync();
            }

            harness.Events.Should().BeEmpty();
        }

        [Fact]
        public void ASoftSteerRemembersWhichLimitItWasFor()
        {
            var harness = new Harness(DriftMode.Observe);
            var governor = new TurnGovernor(new TurnGovernorOptions(MaxModelCalls: 10), harness.Ledger, null,
                new ManualTimeProvider());

            for (var i = 0; i < 7; i++)
            {
                governor.RecordModelCall();
            }

            governor.TryClaimSoftSteer(out _).Should().BeTrue();

            governor.LastSoftReason.Should().Be(TurnStopReason.IterationCap);
        }

        [Fact]
        public void TheDriftReasonHasStoredValueSixteenAndItsOwnWords()
        {
            ((int)TurnStopReason.Drift).Should().Be(16);

            TurnGovernorMessages.Banner(TurnStopReason.Drift).Should().Contain("moved away from the request");
            TurnGovernorMessages.WrapUp(TurnStopReason.Drift).Should().Contain("original request");
            TurnGovernorMessages.Describe(TurnStopReason.Drift).Should().Contain("moved away from the request");
        }
    }
}
