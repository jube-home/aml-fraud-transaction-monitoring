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
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Test.AskJooby.Planning;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.Relevance
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyOnTaskScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string ValidatorMarker = "Check the reply for invented specifics";
        private const string ReviserMarker = "You already answered a question once";
        private const string Passed = "STATUS: PASSED\nREASON:\nKIND:\n";

        private const string Failed =
            "STATUS: FAILED\nREASON: The key AskJoobyInvented is not in the Pasture.\nKIND: ERROR\n";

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

        private static ScriptedModelClient PlannedRoot(string validatorVerdict)
        {
            return new ScriptedModelClient((index, _) => index switch
                {
                    1 => PlanScripts.WritePlan(null, ("Find the model", "in_progress"), ("Count the rows", "pending"),
                        ("Say which has most", "pending")),
                    2 => ScriptedModelClient.Sql("SELECT 2 AS \"V\""),
                    _ => new ScriptStep.Text("Answer text.")
                })
                .WhenSaw(ValidatorMarker, new ScriptStep.Text(validatorVerdict));
        }

        private async Task<List<(short Kind, string Json)>> EventsAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            return
            [
                .. (await db.AskJoobyTurnEvent.Where(w => w.AskJoobyRunId == rootRunId).OrderBy(o => o.Id)
                    .ToListAsync()).Select(r => (r.KindId, r.DetailJson))
            ];
        }

        private async Task<int?> HealthFlagsAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            return await db.AskJoobyRun.Where(w => w.Id == rootRunId).Select(s => s.HealthFlags).FirstAsync();
        }

        [Fact]
        public async Task APartialVerdictAppendsTheNoteListsTheUnaddressedStepsAndRaisesTheBadgeAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = PlannedRoot(Passed + "ADDRESSES: PARTIAL\nUNADDRESSED: 2, 3");

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            turn.Text.Should().Contain("Answer text.").And.Contain("addresses only part of what was asked");
            turn.Text.Should().Contain("2. Count the rows").And.Contain("3. Say which has most");
            turn.Steps.Should().Contain(s => s.Contains("addresses only part of what was asked"));

            var verdicts = (await EventsAsync(turn.RootRunId!.Value))
                .Where(e => e.Kind == (short)AskJoobyTurnEventKind.OnTaskVerdict).ToList();

            verdicts.Should().ContainSingle();
            verdicts[0].Json.Should().Contain("\"addresses\":\"Partial\"").And.Contain("[2,3]")
                .And.Contain("\"hadPlan\":true");

            ((AskJoobyRunHealthFlag)(await HealthFlagsAsync(turn.RootRunId.Value))!.Value)
                .Should().HaveFlag(AskJoobyRunHealthFlag.OffAsk);

            client.Calls.Should().Contain(c => c.Saw(ValidatorMarker) && c.Saw("ADDRESSES: [YES, PARTIAL or NO")
                                                                      && c.Saw("2. Count the rows"));
        }

        [Fact]
        public async Task ANoVerdictWithoutAPlanSaysSoWithoutListingStepsAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = new ScriptedModelClient((index, _) => index == 1
                    ? ScriptedModelClient.Sql("SELECT 1 AS \"V\"")
                    : new ScriptStep.Text("Answer text."))
                .WhenSaw(ValidatorMarker, new ScriptStep.Text(Passed + "ADDRESSES: NO"));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), tenantId: tenant,
                userName: user, enableValidation: true);

            turn.Text.Should().Contain("does not address what was asked").And.NotContain("Steps of the plan");

            (await EventsAsync(turn.RootRunId!.Value)).Single(e => e.Kind == (short)AskJoobyTurnEventKind.OnTaskVerdict)
                .Json.Should().Contain("\"addresses\":\"No\"").And.Contain("\"hadPlan\":false");
        }

        [Fact]
        public async Task AYesVerdictIsRecordedForMeasurementButAddsNoNoteAndNoBadgeAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(PlannedRoot(Passed + "ADDRESSES: YES"),
                new Dictionary<string, string>(), PlanScripts.Ask, tenantId: tenant, userName: user,
                enableValidation: true);

            turn.Text.Should().Contain("Answer text.").And.NotContain("Jadek checked the reply");

            (await EventsAsync(turn.RootRunId!.Value)).Single(e => e.Kind == (short)AskJoobyTurnEventKind.OnTaskVerdict)
                .Json.Should().Contain("\"addresses\":\"Yes\"");

            ((AskJoobyRunHealthFlag)(await HealthFlagsAsync(turn.RootRunId.Value) ?? 0))
                .Should().NotHaveFlag(AskJoobyRunHealthFlag.OffAsk);
        }

        [Fact]
        public async Task WithTheCheckOffThePromptNeverAsksForAVerdictAndNothingIsRecordedAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = PlannedRoot(Passed + "ADDRESSES: NO");

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyOnTaskCheck"] = "False" },
                PlanScripts.Ask, tenantId: tenant, userName: user, enableValidation: true);

            client.Calls.Where(c => c.Saw(ValidatorMarker)).Should().OnlyContain(c => !c.Saw("ADDRESSES:"));
            turn.Text.Should().NotContain("Jadek checked the reply");
            (await EventsAsync(turn.RootRunId!.Value)).Where(e => e.Kind == (short)AskJoobyTurnEventKind.OnTaskVerdict)
                .Should().BeEmpty();
        }

        [Fact]
        public async Task TheReviseRunIsStoppedAtItsWallClockAndHasNoWayToSendOutSpecialistsAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = PlannedRoot(Failed + "ADDRESSES: YES")
                .WhenSaw(ReviserMarker, new ScriptStep.Hang());

            var watch = Stopwatch.StartNew();

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyValidationWallClockSeconds"] = "2" }, PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            watch.Stop();

            turn.Steps.Should().Contain(s => s.Contains("Couldn't get a revised draft"));
            turn.Text.Should().Contain("Answer text.");
            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(60));

            var reviseCalls = client.Calls.Where(c => c.Saw(ReviserMarker)).ToList();

            reviseCalls.Should().NotBeEmpty();
            reviseCalls.Should().OnlyContain(c => c.ToolNames != null && !c.ToolNames.Contains("SpawnAgent")
                                                                      && !c.ToolNames.Contains("SpawnAgents")
                                                                      && !c.ToolNames.Contains("WritePlan"));
        }

        [Fact]
        public async Task AReviseRunThatIgnoresCancellationIsAbandonedAndTheTurnStillEndsAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = PlannedRoot(Failed + "ADDRESSES: YES")
                .WhenSaw(ReviserMarker, new ScriptStep.Stall());
            var watch = Stopwatch.StartNew();

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyValidationWallClockSeconds"] = "2" }, PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            watch.Stop();

            turn.Steps.Should().Contain(s => s.Contains("Couldn't get a revised draft"));
            turn.Text.Should().Contain("Answer text.");
            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(60));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AReviseRunThatTimesOutOrFailsLeavesNoChildRunRunningAsync(bool fails)
        {
            var (tenant, user) = await UserAsync();
            var client = PlannedRoot(Failed + "ADDRESSES: YES")
                .WhenSaw(ReviserMarker, fails ? new ScriptStep.Throw("Scripted failure.") : new ScriptStep.Stall());

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyValidationWallClockSeconds"] = "2" }, PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            await using var db = fx.GetDbContext();

            var children = await db.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == turn.ConversationId && w.ParentAskJoobyRunId != null)
                .ToListAsync();

            children.Should().NotBeEmpty();
            children.Should().NotContain(w => w.StatusId == null || w.StatusId == (byte)AskJoobyRunStatus.Running);
            children.Should().Contain(w => w.StatusId == (byte)AskJoobyRunStatus.Failed);
        }

        [Fact]
        public async Task AVerdictBlockedByAgentGuardIsNoVerdictAndTheAnswerSaysItWasNotCheckedAsync()
        {
            var (tenant, user) = await UserAsync();
            var client = PlannedRoot(ToolCallAndResultGuardChatClient.ReplyRefusalPrefix + " 'x' rule caught it: y");

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            turn.Text.Should().Contain("Answer text.").And.Contain("Not checked.");
            turn.Steps.Should().NotContain(s => s.Contains("found something to fix"));
        }

        [Fact]
        public async Task OneRevisionIsAllowedByDefaultThenANoteReplacesAnotherAttemptAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = RevisionChain();

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            client.Calls.Count(c => c.Saw(ReviserMarker)).Should().Be(1);
            turn.Text.Should().Contain("Revised answer.").And.NotContain("Revised again.");
            turn.Text.Should().Contain("second check against the docs and still couldn't confirm");
        }

        [Fact]
        public async Task ASecondRevisionIsMadeWhenTheSettingAllowsItAsync()
        {
            var (tenant, user) = await UserAsync();

            var client = RevisionChain();

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyMaxRevisionsPerTurn"] = "2" }, PlanScripts.Ask,
                tenantId: tenant, userName: user, enableValidation: true);

            client.Calls.Count(c => c.Saw(ReviserMarker)).Should().Be(2);
            turn.Steps.Should().Contain(s => s.Contains("Revised and re-checked"));
            turn.Text.Should().Contain("Revised again.");
        }

        private static ScriptedModelClient RevisionChain()
        {
            return new ScriptedModelClient((index, _) => index == 1
                    ? ScriptedModelClient.Sql("SELECT 1 AS \"V\"")
                    : new ScriptStep.Text("Answer text."))
                .When(c => c.Saw(ReviserMarker) && c.Saw("Your reply:\nRevised answer."),
                    new ScriptStep.Text("Revised again."))
                .When(c => c.Saw(ReviserMarker), new ScriptStep.Text("Revised answer."))
                .When(c => c.Saw(ValidatorMarker) && c.Saw("Generated reply to check:\nRevised again."),
                    new ScriptStep.Text(Passed + "ADDRESSES: YES"))
                .When(c => c.Saw(ValidatorMarker), new ScriptStep.Text(Failed + "ADDRESSES: YES"));
        }
    }
}