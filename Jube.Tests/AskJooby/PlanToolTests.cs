/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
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
using System.Text.Json;
using System.Threading.Channels;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Tools.Delegation;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class PlanToolTests
    {
        [Fact]
        public async Task WritePlanRecordsTheRenderedPlanOnTheTurnAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            var reply = await tool.WritePlan(
            [
                new PlanStep("Find the counter", "advanced-analytics-counters", "The counter id comes back"),
                new PlanStep("Explain it to the caller", null, "The answer names the counter")
            ]);

            turn.HasPlan.Should().BeTrue();
            reply.Should().StartWith("Plan recorded for this turn.");
            reply.Should()
                .Contain("1. [ ] Find the counter -> advanced-analytics-counters. Check: The counter id comes back");
            reply.Should()
                .Contain("2. [ ] Explain it to the caller -> answered by you. Check: The answer names the counter");
        }

        [Fact]
        public async Task WritePlanRejectsAnEmptyPlanAsync()
        {
            var tool = new PlanTool(new TurnActivityLedger());

            var act = () => tool.WritePlan([]);

            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task WritePlanRejectsAPlanLongerThanTheCeilingAsync()
        {
            var tool = new PlanTool(new TurnActivityLedger());
            var steps = new List<PlanStep>();

            for (var i = 0; i < 9; i++)
            {
                steps.Add(new PlanStep($"Step {i}", null, "It is observed"));
            }

            var act = () => tool.WritePlan(steps);

            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*between 1 and 8*");
        }

        [Fact]
        public async Task ThePlanCeilingFollowsTheSettingAsync()
        {
            var tool = new PlanTool(new TurnActivityLedger(), null, new PlanningOptions(MaxSteps: 12));
            var steps = Enumerable.Range(0, 12).Select(i => new PlanStep($"Step {i}", null, "It is observed")).ToList();

            var reply = await tool.WritePlan(steps);

            reply.Should().StartWith("Plan recorded for this turn.");
        }

        [Fact]
        public async Task WritePlanRejectsAStepWithNoCheckAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            var act = () => tool.WritePlan([new PlanStep("Do the thing", null, "  ")]);

            await act.Should().ThrowAsync<ArgumentException>();
            turn.HasPlan.Should().BeFalse();
        }

        [Fact]
        public async Task WritePlanRejectsAStatusItDoesNotKnowAsync()
        {
            var tool = new PlanTool(new TurnActivityLedger());

            var act = () => tool.WritePlan([new PlanStep("Do the thing", null, "It is seen", Status: "halfway")]);

            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*is not a status*");
        }

        [Fact]
        public async Task WritePlanFillsTheStableFromTheSpecialistAndRecordsItAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            var reply = await tool.WritePlan(
            [
                new PlanStep("Check the model", "advanced-analytics-model-inspector", "The model's inputs come back")
            ]);

            reply.Should()
                .Contain("1. [ ] Check the model -> model-risk stable, advanced-analytics-model-inspector. Check:");

            turn.PlannedStables.Should().BeEquivalentTo(new[] { "model-risk" });
        }

        [Fact]
        public async Task WritePlanRefusesAStableThatDoesNotOwnTheSpecialistAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            var act = () => tool.WritePlan(
            [
                new PlanStep("Check the model", "advanced-analytics-model-inspector", "The inputs come back",
                    "case-analyst")
            ]);

            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*belongs to the model-risk stable*");
            turn.HasPlan.Should().BeFalse();
        }

        [Fact]
        public async Task AStablePlanIsRecordedAgainstThatStableAndNotTheRootPlanAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn, "model-risk");

            await tool.WritePlan(
            [
                new PlanStep("Inspect the model", "advanced-analytics-model-inspector", "Its inputs come back")
            ]);

            turn.HasStablePlan("model-risk").Should().BeTrue();
            turn.HasPlan.Should().BeFalse();
        }

        [Fact]
        public async Task AStablePlanRefusesASpecialistThatBelongsToAnotherStableAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn, "model-risk");

            var act = () => tool.WritePlan(
            [
                new PlanStep("Count the cases", "case-analyst-trend", "A count comes back")
            ]);

            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*not one of this stable's own specialists*");
            turn.HasStablePlan("model-risk").Should().BeFalse();
        }

        [Fact]
        public async Task WritePlanRefusesAnUnknownStableForASpecialistWithNoStableAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            var act = () => tool.WritePlan(
            [
                new PlanStep("Look it up", "researcher", "The answer comes back", "not-a-stable")
            ]);

            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*is not a stable*");
            turn.HasPlan.Should().BeFalse();
        }

        private static List<PlanStep> Three(string first, string second, string third)
        {
            return
            [
                new PlanStep("Find the counter", null, "The id comes back", Status: first),
                new PlanStep("Read its settings", null, "The settings come back", Status: second),
                new PlanStep("Explain it", null, "The answer names it", Status: third)
            ];
        }

        [Fact]
        public async Task AStatusOnlyUpdateMovesTheMarksWithoutCountingAsAReplanAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            await tool.WritePlan(Three("in_progress", "pending", "pending"));

            var reply = await tool.WritePlan(Three("done", "in_progress", "pending"));

            reply.Should().StartWith("Plan updated (revision 2).");
            reply.Should().Contain("You are on step 2: Read its settings.");
            reply.Should().Contain("1. [x] Find the counter");
            reply.Should().Contain("2. [>] Read its settings");

            var plan = turn.PlanOf(null);

            plan.Replans.Should().Be(0);
            plan.Current!.Revision.Should().Be(2);
            plan.Current.Current!.Number.Should().Be(2);
        }

        [Fact]
        public async Task AnOutOfOrderEditIsAcceptedNotThrownAtAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn);

            await tool.WritePlan(Three("in_progress", "pending", "pending"));

            var reply = await tool.WritePlan(Three("pending", "pending", "done"));

            reply.Should().StartWith("Plan updated");
            turn.PlanOf(null).Current!.Steps[2].Status.Should().Be(PlanStepStatus.Done);
        }

        [Fact]
        public async Task AReplanBeyondTheCapIsRefusedNamingTheCurrentStepAndLeavesThePlanUnchangedAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn, null, new PlanningOptions(MaxReplansPerTurn: 1));

            await tool.WritePlan(Three("in_progress", "pending", "pending"));

            var replanned = await tool.WritePlan(
            [
                new PlanStep("Find the counter", null, "The id comes back", Status: "done"),
                new PlanStep("Search for another way", null, "Something comes back", Status: "in_progress")
            ], "The settings are not readable here.");

            replanned.Should().StartWith("Plan changed (revision 2)");

            var refused = await tool.WritePlan(
            [
                new PlanStep("Start again", null, "Something comes back", Status: "in_progress")
            ], "Changed my mind.");

            refused.Should().Contain("already been changed 1 time(s)");
            refused.Should().Contain("You are on step 2: Search for another way.");

            var plan = turn.PlanOf(null).Current!;

            plan.Revision.Should().Be(2);
            plan.Steps.Select(s => s.Step).Should().Equal("Find the counter", "Search for another way");
        }

        [Fact]
        public async Task StatusUpdatesAreStillAcceptedOnceTheReplanCapIsReachedAsync()
        {
            var turn = new TurnActivityLedger();
            var tool = new PlanTool(turn, null, new PlanningOptions(MaxReplansPerTurn: 1));

            await tool.WritePlan(Three("in_progress", "pending", "pending"));

            await tool.WritePlan([new PlanStep("Only one", null, "It is seen")], "Simplified.");

            var reply = await tool.WritePlan([new PlanStep("Only one", null, "It is seen", Status: "done")]);

            reply.Should().StartWith("Plan updated");
            reply.Should().Contain("Every step is settled");
        }

        private sealed class RecordingRecorder : IRunRecorder
        {
            public List<(int Kind, string Detail)> Events { get; } = [];

            public Task<string> StartRunAsync(string agentType, int depth, string? parentRunId, string task,
                System.Threading.CancellationToken token = default)
            {
                return Task.FromResult("1");
            }

            public Task CompleteRunAsync(string runId, string status, string? result, long durationMs,
                System.Threading.CancellationToken token = default)
            {
                return Task.CompletedTask;
            }

            public Task RecordToolCallAsync(string runId, string toolName, string? argumentsJson, string? result,
                string status, long durationMs, System.Threading.CancellationToken token = default)
            {
                return Task.CompletedTask;
            }

            public Task RecordTurnEventAsync(string runId, int kindId, string detailJson,
                System.Threading.CancellationToken token = default)
            {
                Events.Add((kindId, detailJson));

                return Task.CompletedTask;
            }

            public Task RecordModelCallAsync(string runId, string model, int? inputTokens, int? outputTokens,
                long? cachedInputTokens, string? promptPrefixHash, string? usageCountsJson,
                long? promptDetailCachedTokens, string? finishReason, long durationMs, long? firstChunkMs,
                System.Threading.CancellationToken token = default)
            {
                return Task.CompletedTask;
            }
        }

        [Fact]
        public async Task EachCallWritesAnEventAndStreamsAPlanItemAndTheReasonIsStoredAsync()
        {
            var turn = new TurnActivityLedger();
            var recorder = new RecordingRecorder();
            var channel = Channel.CreateUnbounded<AgentStreamItem>();
            var tool = new PlanTool(turn, null, null, recorder, "7", channel.Writer);

            await tool.WritePlan(Three("in_progress", "pending", "pending"));
            await tool.WritePlan(Three("done", "in_progress", "pending"));

            await tool.WritePlan(
            [
                new PlanStep("Find the counter", null, "The id comes back", Status: "done"),
                new PlanStep("Try the other source", null, "Settings come back", Status: "in_progress")
            ], "The first source has no settings.");

            recorder.Events.Select(e => e.Kind).Should().Equal(
                (int)PlanEventKind.PlanWritten, (int)PlanEventKind.PlanUpdated, (int)PlanEventKind.PlanUpdated);

            using var replan = JsonDocument.Parse(recorder.Events[2].Detail);

            replan.RootElement.GetProperty("reason").GetString().Should().Be("The first source has no settings.");
            replan.RootElement.GetProperty("replan").GetBoolean().Should().BeTrue();
            replan.RootElement.GetProperty("revision").GetInt32().Should().Be(3);
            replan.RootElement.GetProperty("current").GetInt32().Should().Be(2);

            using var update = JsonDocument.Parse(recorder.Events[1].Detail);

            update.RootElement.GetProperty("changes").GetArrayLength().Should().Be(2);

            var items = new List<AgentStreamItem>();

            while (channel.Reader.TryRead(out var item))
            {
                items.Add(item);
            }

            items.Should().HaveCount(3);
            items.Should().OnlyContain(i => i.Kind == AgentStreamItemKind.Plan && i.Detail != null);
            items[1].Text.Should().Be("Plan: 1 of 3 steps done");
        }

        [Fact]
        public async Task ARefusedReplanIsRecordedAsARefusalEventAsync()
        {
            var turn = new TurnActivityLedger();
            var recorder = new RecordingRecorder();
            var tool = new PlanTool(turn, null, new PlanningOptions(MaxReplansPerTurn: 1), recorder, "7");

            await tool.WritePlan(Three("in_progress", "pending", "pending"));
            await tool.WritePlan([new PlanStep("One", null, "Seen")], "Narrowed.");
            await tool.WritePlan([new PlanStep("Two", null, "Seen")], "Again.");

            recorder.Events.Select(e => e.Kind).Should().Equal(
                (int)PlanEventKind.PlanWritten, (int)PlanEventKind.PlanUpdated, (int)PlanEventKind.Refusal);

            recorder.Events[2].Detail.Should().Contain("ReplanCap");
        }
    }
}
