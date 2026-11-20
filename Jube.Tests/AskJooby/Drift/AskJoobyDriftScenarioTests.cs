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
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Test.AskJooby.Planning;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Drift
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyDriftScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Slice = "Your slice of it is:";
        private const string ChildReport = "CHILD-REPORT found two counters.";
        private const string SteerMarker = "You have moved away from the request";
        private const string WeatherTask = "Find the weather in London for today";
        private const string HolidayTask = "List the public holidays in Spain this year";

        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private static Dictionary<string, string> Mode(int mode, params (string Key, string Value)[] more)
        {
            var environment = new Dictionary<string, string> { ["AskJoobyDriftMode"] = mode.ToString() };

            foreach (var (key, value) in more)
            {
                environment[key] = value;
            }

            return environment;
        }

        private async Task<(int Tenant, string User)> UserAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();

            return (tenant, await scenario.SeedUserAsync(tenant, AskJoobyPermissions.Access, 44));
        }

        private static int ResultsSeen(ModelCallRecord call)
        {
            return call.Messages.SelectMany(m => m.Contents.OfType<FunctionResultContent>()).Count();
        }

        private static ScriptStep Repeated()
        {
            return ScriptedModelClient.Sql("SELECT \"NoSuchColumnWanders\" FROM \"Case\" WHERE {call} = {call}");
        }

        private static ScriptStep Varied()
        {
            return ScriptedModelClient.Sql("SELECT {call} AS \"V\"");
        }

        private static ScriptStep[] WanderSteps(int repeats)
        {
            return
            [
                PlanScripts.WritePlanMixed(("Earlier lookup", "done", PlanScripts.Stable),
                    ("Explain it", "pending", null), ("Summarise", "pending", null)),
                PlanScripts.Spawn(PlanScripts.Stable, WeatherTask),
                PlanScripts.Spawn(PlanScripts.Stable, WeatherTask),
                PlanScripts.Spawn(PlanScripts.Stable, HolidayTask),
                .. Enumerable.Range(0, repeats).Select(_ => Repeated())
            ];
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

            return rows.Select(r => (r.KindId, r.DetailJson)).ToList();
        }

        private static IEnumerable<(short Kind, string Json)> Of(IEnumerable<(short Kind, string Json)> events,
            AskJoobyTurnEventKind kind)
        {
            return events.Where(e => e.Kind == (short)kind);
        }

        [Fact]
        public async Task W1WanderInObserveModeRecordsTheDetectionAndRunsToCompletionWithoutASteerAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = Root(WanderSteps(12));

            var turn = await scenario.RunAsync(client, Mode(1), PlanScripts.Ask, tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");
            turn.StopReasonId.Should().Be(1);

            var events = await EventsAsync(turn.RootRunId!.Value);

            var detected = Of(events, AskJoobyTurnEventKind.DriftDetected).ToList();

            detected.Should().NotBeEmpty();
            detected[0].Json.Should().Contain("OffPlanSpawns").And.Contain("\"mode\":\"Observe\"");

            Of(events, AskJoobyTurnEventKind.DriftSteer).Should().BeEmpty();
            client.Calls.Should().NotContain(c => c.Saw(SteerMarker));
        }

        [Fact]
        public async Task W1WanderInSteerModeSendsExactlyOneSteerWithTheAskAndTheCurrentStepAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = Root(WanderSteps(14));

            var turn = await scenario.RunAsync(client, Mode(2), PlanScripts.Ask, tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");
            turn.StopReasonId.Should().Be(1);

            var steered = client.Calls.Where(c => c.Saw(SteerMarker)).ToList();

            steered.Should().ContainSingle();
            steered[0].AllText.Should().Contain(PlanScripts.Ask).And.Contain("You are on step 2: Explain it");

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftSteer).Should().ContainSingle();
        }

        [Fact]
        public async Task W1WanderInEnforceModeStopsWithDriftOnceTheModelIgnoresTheSteerAndStillAnswersAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = Root(WanderSteps(30));

            var turn = await scenario.RunAsync(client, Mode(3), PlanScripts.Ask, tenantId: tenant, userName: user);

            turn.StopReasonId.Should().Be(16);
            turn.Text.Should().Contain(ScriptedModelClient.DefaultWrapUpText);
            turn.Steps.Should().Contain(s => s.Contains("moved away from the request and did not come back"));

            var calls = client.Calls;
            var steerIndex = calls.ToList().FindIndex(c => c.Saw(SteerMarker));

            steerIndex.Should().BeGreaterThanOrEqualTo(0);
            calls.Skip(steerIndex + 1).Count().Should().BeLessThanOrEqualTo(4 + 1 + 2);

            calls.Count(c => c.Saw(SteerMarker)).Should().Be(1);
            client.CallsWithoutTools.Should().BeGreaterThan(0);

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftSteer).Should().ContainSingle();
            Of(events, AskJoobyTurnEventKind.DriftDetected).Should().Contain(e => e.Json.Contains("\"action\":\"Stop\""));
        }

        [Fact]
        public async Task W2ATurnThatObeysTheSteerIsNotStoppedAndRecordsOneSteerAndCompletesAsync()
        {
            var (tenant, user) = await UserAsync();
            var steps = WanderSteps(14);
            var obeyed = false;

            var client = new ScriptedModelClient((_, call) =>
                    obeyed ? new ScriptStep.Text("Final answer.")
                    : ResultsSeen(call) < steps.Length ? steps[ResultsSeen(call)]
                    : new ScriptStep.Text("Final answer."))
                .WhenSaw(Slice, new ScriptStep.Text(ChildReport))
                .When(call =>
                    {
                        if (!call.Saw(SteerMarker))
                        {
                            return false;
                        }

                        obeyed = true;

                        return true;
                    },
                    PlanScripts.WritePlanMixed(("Earlier lookup", "done", PlanScripts.Stable),
                        ("Explain it", "in_progress", null), ("Summarise", "pending", null)));

            var turn = await scenario.RunAsync(client, Mode(3), PlanScripts.Ask, tenantId: tenant, userName: user);

            obeyed.Should().BeTrue();
            turn.StopReasonId.Should().Be(1);
            turn.Text.Should().Contain("Final answer.");
            turn.Text.Should().NotContain(ScriptedModelClient.DefaultWrapUpText);

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftSteer).Should().ContainSingle();
            Of(events, AskJoobyTurnEventKind.WrapUp).Should().BeEmpty();
        }

        [Fact]
        public async Task W3AGoodLongPlannedTurnProducesNoDriftEventsAtTheDefaultThresholdsEvenInEnforceModeAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = Root(
                PlanScripts.WritePlanMixed(("Count the counters", "pending", PlanScripts.Stable),
                    ("List the schedules", "pending", PlanScripts.Stable),
                    ("Show the rule changes", "pending", PlanScripts.Stable), ("Report", "pending", null)),
                Varied(),
                PlanScripts.Spawn(PlanScripts.Stable, "Count the TTL counters configured on the tenant alpha"),
                Varied(),
                PlanScripts.WritePlanMixed(("Count the counters", "done", PlanScripts.Stable),
                    ("List the schedules", "in_progress", PlanScripts.Stable),
                    ("Show the rule changes", "pending", PlanScripts.Stable), ("Report", "pending", null)),
                Varied(),
                PlanScripts.Spawn(PlanScripts.Stable, "List the report schedules owned by the finance group"),
                Varied(),
                PlanScripts.WritePlanMixed(("Count the counters", "done", PlanScripts.Stable),
                    ("List the schedules", "done", PlanScripts.Stable),
                    ("Show the rule changes", "in_progress", PlanScripts.Stable), ("Report", "pending", null)),
                Varied(),
                PlanScripts.Spawn(PlanScripts.Stable, "Show every fraud rule that was changed this week by anyone"),
                Varied(),
                PlanScripts.WritePlanMixed(("Count the counters", "done", PlanScripts.Stable),
                    ("List the schedules", "done", PlanScripts.Stable),
                    ("Show the rule changes", "done", PlanScripts.Stable), ("Report", "in_progress", null)),
                Varied());

            var turn = await scenario.RunAsync(client, Mode(3), PlanScripts.Ask, tenantId: tenant, userName: user);

            turn.StopReasonId.Should().Be(1);
            turn.Text.Should().Contain("Final answer.");

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftDetected).Should().BeEmpty();
            Of(events, AskJoobyTurnEventKind.DriftSteer).Should().BeEmpty();
            events.Count(e => e.Kind == (short)AskJoobyTurnEventKind.PlanUpdated).Should().BeGreaterThan(3);
        }

        [Theory]
        [InlineData(4, false)]
        [InlineData(5, true)]
        public async Task W3AStalledPlanFiresTheSignalAtTheThresholdAndNotOneBelowItAsync(int calls, bool fires)
        {
            var (tenant, user) = await UserAsync();

            var steps = new List<ScriptStep>
            {
                PlanScripts.WritePlanMixed(("Look it up", "pending", null), ("Answer", "pending", null))
            };

            steps.AddRange(Enumerable.Range(0, calls).Select(_ => Varied()));

            var client = Root([.. steps]);

            var turn = await scenario.RunAsync(client, Mode(1, ("AskJoobyDriftStallModelCalls", "5")),
                PlanScripts.Ask, tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");

            var detected = Of(await EventsAsync(turn.RootRunId!.Value), AskJoobyTurnEventKind.DriftDetected).ToList();

            if (fires)
            {
                detected.Should().ContainSingle().Which.Json.Should().Contain("PlanStalled");
            }
            else
            {
                detected.Should().BeEmpty();
            }
        }

        [Fact]
        public async Task W4ATurnDirectedByAGraphWorkflowIsExemptEvenWhenItWandersAsync()
        {
            var (tenant, user) = await UserAsync();

            var steps = new List<ScriptStep>
            {
                new ScriptStep.ToolCall("FindGraphWorkflow", new Dictionary<string, object?>
                {
                    ["task"] = "count transactions over 243 in three days"
                })
            };

            steps.AddRange(WanderSteps(30));

            var turn = await scenario.RunAsync(Root([.. steps]), Mode(3), PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.StopReasonId.Should().Be(1);

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftDetected).Should().BeEmpty();
            Of(events, AskJoobyTurnEventKind.DriftSteer).Should().BeEmpty();
        }

        [Fact]
        public async Task W4AnAnalyticsTrainingTurnIsExemptEvenWhenItWandersAsync()
        {
            var (tenant, user) = await UserAsync();

            var steps = new List<ScriptStep>
            {
                PlanScripts.Spawn("advanced-analytics-training-classifier-trees", "Train a classifier on the sample")
            };

            steps.AddRange(WanderSteps(30));

            var turn = await scenario.RunAsync(Root([.. steps]), Mode(3), PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.StopReasonId.Should().Be(1);

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftDetected).Should().BeEmpty();
        }

        [Fact]
        public async Task W5ATwoCallTurnWithNoPlanProducesNoDriftEventsAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(Root(Varied(), Varied()), Mode(3), PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.StopReasonId.Should().Be(1);
            turn.Text.Should().Contain("Final answer.");

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftDetected).Should().BeEmpty();
        }

        [Fact]
        public async Task ATurnWithNoPlanThatKeepsWorkingRecordsTheNoPlanSignalAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(Root(Varied(), Varied(), Varied(), Varied(), Varied()), Mode(1),
                PlanScripts.Ask, tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");

            var detected = Of(await EventsAsync(turn.RootRunId!.Value), AskJoobyTurnEventKind.DriftDetected).ToList();

            detected.Should().ContainSingle().Which.Json.Should().Contain("NoPlan");
        }

        [Fact]
        public async Task DriftModeOffRecordsNothingWhateverTheTurnDoesAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(Root(WanderSteps(12)), Mode(0), PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.StopReasonId.Should().Be(1);

            var events = await EventsAsync(turn.RootRunId!.Value);

            Of(events, AskJoobyTurnEventKind.DriftDetected).Should().BeEmpty();
        }

        [Fact]
        public async Task ASoftSteerIsRecordedAsAnEventNamingTheLimitItWasForAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = Root(Varied(), Varied(), Varied(), Varied(), Varied(), Varied(), Varied(), Varied());

            var turn = await scenario.RunAsync(client, Mode(1, ("AskJoobyMaxModelCallsPerTurn", "6")),
                PlanScripts.Ask, tenantId: tenant, userName: user);

            var soft = Of(await EventsAsync(turn.RootRunId!.Value), AskJoobyTurnEventKind.SoftSteer).ToList();

            soft.Should().ContainSingle();

            using var document = JsonDocument.Parse(soft[0].Json);

            document.RootElement.GetProperty("reason").GetString().Should().Be("IterationCap");
        }

        [Fact]
        public async Task TheDriftBadgeAppearsOnATurnThatDriftedAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(Root(WanderSteps(12)), Mode(1), PlanScripts.Ask, tenantId: tenant,
                userName: user);

            await using var db = fx.GetDbContext();

            var flags = (await db.AskJoobyRun.Where(w => w.Id == turn.RootRunId!.Value).FirstAsync()).HealthFlags;

            flags.Should().NotBeNull();
            (flags!.Value & 16).Should().Be(16);
        }
    }
}
