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
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Test.AskJooby.Planning;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Health
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyTurnHealthScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Slice = "Your slice of it is:";
        private const string ChildReport = "CHILD-REPORT found two counters.";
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

        private async Task<(int Tenant, string User)> UserAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();

            return (tenant, await scenario.SeedUserAsync(tenant, AskJoobyPermissions.Access, 44));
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

        private static ScriptStep.ToolCall Varied()
        {
            return ScriptedModelClient.Sql("SELECT {call} AS \"V\"");
        }

        private static ScriptStep.ToolCall Repeated()
        {
            return ScriptedModelClient.Sql("SELECT \"NoSuchColumnWanders\" FROM \"Case\" WHERE {call} = {call}");
        }

        private async Task<(byte? Level, byte? Effort, byte? PeakLevel, byte? PeakEffort, int Children, int Searches)>
            StoredAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            var root = await db.AskJoobyRun.Where(w => w.Id == rootRunId).FirstAsync();
            var children = await db.AskJoobyRun.CountAsync(w => w.ParentAskJoobyRunId == rootRunId);

            var searches = await db.AskJoobyToolCall
                .CountAsync(w => w.ToolName == "SearchRag" && w.AskJoobyRunId == rootRunId);

            return (root.HealthLevelId, root.HealthEffortId, root.PeakHealthLevelId, root.PeakHealthEffortId, children,
                searches);
        }

        private async Task<List<(short Kind, string Json)>> EventsAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            var rows = await db.AskJoobyTurnEvent.Where(w => w.AskJoobyRunId == rootRunId).OrderBy(o => o.Id)
                .ToListAsync();

            return [.. rows.Select(r => (r.KindId, r.DetailJson))];
        }

        [Fact]
        public async Task S0GoodShortTurnIsOnTrackAndProportionateAndTheChatIsToldSoAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = Root(Varied());

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");
            turn.StopReasonId.Should().Be(1);
            turn.Health.Should().NotBeEmpty().And.OnlyContain(health =>
                health.Level == "OnTrack" && health.Effort == "Proportionate");

            var stored = await StoredAsync(turn.RootRunId!.Value);

            stored.Level.Should().Be(1);
            stored.Effort.Should().Be(1);
            stored.PeakLevel.Should().Be(1);
            stored.PeakEffort.Should().Be(1);
        }

        [Fact]
        public async Task S0KnownAnswerQuestionUsesNoDelegationAndAtMostOneRetrievalAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = Root();

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(),
                "What does the word Jooby stand for?",
                tenantId: tenant, userName: user);

            turn.StopReasonId.Should().Be(1);

            var stored = await StoredAsync(turn.RootRunId!.Value);

            stored.Children.Should().Be(0, "a known answer needs no specialist");
            stored.Searches.Should().BeLessThanOrEqualTo(1);
            stored.Effort.Should().Be(1);
            turn.Health.Should().NotBeEmpty().And.OnlyContain(health =>
                health.Level == "OnTrack" && health.Effort == "Proportionate");
        }

        [Fact]
        public async Task S0WanderingTurnIsWatchedFirstAndThenOffTrackAndStillAnswersInObserveModeAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = Root(
                PlanScripts.Spawn(PlanScripts.Stable, WeatherTask),
                Repeated(), Repeated(), Repeated(), Repeated(), Repeated(), Repeated(), Repeated(), Repeated(),
                Repeated(), Repeated(), Repeated(), Repeated());

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");
            turn.StopReasonId.Should().Be(1, "the grade only informs: it never stops or steers a turn");

            var levels = (turn.Health ?? []).Select(h => h.Level).ToList();

            levels.Should().Contain("Watching");
            levels.Should().Contain("OffTrack");
            levels.IndexOf("Watching").Should().BeLessThan(levels.IndexOf("OffTrack"));

            (turn.Health ?? [])[^1].PeakLevel.Should().Be("OffTrack");
            (turn.Health ?? []).SelectMany(h => h.Reasons).Select(r => r.Code).Should().Contain("NoPlan").And
                .Contain("NoNewEvidence");

            var stored = await StoredAsync(turn.RootRunId!.Value);

            stored.PeakLevel.Should().Be(3);

            var events = await EventsAsync(turn.RootRunId!.Value);

            events.Should().NotContain(e => e.Kind == (short)AskJoobyTurnEventKind.DriftSteer);
        }

        [Fact]
        public async Task S0ExtravagantTurnIsGradedExtremeEvenThoughItEventuallyAnswersAsync()
        {
            var (tenant, user) = await UserAsync();

            var plan = PlanScripts.WritePlanMixed([
                .. Enumerable.Range(1, 8)
                    .Select(i => ($"Gather part {i}", "pending", (string?)PlanScripts.Stable))
            ]);

            List<ScriptStep> steps =
            [
                plan,
                .. Enumerable.Range(1, 6)
                    .Select(i => PlanScripts.Spawn(PlanScripts.Stable, $"Gather part {i} of the answer")),
                .. Enumerable.Range(1, 14).Select(_ => Varied())
            ];

            var turn = await scenario.RunAsync(Root([.. steps]), new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");
            turn.StopReasonId.Should().Be(1);

            (turn.Health ?? []).Should().NotBeEmpty();
            var last = (turn.Health ?? [])[^1];
            last.Effort.Should().Be("Extreme");
            last.Reasons.Count(r => r.Code.StartsWith("Effort")).Should().BeGreaterThanOrEqualTo(2);
            last.Meters.Single(m => m.Key == "ToolCalls").Used.Should().BeGreaterThanOrEqualTo(15);

            var stored = await StoredAsync(turn.RootRunId!.Value);

            stored.Effort.Should().Be(3);
            stored.PeakEffort.Should().Be(3);
        }

        [Fact]
        public async Task TheTurnCanAskForItsOwnHealthAndItIsNotCountedAsAToolCallOrAsEvidenceAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = Root(Varied(),
                new ScriptStep.ToolCall("CheckTurnHealth", new Dictionary<string, object?>()));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.Text.Should().Contain("Final answer.");

            await using var db = fx.GetDbContext();

            var call = await db.AskJoobyToolCall
                .Where(w => w.AskJoobyRunId == turn.RootRunId && w.ToolName == "CheckTurnHealth")
                .FirstOrDefaultAsync();

            call.Should().NotBeNull();
            call!.Result.Should().StartWith("Level: OnTrack. Effort: Proportionate.");
        }

        [Fact]
        public async Task SwitchingHealthOffSilencesTheStreamAndLeavesTheColumnsEmptyAsync()
        {
            var (tenant, user) = await UserAsync();

            var plan = PlanScripts.WritePlanMixed([
                .. Enumerable.Range(1, 8)
                    .Select(i => ($"Gather part {i}", "pending", (string?)PlanScripts.Stable))
            ]);

            List<ScriptStep> steps =
            [
                plan,
                .. Enumerable.Range(1, 8)
                    .Select(i => PlanScripts.Spawn(PlanScripts.Stable, $"Gather part {i} of the answer"))
            ];

            var turn = await scenario.RunAsync(Root([.. steps]),
                new Dictionary<string, string> { ["AskJoobyHealthEnabled"] = "False" }, PlanScripts.Ask,
                tenantId: tenant, userName: user);

            turn.Health.Should().BeEmpty();

            var stored = await StoredAsync(turn.RootRunId!.Value);

            stored.Level.Should().BeNull();
            stored.PeakEffort.Should().BeNull();
        }

        [Fact]
        public async Task TheGradeIsTheSameWhateverTheDriftModeIsBecauseTheDriftModeOnlyGovernsActionAsync()
        {
            var levels = new List<string?>();

            foreach (var mode in new[] { "0", "1" })
            {
                var (tenant, user) = await UserAsync();

                var client = Root(
                    PlanScripts.WritePlanMixed(("Earlier lookup", "done", PlanScripts.Stable),
                        ("Explain it", "pending", null)),
                    PlanScripts.Spawn(PlanScripts.Stable, WeatherTask),
                    PlanScripts.Spawn(PlanScripts.Stable, WeatherTask),
                    PlanScripts.Spawn(PlanScripts.Stable, HolidayTask));

                var turn = await scenario.RunAsync(client,
                    new Dictionary<string, string> { ["AskJoobyDriftMode"] = mode },
                    PlanScripts.Ask, tenantId: tenant, userName: user);

                levels.Add(turn.Health is { Count: > 0 } recorded ? recorded[^1].PeakLevel : null);
            }

            levels[0].Should().Be(levels[1]);
        }
    }
}