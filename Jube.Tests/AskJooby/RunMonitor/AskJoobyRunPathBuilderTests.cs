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
using System.Linq;
using FluentAssertions;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Service.Query.AskJoobyRunMonitor;
using Xunit;
using Jube.Data.Query.Models;
using Jube.Dto.Options;

namespace Jube.Test.AskJooby.RunMonitor
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyRunPathBuilderTests
    {
        private const string Trend = "case-analyst-trend";
        private const string Summary = "case-analyst-summary-statistics";
        private const string Inspector = "advanced-analytics-model-inspector";
        private const string Author = "case-workflow-author";

        private static readonly DateTime start = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

        private static GetAskJoobyRunMonitorTurnFactsQueryRunDto Root()
        {
            return new GetAskJoobyRunMonitorTurnFactsQueryRunDto
            {
                Id = 1, RootRunId = 1, AgentType = "general", Depth = 0, CreatedDate = start,
                StatusId = (byte)AskJoobyRunStatus.Completed
            };
        }

        private static GetAskJoobyRunMonitorTurnFactsQueryRunDto Child(int id, string agent, int second, string task,
            int parent = 1)
        {
            return new GetAskJoobyRunMonitorTurnFactsQueryRunDto
            {
                Id = id, RootRunId = 1, ParentRunId = parent, AgentType = agent, Depth = parent == 1 ? 1 : 2,
                CreatedDate = start.AddSeconds(second), Task = task, StatusId = (byte)AskJoobyRunStatus.Completed,
                DurationMs = 1000
            };
        }

        private static AskJoobyRunMonitorTurnToolCallDto Call(int id, string tool, int second, string? arguments = null,
            AskJoobyToolCallStatus status = AskJoobyToolCallStatus.Completed, int run = 1)
        {
            return new AskJoobyRunMonitorTurnToolCallDto
            {
                Id = id, RunId = run, ToolName = tool, Arguments = arguments, StatusId = (byte)status,
                CreatedDate = start.AddSeconds(second), DurationMs = 50
            };
        }

        private static string Plan(params (string Step, string? Specialist)[] steps)
        {
            var items = steps.Select(s => $"{{\"step\":\"{s.Step}\",\"specialist\":" +
                                          (s.Specialist is null ? "null" : $"\"{s.Specialist}\"") +
                                          ",\"check\":\"seen\"}");

            return $"{{\"steps\":[{string.Join(",", items)}]}}";
        }

        [Fact]
        public void AThreeStepPlanWithOneOffPlanDelegationPutsEachDelegationUnderItsStepAndMarksTheOffPlanOne()
        {
            var plan = Plan(("Count cases", Summary), ("Chart the trend", Trend), ("Check the model", Inspector));

            var runs = new[]
            {
                Root(), Child(2, Summary, 10, "count open cases"), Child(3, Trend, 20, "trend of cases"),
                Child(4, "unknown-specialist", 30, "something else")
            };

            var calls = new[]
            {
                Call(1, "WritePlan", 1, plan), Call(2, "SearchRag", 5, "{\"q\":\"x\"}"),
                Call(3, "SpawnAgent", 9, "{}"), Call(4, "SpawnAgent", 19, "{}"), Call(5, "SpawnAgent", 29, "{}")
            };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Path.HasPlan.Should().BeTrue();
            result.Path.Steps.Select(s => s.Number).Should().Equal(1, 2, 3);
            result.Path.Steps.Select(s => s.StatusId).Should().Equal((int)AskJoobyRunMonitorPathStepStatus.Delegated,
                (int)AskJoobyRunMonitorPathStepStatus.Delegated, (int)AskJoobyRunMonitorPathStepStatus.NoEvidence);
            result.PlanSteps.Should().Be(3);
            result.PlanStepsDelegated.Should().Be(2);
            result.OffPlan.Should().Be(1);

            result.Alignments[2].Should()
                .Be(new Jube.Service.Query.AskJoobyRunMonitor.Models.AskJoobyRunPathAlignment("OnPlan", 1));
            result.Alignments[3].Should()
                .Be(new Jube.Service.Query.AskJoobyRunMonitor.Models.AskJoobyRunPathAlignment("OnPlan", 2));
            result.Alignments[4].Alignment.Should().Be("OffPlan");

            result.Path.Items.Select(s => s.KindId).Should()
                .Equal((int)AskJoobyRunMonitorPathItemKind.Plan, (int)AskJoobyRunMonitorPathItemKind.ToolCall,
                    (int)AskJoobyRunMonitorPathItemKind.Delegation, (int)AskJoobyRunMonitorPathItemKind.Delegation,
                    (int)AskJoobyRunMonitorPathItemKind.Delegation);

            result.Path.Items.Select(s => s.Sequence).Should().Equal(1, 2, 3, 4, 5);

            result.Path.Marker.Should().NotBeNull();
            result.Path.Marker!.Sequence.Should().Be(5);
            result.Path.Marker.Reason.Should().Be("UnplannedSpecialist");
            result.Path.Marker.Subject.Should().Be("unknown-specialist");
            result.Path.Marker.Outcome.Should().Be("Completed");
        }

        [Fact]
        public void ATurnWithNoPlanSaysSoAndStillListsItsDelegations()
        {
            var runs = new[] { Root(), Child(2, Trend, 10, "trend of cases") };
            var calls = new[] { Call(1, "SearchRag", 2, "{}"), Call(2, "SpawnAgent", 9, "{}") };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Path.HasPlan.Should().BeFalse();
            result.Path.Steps.Should().BeEmpty();
            result.Path.Marker.Should().BeNull();
            result.OffPlan.Should().Be(0);
            result.Path.Items.Select(s => s.KindId).Should()
                .Equal((int)AskJoobyRunMonitorPathItemKind.ToolCall, (int)AskJoobyRunMonitorPathItemKind.Delegation);
            result.Path.Items.Last().Alignment.Should().Be("None");
        }

        [Fact]
        public void AnotherSpecialistOfAPlannedStableCountsAsOnThePlan()
        {
            var plan = Plan(("Look at cases", Summary));
            var runs = new[] { Root(), Child(2, Trend, 10, "trend of cases") };
            var calls = new[] { Call(1, "WritePlan", 1, plan) };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Alignments[2].Alignment.Should().Be("OnPlan");
            result.Alignments[2].PlanStepNumber.Should().Be(1);
        }

        [Fact]
        public void TheSameSpecialistGivenTheSameTaskTwiceIsARepeatAtTheStepOfTheFirst()
        {
            var plan = Plan(("Look at cases", Trend));

            var runs = new[]
            {
                Root(), Child(2, Trend, 10, "Trend   of CASES"), Child(3, Trend, 20, "trend of cases")
            };

            var calls = new[] { Call(1, "WritePlan", 1, plan) };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Alignments[2].Alignment.Should().Be("OnPlan");
            result.Alignments[3].Should()
                .Be(new Jube.Service.Query.AskJoobyRunMonitor.Models.AskJoobyRunPathAlignment("Repeat", 1));
            result.OffPlan.Should().Be(1);
            result.Path.Marker!.Reason.Should().Be("DuplicateDelegation");
            result.Path.Marker.Sequence.Should().Be(3);
        }

        [Fact]
        public void ARefusedPlanIsListedButNeverInForceAndALaterPlanReplacesAnEarlierOne()
        {
            var first = Plan(("Look at cases", Trend));
            var second = Plan(("Change a workflow", Author));

            var runs = new[]
            {
                Root(), Child(2, Trend, 10, "trend of cases"), Child(3, Author, 40, "edit the workflow")
            };

            var calls = new[]
            {
                Call(1, "WritePlan", 1, "{\"steps\":[]}", AskJoobyToolCallStatus.Failed),
                Call(2, "WritePlan", 2, first), Call(3, "WritePlan", 30, second)
            };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Path.Revisions.Select(s => s.Accepted).Should().Equal(false, true, true);
            result.Path.Steps.Single().Specialist.Should().Be(Author);
            result.Alignments[2].Alignment.Should().Be("OnPlan");
            result.Alignments[3].Alignment.Should().Be("OnPlan");
            result.Alignments[3].PlanStepNumber.Should().Be(1);
            result.Path.Items.Count(c => c.KindId == (int)AskJoobyRunMonitorPathItemKind.Plan).Should().Be(3);
            result.Path.Items.First().StatusId.Should().Be((int)AskJoobyRunMonitorPathItemStatus.Refused);
        }

        [Fact]
        public void AHandBackPlanWithNoSpecialistLeavesItsStepWithNoEvidenceAndDeepRunsAreCounted()
        {
            var plan = Plan(("Answer directly", null), ("Chart the trend", Trend));

            var runs = new[]
            {
                Root(), Child(2, Trend, 10, "trend of cases"), Child(3, Summary, 12, "inner", 2),
                Child(4, Summary, 13, "inner two", 3)
            };

            var calls = new[] { Call(1, "WritePlan", 1, plan) };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Path.Steps.Select(s => s.StatusId).Should().Equal((int)AskJoobyRunMonitorPathStepStatus.NoEvidence,
                (int)AskJoobyRunMonitorPathStepStatus.Delegated);
            result.Path.Items.Single(s => s.KindId == (int)AskJoobyRunMonitorPathItemKind.Delegation).Descendants
                .Should().Be(2);
        }

        [Fact]
        public void AStepIsDelegatedWhenItsSpecialistRanBeneathAStableTheTurnSentOut()
        {
            var plan = Plan(("Look at cases", Trend), ("Count cases", Summary));

            var runs = new[]
            {
                Root(), Child(2, "case-analyst", 10, "do the case work"), Child(3, Trend, 12, "trend", 2)
            };

            var calls = new[] { Call(1, "WritePlan", 1, plan) };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Alignments[2].Alignment.Should().Be("OnPlan");
            result.Path.Steps.Select(s => s.StatusId).Should().Equal((int)AskJoobyRunMonitorPathStepStatus.Delegated,
                (int)AskJoobyRunMonitorPathStepStatus.NoEvidence);
        }

        [Fact]
        public void MalformedPlanArgumentsNeverThrowAndYieldARefusedRevision()
        {
            var runs = new[] { Root() };
            var calls = new[] { Call(1, "WritePlan", 1, "{ not json"), Call(2, "WritePlan", 2, "[1,2]") };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Path.HasPlan.Should().BeFalse();
            result.Path.Revisions.Should().HaveCount(2).And.OnlyContain(o => !o.Accepted);
        }

        private static GetAskJoobyRunMonitorTurnFactsQueryEventDto PlanEvent(int id, AskJoobyTurnEventKind kind,
            int second,
            string json)
        {
            return new GetAskJoobyRunMonitorTurnFactsQueryEventDto
            {
                Id = id, RootRunId = 1, KindId = (short)kind, DetailJson = json,
                CreatedDate = start.AddSeconds(second), CreatedUser = "x"
            };
        }

        private static string PlanJson(int revision, bool replan, string? reason,
            params (string Step, string? Specialist, string Status)[] steps)
        {
            var items = steps.Select(s =>
                $"{{\"number\":1,\"step\":\"{s.Step}\",\"status\":\"{s.Status}\",\"specialist\":" +
                (s.Specialist is null ? "null" : $"\"{s.Specialist}\"") +
                ",\"stable\":null,\"check\":\"seen\"}");

            return $"{{\"revision\":{revision},\"replan\":{(replan ? "true" : "false")},\"current\":1," +
                   $"\"reason\":{(reason is null ? "null" : $"\"{reason}\"")},\"steps\":[{string.Join(",", items)}]}}";
        }

        [Fact]
        public void WhenThePlanWasRecordedAsEventsEachStepShowsTheStatusTheAgentGaveItAndEachRevisionKeepsItsReason()
        {
            var runs = new[] { Root(), Child(2, Summary, 10, "count open cases") };
            var calls = new[]
                { Call(1, "WritePlan", 1, Plan(("Count cases", Summary))), Call(2, "SpawnAgent", 9, "{}") };

            var events = new[]
            {
                PlanEvent(1, AskJoobyTurnEventKind.PlanWritten, 1, PlanJson(1, false, null,
                    ("Count cases", Summary, "in_progress"), ("Explain", null, "pending"))),
                PlanEvent(2, AskJoobyTurnEventKind.PlanUpdated, 20, PlanJson(2, false, null,
                    ("Count cases", Summary, "done"), ("Explain", null, "in_progress"))),
                PlanEvent(3, AskJoobyTurnEventKind.PlanUpdated, 25, PlanJson(3, true, "The count was empty",
                    ("Count cases", Summary, "done"), ("Try a different count", null, "blocked"),
                    ("Explain", null, "skipped")))
            };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed", events);

            result.Path.StepStatusFromEvents.Should().BeTrue();
            result.Path.Revisions.Select(r => r.Number).Should().Equal(1, 2, 3);
            result.Path.Revisions[2].Reason.Should().Be("The count was empty");
            result.Path.Revisions[2].Replan.Should().BeTrue();
            result.Path.Revisions[0].Replan.Should().BeFalse();
            result.Path.Steps.Select(s => s.StatusId).Should().Equal((int)AskJoobyRunMonitorPathStepStatus.Done,
                (int)AskJoobyRunMonitorPathStepStatus.Blocked, (int)AskJoobyRunMonitorPathStepStatus.Skipped);
            result.Path.Steps[0].Delegations.Should().Be(1);
            result.PlanStepsDelegated.Should().Be(1);
            result.Alignments[2].Alignment.Should().Be("OnPlan");
        }

        [Fact]
        public void ARefusalEventAppearsAsItsOwnItemAndWithoutEventsTheStatusIsStillReconstructed()
        {
            var runs = new[] { Root() };
            var calls = new[] { Call(1, "WritePlan", 1, Plan(("Count cases", Summary))) };

            var events = new[]
            {
                PlanEvent(1, AskJoobyTurnEventKind.PlanWritten, 1,
                    PlanJson(1, false, null, ("Count cases", Summary, "pending"))),
                PlanEvent(2, AskJoobyTurnEventKind.Refusal, 5, "{\"reason\":\"ReplanCap\",\"replans\":2}")
            };

            var withEvents = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed", events);

            withEvents.Path.Items.Should().Contain(i =>
                i.KindId == (int)AskJoobyRunMonitorPathItemKind.Refusal && i.Name == "ReplanCap" &&
                i.StatusId == (int)AskJoobyRunMonitorPathItemStatus.Refused);

            var without = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            without.Path.StepStatusFromEvents.Should().BeFalse();
            without.Path.Steps.Single().StatusId.Should().Be((int)AskJoobyRunMonitorPathStepStatus.NoEvidence);
        }

        [Fact]
        public void AStoredAlignmentOnAChildRunWinsOverTheOneWorkedOutFromThePlan()
        {
            var runs = new[]
            {
                Root(),
                new GetAskJoobyRunMonitorTurnFactsQueryRunDto
                {
                    Id = 2, RootRunId = 1, ParentRunId = 1, AgentType = Summary, Depth = 1,
                    CreatedDate = start.AddSeconds(10), Task = "count", StatusId = (byte)AskJoobyRunStatus.Completed,
                    PlanAlignmentId = 2, PlanStepNumber = null
                },
                new GetAskJoobyRunMonitorTurnFactsQueryRunDto
                {
                    Id = 3, RootRunId = 1, ParentRunId = 1, AgentType = Trend, Depth = 1,
                    CreatedDate = start.AddSeconds(20), Task = "trend", StatusId = (byte)AskJoobyRunStatus.Completed,
                    PlanAlignmentId = 1, PlanStepNumber = 2
                }
            };

            var calls = new[] { Call(1, "WritePlan", 1, Plan(("Count cases", Summary), ("Trend", Trend))) };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed");

            result.Alignments[2].Alignment.Should().Be("OffPlan");
            result.Alignments[3].Should()
                .Be(new Jube.Service.Query.AskJoobyRunMonitor.Models.AskJoobyRunPathAlignment("OnPlan", 2));
            result.OffPlan.Should().Be(1);
        }

        [Fact]
        public void ASpawnRefusalIsShownAsItsOwnItemNamedForTheSpecialistAndADuplicateCountsAsOffPlanAndMarksTheTurn()
        {
            var runs = new[] { Root() };
            var calls = new[] { Call(1, "WritePlan", 1, Plan(("Count cases", Summary))) };

            var events = new[]
            {
                PlanEvent(1, AskJoobyTurnEventKind.PlanWritten, 1,
                    PlanJson(1, false, null, ("Count cases", Summary, "pending"))),
                PlanEvent(2, AskJoobyTurnEventKind.Refusal, 5,
                    "{\"reason\":\"DuplicateSpawn\",\"agent\":\"" + Summary + "\",\"alignment\":3}"),
                PlanEvent(3, AskJoobyTurnEventKind.Refusal, 6,
                    "{\"reason\":\"SpawnCap\",\"agent\":\"" + Trend + "\",\"alignment\":0}")
            };

            var result = AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed", events);

            var refusals = result.Path.Items.Where(i => i.KindId == (int)AskJoobyRunMonitorPathItemKind.SpawnRefusal)
                .ToList();

            refusals.Select(r => r.Name).Should().Equal(Summary, Trend);
            refusals.Select(r => r.StatusId).Should().Equal((int)AskJoobyRunMonitorPathItemStatus.DuplicateSpawn,
                (int)AskJoobyRunMonitorPathItemStatus.SpawnCap);
            refusals.Select(r => r.Alignment).Should().Equal("Repeat", "None");
            result.OffPlan.Should().Be(1);
            result.Path.Marker.Should().NotBeNull();
            result.Path.Marker!.Reason.Should().Be("DuplicateDelegation");
            result.Path.Marker.Subject.Should().Be(Summary);
        }

        [Fact]
        public void AReturnedStepShowsAsReturnedInThePathSteps()
        {
            var runs = new[] { Root() };
            var calls = new[] { Call(1, "WritePlan", 1, Plan(("Count cases", Summary))) };

            var events = new[]
            {
                PlanEvent(1, AskJoobyTurnEventKind.PlanWritten, 1,
                    PlanJson(1, false, null, ("Count cases", Summary, "returned")))
            };

            AskJoobyRunPathBuilder.Build(runs[0], runs, calls, "Completed", events).Path.Steps.Single().StatusId
                .Should().Be((int)AskJoobyRunMonitorPathStepStatus.Returned);
        }
    }
}