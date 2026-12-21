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

using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Test.AskJooby.Planning;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Delegation
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyDelegationScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Slice = "Your slice of it is:";
        private const string ChildReport = "CHILD-REPORT found two counters.";
        private const string TaskOne = "Find the names of the TTL counters on the tenant alpha";
        private const string TaskNearOne = "Find the names of the TTL counters on the tenant alpha now";

        private static readonly IReadOnlyDictionary<string, string> noEnvironment =
            FrozenDictionary<string, string>.Empty;

        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private async Task<(int Tenant, string User)> SpawnCapableUserAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();
            var user = await scenario.SeedUserAsync(tenant, AskJoobyPermissions.Access, 44);

            return (tenant, user);
        }

        private static int ResultsSeen(ModelCallRecord call)
        {
            return call.Messages.SelectMany(m => m.Contents.OfType<FunctionResultContent>()).Count();
        }

        private static ScriptedModelClient Root(params ScriptStep[] steps)
        {
            return new ScriptedModelClient((_, call) =>
                    ResultsSeen(call) < steps.Length ? steps[ResultsSeen(call)] : new ScriptStep.Text("Final answer."))
                .WhenSaw(Slice, new ScriptStep.Text(ChildReport));
        }

        private async Task<List<(short Kind, string Json)>> EventsAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            var rows = await db.AskJoobyTurnEvent.Where(w => w.AskJoobyRunId == rootRunId).OrderBy(o => o.Id)
                .ToListAsync();

            return [.. rows.Select(r => (r.KindId, r.DetailJson))];
        }

        private async Task<List<Data.Poco.AskJoobyRun>> ChildrenAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            return await db.AskJoobyRun.Where(w => w.ParentAskJoobyRunId == rootRunId).OrderBy(o => o.Id)
                .ToListAsync();
        }

        [Fact]
        public async Task
            OverDelegationSpawningTheSameSpecialistThreeTimesStartsOneChildAndTheOthersReturnTheEarlierReportAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = Root(
                PlanScripts.WritePlanMixed(("Look up the counters", "pending", PlanScripts.Stable)),
                PlanScripts.Spawn(PlanScripts.Stable, TaskOne),
                PlanScripts.Spawn(PlanScripts.Stable, TaskNearOne),
                PlanScripts.Spawn(PlanScripts.Stable, TaskOne));

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.Text.Should().Contain("Final answer.");

            var children = await ChildrenAsync(turn.RootRunId!.Value);

            children.Should().ContainSingle();
            children[0].PlanAlignmentId.Should().Be(1);
            children[0].PlanStepNumber.Should().Be(1);

            var afterSecond = client.CallsWithTools.First(c => ResultsSeen(c) == 3).ToolResultText;
            var afterThird = client.CallsWithTools.First(c => ResultsSeen(c) == 4).ToolResultText;

            afterSecond.Should().Contain("already reported this turn on the same task").And.Contain(ChildReport);
            afterThird.Should().Contain("already reported this turn on the same task").And.Contain(ChildReport);

            var refusals = (await EventsAsync(turn.RootRunId!.Value))
                .Where(e => e.Kind == (short)AskJoobyTurnEventKind.Refusal).ToList();

            refusals.Should().HaveCount(2);
            refusals.Should().OnlyContain(r => r.Json.Contains("DuplicateSpawn") && r.Json.Contains("\"alignment\":3"));
        }

        [Fact]
        public async Task TheSeventhSpawnFromOneAgentIsRefusedWithTheStandardMessageAndTheTurnStillCompletesAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = Root(
                PlanScripts.WritePlanMixed(("Look up", "pending", PlanScripts.Stable)),
                PlanScripts.Spawn(PlanScripts.Stable, "Count the counters on alpha"),
                PlanScripts.Spawn(PlanScripts.Stable, "List the rules owned by finance"),
                PlanScripts.Spawn(PlanScripts.Stable, "Show the schedule of every report"));

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyMaxSpawnsPerAgent"] = "2" }, PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");

            (await ChildrenAsync(turn.RootRunId!.Value)).Should().HaveCount(2);

            client.CallsWithTools.First(c => ResultsSeen(c) == 4).ToolResultText.Should()
                .Contain("as many as one agent may send in a turn (2)");

            (await EventsAsync(turn.RootRunId!.Value)).Should()
                .Contain(e => e.Kind == (short)AskJoobyTurnEventKind.Refusal && e.Json.Contains("SpawnCap"));
        }

        [Fact]
        public async Task ADepthZeroOffPlanSpawnIsRefusedOnceThenAllowedAndMarkedOffPlanOnTheChildRunAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = Root(
                PlanScripts.WritePlanMixed(("Earlier lookup", "done", PlanScripts.Stable),
                    ("Explain it", "pending", null)),
                PlanScripts.Spawn(PlanScripts.Stable, TaskOne),
                PlanScripts.Spawn(PlanScripts.Stable, TaskOne));

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.Text.Should().Contain("Final answer.");

            client.CallsWithTools.First(c => ResultsSeen(c) == 2).ToolResultText.Should()
                .Contain("no open step for " + PlanScripts.Stable).And.Contain("Add a step");

            var children = await ChildrenAsync(turn.RootRunId!.Value);

            children.Should().ContainSingle();
            children[0].PlanAlignmentId.Should().Be(2);
            children[0].PlanStepNumber.Should().BeNull();

            var refusals = (await EventsAsync(turn.RootRunId!.Value))
                .Where(e => e.Kind == (short)AskJoobyTurnEventKind.Refusal).ToList();

            refusals.Should().ContainSingle().Which.Json.Should().Contain("OffPlanSpawn");
        }

        [Fact]
        public async Task AnAlignedSpawnMovesTheStepToInProgressAndOnReturnToReturnedAndTheAnchorShowsItAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = Root(
                PlanScripts.WritePlanMixed(("Look up the counters", "pending", PlanScripts.Stable),
                    ("Report", "pending", null)),
                PlanScripts.Spawn(PlanScripts.Stable, TaskOne),
                ScriptedModelClient.Sql("SELECT 1 AS \"V\""));

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            var updates = (await EventsAsync(turn.RootRunId!.Value))
                .Where(e => e.Kind == (short)AskJoobyTurnEventKind.PlanUpdated).Select(e => e.Json).ToList();

            updates.Should().HaveCount(2);

            foreach (var json in updates)
            {
                using var document = JsonDocument.Parse(json);

                document.RootElement.GetProperty("auto").GetBoolean().Should().BeTrue();
            }

            updates[0].Should().Contain("\"from\":\"pending\",\"to\":\"in_progress\"");
            updates[1].Should().Contain("\"from\":\"in_progress\",\"to\":\"returned\"");

            var afterReturn = client.CallsWithTools.First(c => ResultsSeen(c) == 2);

            afterReturn.AllText.Should().Contain("1. [~] Look up the counters");

            var children = await ChildrenAsync(turn.RootRunId!.Value);

            children.Single().PlanStepNumber.Should().Be(1);

            turn.PlanDetails![^1].Should().Contain("\"status\":\"returned\"");
        }

        [Fact]
        public async Task ATurnWithNoPlanSpawnsAsBeforeAndRecordsNoAlignmentAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = Root(PlanScripts.Spawn(PlanScripts.Stable, TaskOne));

            var turn = await scenario.RunAsync(client, noEnvironment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.Text.Should().Contain("Final answer.");

            var children = await ChildrenAsync(turn.RootRunId!.Value);

            children.Should().ContainSingle();
            children[0].PlanAlignmentId.Should().Be(0);
            children[0].PlanStepNumber.Should().BeNull();
        }

        [Fact]
        public async Task TheOverlapThresholdIsReadFromTheSettingsAsync()
        {
            var (tenant, user) = await SpawnCapableUserAsync();

            var client = Root(
                PlanScripts.WritePlanMixed(("Look up", "pending", PlanScripts.Stable)),
                PlanScripts.Spawn(PlanScripts.Stable, TaskOne),
                PlanScripts.Spawn(PlanScripts.Stable, TaskNearOne));

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyDuplicateSpawnOverlap"] = "1" }, PlanScripts.Ask,
                tenantId: tenant, userName: user);

            (await ChildrenAsync(turn.RootRunId!.Value)).Should().HaveCount(2);
        }
    }
}