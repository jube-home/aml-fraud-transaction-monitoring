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
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.Planning
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed partial class AskJoobyTurnPlanScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private static readonly IReadOnlyDictionary<string, string> noEnvironment =
            FrozenDictionary<string, string>.Empty;

        [GeneratedRegex("No plan has been written")]
        private static partial Regex NoPlanWritten();

        private async Task<(int Tenant, string User)> SpawnCapableUserAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();
            var user = await scenario.SeedUserAsync(tenant, AskJoobyPermissions.Access, 44);

            return (tenant, user);
        }

        private static ScriptedModelClient NineToolCallTurn()
        {
            return new ScriptedModelClient((index, _) => index switch
            {
                1 => PlanScripts.WritePlan(null, ("Count the rows", "in_progress"),
                    ("Find the largest model", "pending"),
                    ("Report", "pending")),
                4 => PlanScripts.WritePlan(null, ("Count the rows", "done"), ("Find the largest model", "in_progress"),
                    ("Report", "pending")),
                8 => PlanScripts.WritePlan(null, ("Count the rows", "done"), ("Find the largest model", "done"),
                    ("Report", "in_progress")),
                <= 9 => ScriptedModelClient.Sql($"SELECT {index} AS \"V\""),
                _ => new ScriptStep.Text("Final answer.")
            });
        }

        private async Task<List<(string Reason, int Call)>> AnchorEventsAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            var rows = await db.AskJoobyTurnEvent
                .Where(w => w.AskJoobyRunId == rootRunId && w.KindId == (short)AskJoobyTurnEventKind.Anchored)
                .OrderBy(o => o.Id).ToListAsync();

            return
            [
                .. rows.Select(r =>
                {
                    using var json = System.Text.Json.JsonDocument.Parse(r.DetailJson);

                    return (json.RootElement.GetProperty("reason").GetString()!,
                        json.RootElement.GetProperty("call").GetInt32());
                })
            ];
        }

        [Fact]
        public async Task TheAnchorIsInTheModelsMessagesAtCallsTwoFiveAndNineAndNeverInTheSavedHistoryAsync()
        {
            var client = NineToolCallTurn();

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask);

            var anchored = client.CallsWithTools
                .Where(c => c.Saw(TurnAnchorChatClient.Marker)).Select(c => c.Index).ToList();

            anchored.Should().Equal(2, 5, 9);

            foreach (var call in client.CallsWithTools.Where(c => anchored.Contains(c.Index)))
            {
                call.AllText.Should().Contain(PlanScripts.Ask, "the anchor quotes the ask verbatim");
            }

            var atTwo = client.CallsWithTools[1].AllText;
            var atFive = client.CallsWithTools[4].AllText;
            var atNine = client.CallsWithTools[8].AllText;

            atTwo.Should().Contain("1. [>] Count the rows").And.Contain("2. [ ] Find the largest model");
            atFive.Should().Contain("1. [x] Count the rows").And.Contain("2. [>] Find the largest model")
                .And.Contain("3. [ ] Report");
            atNine.Should().Contain("2. [x] Find the largest model").And.Contain("3. [>] Report");
            atNine.Should().Contain("You are on step 3.");
            atFive.Should().Contain("model calls").And.Contain("tool calls");

            turn.Replayed.Should().NotBeNull();
            turn.Replayed!.Should().NotContain(e => e.Contains(TurnAnchorChatClient.Marker));

            var events = await AnchorEventsAsync(turn.RootRunId!.Value);

            events.Select(e => e.Call).Should().Equal(2, 5, 9);
            events.Select(e => e.Reason).Should().Equal("first", "cadence", "cadence");
        }

        [Fact]
        public async Task TheAnchorCadenceFollowsTheSettingAsync()
        {
            var client = NineToolCallTurn();

            await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyAnchorEveryModelCalls"] = "2" },
                PlanScripts.Ask);

            client.CallsWithTools.Where(c => c.Saw(TurnAnchorChatClient.Marker)).Select(c => c.Index)
                .Should().Equal(2, 3, 5, 7, 9);
        }

        [Fact]
        public async Task AnchorModeOffAddsNothingAsync()
        {
            var client = NineToolCallTurn();

            await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyAnchorMode"] = "0" },
                PlanScripts.Ask);

            client.Calls.Should().NotContain(c => c.Saw(TurnAnchorChatClient.Marker));
        }

        [Fact]
        public async Task AnchorModeOnDelegationAnchorsOnlyAfterASpecialistReportsAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = new ScriptedModelClient((index, _) => index switch
                {
                    1 => PlanScripts.WritePlanForStable(null, ("Look up", "in_progress"), ("Report", "pending")),
                    2 => ScriptedModelClient.Sql("SELECT 2 AS \"V\""),
                    3 => ScriptedModelClient.Sql("SELECT 3 AS \"V\""),
                    4 => PlanScripts.Spawn(PlanScripts.Stable, "Find the counter names"),
                    _ => new ScriptStep.Text("Final answer.")
                })
                .WhenSaw("Your slice of it is:", new ScriptStep.Text("CHILD-REPORT found two counters."));

            await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyAnchorMode"] = "1" },
                PlanScripts.Ask, tenantId: tenant, userName: user);

            var anchoredCalls = client.CallsWithTools.Where(c => c.Saw(TurnAnchorChatClient.Marker)).ToList();

            anchoredCalls.Should().HaveCount(1);
            anchoredCalls[0].ToolResultText.Should().Contain("CHILD-REPORT");
        }

        [Fact]
        public async Task ASpecialistsFirstMessageCarriesTheVerbatimAskAndTheParentsSliceAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            const string slice = "Find the names of the TTL counters on the tenant";

            var client = new ScriptedModelClient((index, _) => index switch
                {
                    1 => PlanScripts.WritePlanForStable(null, ("Look up the counters", "in_progress")),
                    2 => PlanScripts.Spawn(PlanScripts.Stable, slice),
                    _ => new ScriptStep.Text("Final answer.")
                })
                .WhenSaw("Your slice of it is:", new ScriptStep.Text("CHILD-REPORT found two counters."));

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            var child = client.Calls.First(c => c.Saw("Your slice of it is:"));

            var first = string.Join("\n", child.Messages.Where(m => m.Role == Microsoft.Extensions.AI.ChatRole.User)
                .Select(m => m.Text));

            first.Should().Contain(ChildAsk.Heading);
            first.Should().Contain(PlanScripts.Ask);
            first.Should().Contain("Your slice of it is:\n" + slice);
            first.Should().Contain("Report: what you found, the evidence, and what you could not establish.");

            turn.Text.Should().Contain("Final answer.");
        }

        [Fact]
        public async Task TheAskPassedToASpecialistIsCutAtTheSettingAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = new ScriptedModelClient((index, _) => index switch
                {
                    1 => PlanScripts.WritePlanForStable(null, ("Look up", "in_progress")),
                    2 => PlanScripts.Spawn(PlanScripts.Stable, "Find it"),
                    _ => new ScriptStep.Text("Final answer.")
                })
                .WhenSaw("Your slice of it is:", new ScriptStep.Text("CHILD-REPORT ok."));

            await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyChildAskCharacters"] = "100" },
                new string('x', 400), tenantId: tenant, userName: user);

            var child = client.Calls.First(c => c.Saw("Your slice of it is:"));

            child.AllText.Should().Contain(new string('x', 100) + "...");
            child.AllText.Should().NotContain(new string('x', 101));
        }

        [Fact]
        public async Task
            APlanUpdateMovesTheMarksAndAReplanBeyondTheCapIsRefusedLeavingThePlanAndStoringTheReasonAsync()
        {
            var client = new ScriptedModelClient((index, _) => index switch
            {
                1 => PlanScripts.WritePlan(null, ("Find it", "in_progress"), ("Check it", "pending")),
                2 => PlanScripts.WritePlan(null, ("Find it", "done"), ("Check it", "in_progress")),
                3 => PlanScripts.WritePlan("The source has nothing", ("Find it", "done"),
                    ("Try another", "in_progress"),
                    ("Check it", "pending")),
                4 => PlanScripts.WritePlan("Changed my mind", ("Start again", "in_progress")),
                _ => new ScriptStep.Text("Final answer.")
            });

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyMaxReplansPerTurn"] = "1" }, PlanScripts.Ask);

            var afterRefusal = client.CallsWithTools[^1].ToolResultText;

            afterRefusal.Should().Contain("already been changed 1 time(s)");
            afterRefusal.Should().Contain("You are on step 2: Try another.");

            turn.PlanDetails.Should().HaveCount(3, "the refused replan streams nothing");

            using var last = System.Text.Json.JsonDocument.Parse(turn.PlanDetails![^1]);

            last.RootElement.GetProperty("steps").GetArrayLength().Should().Be(3);
            last.RootElement.GetProperty("reason").GetString().Should().Be("The source has nothing");

            await using var db = fx.GetDbContext();

            var events = await db.AskJoobyTurnEvent.Where(w => w.AskJoobyRunId == turn.RootRunId!.Value)
                .OrderBy(o => o.Id).ToListAsync();

            events.Where(e => e.KindId is (short)AskJoobyTurnEventKind.PlanWritten
                    or (short)AskJoobyTurnEventKind.PlanUpdated or (short)AskJoobyTurnEventKind.Refusal)
                .Select(e => e.KindId).Should().Equal(
                    (short)AskJoobyTurnEventKind.PlanWritten, (short)AskJoobyTurnEventKind.PlanUpdated,
                    (short)AskJoobyTurnEventKind.PlanUpdated, (short)AskJoobyTurnEventKind.Refusal);

            events.Single(e => e.DetailJson.Contains("The source has nothing")).KindId
                .Should().Be((short)AskJoobyTurnEventKind.PlanUpdated);

            turn.Replayed.Should().Contain(e => e.StartsWith("Plan|Plan: 1 of 3 steps done"));
        }

        [Fact]
        public async Task RequiredModeRefusesTheFirstSpawnOnceAndAcceptsItAfterAPlanAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = new ScriptedModelClient((index, _) => index switch
                {
                    1 => PlanScripts.Spawn(PlanScripts.Stable, "Find the counter names"),
                    2 => PlanScripts.WritePlanForStable(null, ("Look up", "in_progress"), ("Report", "pending")),
                    3 => PlanScripts.Spawn(PlanScripts.Stable, "Find the counter names"),
                    _ => new ScriptStep.Text("Final answer.")
                })
                .WhenSaw("Your slice of it is:", new ScriptStep.Text("CHILD-REPORT found two counters."));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyPlanMode"] = "2" },
                PlanScripts.Ask, tenantId: tenant, userName: user);

            client.Calls[1].ToolResultText.Should()
                .Contain("No plan has been written for this turn, so this is not done yet");
            client.Calls.Should().Contain(c => c.Saw("Your slice of it is:"));

            await using var db = fx.GetDbContext();

            var refusals = await db.AskJoobyTurnEvent
                .Where(w => w.AskJoobyRunId == turn.RootRunId!.Value &&
                            w.KindId == (short)AskJoobyTurnEventKind.Refusal)
                .ToListAsync();

            refusals.Should().ContainSingle().Which.DetailJson.Should().Contain("PlanRequired");

            var children = await db.AskJoobyRun.Where(w => w.ParentAskJoobyRunId == turn.RootRunId!.Value)
                .ToListAsync();

            children.Should().ContainSingle();
        }

        [Fact]
        public async Task RequiredModeNeverRefusesTwiceAndTheThirdToolCallIsAlsoCoveredAsync()
        {
            var client = new ScriptedModelClient((index, _) => index switch
            {
                1 => ScriptedModelClient.Sql("SELECT 1 AS \"V\""),
                2 => ScriptedModelClient.Sql("SELECT 2 AS \"V\""),
                3 => ScriptedModelClient.Sql("SELECT 3 AS \"V\""),
                4 => ScriptedModelClient.Sql("SELECT 4 AS \"V\""),
                _ => new ScriptStep.Text("Final answer.")
            });

            var turn = await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyPlanMode"] = "2" },
                PlanScripts.Ask);

            client.Calls[3].ToolResultText.Should()
                .Contain("No plan has been written for this turn, so this is not done yet");
            NoPlanWritten().Matches(client.Calls[4].ToolResultText)
                .Should().ContainSingle("a refusal is given once, never twice");

            await using var db = fx.GetDbContext();

            (await db.AskJoobyTurnEvent.CountAsync(w => w.AskJoobyRunId == turn.RootRunId!.Value
                                                        && w.KindId == (short)AskJoobyTurnEventKind.Refusal))
                .Should().Be(1);
        }

        [Fact]
        public async Task RequiredModeARefusedRepeatableCallRunsForRealOnceAPlanExistsAsync()
        {
            var client = new ScriptedModelClient((index, _) => index switch
            {
                1 => ScriptedModelClient.Sql("SELECT 1 AS \"V\""),
                2 => ScriptedModelClient.Sql("SELECT 2 AS \"V\""),
                3 => Tables(),
                4 => PlanScripts.WritePlanMixed(("List the tables", "in_progress", null), ("Report", "pending", null)),
                5 => Tables(),
                _ => new ScriptStep.Text("Final answer.")
            });

            var turn = await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyPlanMode"] = "2" },
                PlanScripts.Ask);

            client.Calls[3].ToolResultText.Should()
                .Contain("No plan has been written for this turn, so this is not done yet");
            NoPlanWritten().Matches(client.Calls[5].ToolResultText)
                .Should().ContainSingle("the refusal is not remembered as the answer to the call it refused");

            await using var db = fx.GetDbContext();

            (await db.AskJoobyToolCall.CountAsync(w => w.AskJoobyRunId == turn.RootRunId!.Value
                                                       && w.ToolName == "ListQueryableTables"))
                .Should().Be(1, "the refused call never reached the tool and the one after the plan did");

            return;

            static ScriptStep.ToolCall Tables()
            {
                return new ScriptStep.ToolCall("ListQueryableTables", new Dictionary<string, object?>
                {
                    ["nameContains"] = "entityanalysismodel"
                });
            }
        }

        [Fact]
        public async Task AdvisoryModeOnlyCountsAnUnplannedSpawnAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = new ScriptedModelClient((index, _) => index switch
                {
                    1 => PlanScripts.Spawn(PlanScripts.Stable, "Find the counter names"),
                    _ => new ScriptStep.Text("Final answer.")
                })
                .WhenSaw("Your slice of it is:", new ScriptStep.Text("CHILD-REPORT found two counters."));

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            client.Calls.Should().NotContain(c => c.SawResult("No plan has been written"));
            client.Calls.Should().Contain(c => c.Saw("Your slice of it is:"));

            await using var db = fx.GetDbContext();

            (await db.AskJoobyTurnEvent.CountAsync(w => w.AskJoobyRunId == turn.RootRunId!.Value
                                                        && w.KindId == (short)AskJoobyTurnEventKind.Refusal))
                .Should().Be(0);
        }

        [Fact]
        public async Task AOneCallTurnAndAPlanlessTurnCarryNoAnchorAndTheAnchorStaysBoundedAsync()
        {
            var oneCall = new ScriptedModelClient((_, _) => new ScriptStep.Text("Just an answer."));

            await scenario.RunAsync(oneCall, noEnvironment, PlanScripts.Ask);

            oneCall.Calls.Should().NotContain(c => c.Saw(TurnAnchorChatClient.Marker));

            var planless = new ScriptedModelClient((index, _) => index <= 6
                ? ScriptedModelClient.Sql($"SELECT {index} AS \"V\"")
                : new ScriptStep.Text("Final answer."));

            await scenario.RunAsync(planless, noEnvironment, PlanScripts.Ask);

            planless.Calls.Should().NotContain(c => c.Saw(TurnAnchorChatClient.Marker));

            var steps = Enumerable.Range(1, 8).Select(n => ($"Step number {n} " + new string('w', 200),
                n == 1 ? "in_progress" : "pending")).ToArray();

            var big = new ScriptedModelClient((index, _) => index switch
            {
                1 => PlanScripts.WritePlan(null, steps),
                2 => ScriptedModelClient.Sql("SELECT 2 AS \"V\""),
                _ => new ScriptStep.Text("Final answer.")
            });

            await scenario.RunAsync(big, noEnvironment, new string('a', 5000));

            var anchoredCall = big.CallsWithTools.First(c => c.Saw(TurnAnchorChatClient.Marker));

            var anchor = anchoredCall.Messages
                .First(m => m.Text.StartsWith(TurnAnchorChatClient.Marker, StringComparison.Ordinal))
                .Text;

            anchor.Length.Should().BeLessThan(2400);
            anchor.Should().NotContain(new string('a', 601));
        }
    }
}