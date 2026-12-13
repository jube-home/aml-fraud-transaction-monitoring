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

using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Test.AskJooby.Planning;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.Resume
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyResumeScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Brief = "This turn continues an earlier one that stopped before it finished";

        private static readonly Dictionary<string, string> stopsAtSix = new()
        {
            ["AskJoobyMaxModelCallsPerTurn"] = "6"
        };

        private static readonly IReadOnlyDictionary<string, string> noLimits = FrozenDictionary<string, string>.Empty;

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

        private static ScriptedModelClient WanderingRoot()
        {
            return new ScriptedModelClient((index, _) => index switch
            {
                1 => PlanScripts.WritePlan(null, ("Find the model", "in_progress"), ("Count the rows", "pending"),
                    ("Say which has most", "pending")),
                2 => ScriptedModelClient.Sql("SELECT 2 AS \"V\""),
                3 => PlanScripts.WritePlan(null, ("Find the model", "done"), ("Count the rows", "in_progress"),
                    ("Say which has most", "pending")),
                _ => ScriptedModelClient.Sql($"SELECT {index} AS \"V\"")
            });
        }

        private static ScriptedModelClient ResumedRoot()
        {
            return new ScriptedModelClient((index, _) => index <= 5
                ? ScriptedModelClient.Sql($"SELECT {index + 100} AS \"V\"")
                : new ScriptStep.Text("Carried on and finished."));
        }

        private async Task<(TurnScenarioResult Turn, int Tenant, string User)> StoppedTurnAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(WanderingRoot(), stopsAtSix, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            return (turn, tenant, user);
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

        [Fact]
        public async Task ATurnThatStopsEarlyStoresItsPlanAndEvidenceDigestAndOffersContinueAsync()
        {
            var (turn, _, _) = await StoppedTurnAsync();

            turn.StopReasonId.Should().Be((byte)TurnStopReason.IterationCap);
            turn.ResumeOffered.Should().Be(turn.RootRunId);

            await using var db = fx.GetDbContext();

            var run = await db.AskJoobyRun.FirstAsync(w => w.Id == turn.RootRunId);

            run.ResumePlanJson.Should().Contain("Count the rows").And.Contain("\"status\":\"in_progress\"")
                .And.Contain("\"status\":\"done\"");

            run.ResumeDigest.Should().Contain("RunSqlQuery(").And.NotContain("WritePlan");
            run.ResumeDigest!.Length.Should().BeLessOrEqualTo(2400);
        }

        [Fact]
        public async Task ATurnThatCompletesStoresNothingToResumeAndOffersNoContinueAsync()
        {
            var (tenant, user) = await UserAsync();

            var turn = await scenario.RunAsync(
                ScriptedModelClient.FromSteps(ScriptedModelClient.Sql("SELECT 1 AS \"V\"")),
                new Dictionary<string, string>(), tenantId: tenant, userName: user);

            turn.StopReasonId.Should().Be((byte)TurnStopReason.Completed);
            turn.Kinds.Should().NotContain("Resume");

            await using var db = fx.GetDbContext();

            (await db.AskJoobyRun.FirstAsync(w => w.Id == turn.RootRunId)).ResumePlanJson.Should().BeNull();
        }

        [Fact]
        public async Task TheResumedTurnsFirstModelCallCarriesThePreviousPlanWithMarksAndTheDigestAsync()
        {
            var (first, tenant, user) = await StoppedTurnAsync();

            var client = ResumedRoot();

            var second = await scenario.RunAsync(client, noLimits, "Continue", tenantId: tenant, userName: user,
                existingConversationId: first.ConversationId, resumeFromRunId: first.RootRunId);

            second.Text.Should().Contain("Carried on and finished.");

            var firstCall = client.Calls[0];

            firstCall.AllText.Should().Contain(Brief).And.Contain(PlanScripts.Ask);
            firstCall.AllText.Should().Contain("1. [x] Find the model").And.Contain("2. [>] Count the rows")
                .And.Contain("3. [ ] Say which has most");

            firstCall.AllText.Should().Contain("- RunSqlQuery(");
            firstCall.AllText.Should().Contain("stopped before it finished").And.Contain("IterationCap");
        }

        [Fact]
        public async Task ALaterAnchorReflectsTheResumedPlanAndTheOriginalAskNotTheWordContinueAsync()
        {
            var (first, tenant, user) = await StoppedTurnAsync();

            var client = ResumedRoot();

            await scenario.RunAsync(client, noLimits, "Continue", tenantId: tenant, userName: user,
                existingConversationId: first.ConversationId, resumeFromRunId: first.RootRunId);

            var anchored = client.Calls.Where(c => c.Index >= 2 && c.Saw("Your plan, revision 1")).ToList();

            anchored.Should().NotBeEmpty();
            anchored[0].AllText.Should().Contain("2. [>] Count the rows");
            anchored[0].AllText.Should().Contain("The caller asked, verbatim:\n" + PlanScripts.Ask);
        }

        [Fact]
        public async Task TheResumedRunIsLinkedAndAResumeEventNamesTheTurnItPickedUpAsync()
        {
            var (first, tenant, user) = await StoppedTurnAsync();

            var second = await scenario.RunAsync(ResumedRoot(), noLimits, "Continue", tenantId: tenant,
                userName: user, existingConversationId: first.ConversationId, resumeFromRunId: first.RootRunId);

            await using var db = fx.GetDbContext();

            (await db.AskJoobyRun.FirstAsync(w => w.Id == second.LatestRootRunId)).ResumeFromRunId.Should()
                .Be(first.RootRunId);

            var resume = (await EventsAsync(second.LatestRootRunId!.Value))
                .Where(e => e.Kind == (short)AskJoobyTurnEventKind.Resume).ToList();

            resume.Should().ContainSingle();

            using var detail = JsonDocument.Parse(resume[0].Json);

            detail.RootElement.GetProperty("fromRunId").GetInt32().Should().Be(first.RootRunId!.Value);
            detail.RootElement.GetProperty("stopReason").GetString().Should().Be("IterationCap");
            detail.RootElement.GetProperty("planSteps").GetInt32().Should().Be(3);
            detail.RootElement.GetProperty("viaPhrase").GetBoolean().Should().BeFalse();
        }

        [Fact]
        public async Task ATypedContinueResumesTheLatestStoppedTurnWithoutAnIdAsync()
        {
            var (first, tenant, user) = await StoppedTurnAsync();

            var client = ResumedRoot();

            var second = await scenario.RunAsync(client, noLimits, "please carry on", tenantId: tenant,
                userName: user, existingConversationId: first.ConversationId);

            client.Calls[0].AllText.Should().Contain(Brief);

            (await EventsAsync(second.LatestRootRunId!.Value))
                .Single(e => e.Kind == (short)AskJoobyTurnEventKind.Resume)
                .Json.Should().Contain("\"viaPhrase\":true");
        }

        [Fact]
        public async Task ATurnThatWasAlreadyContinuedIsNotContinuedAgainAsync()
        {
            var (first, tenant, user) = await StoppedTurnAsync();

            await scenario.RunAsync(ResumedRoot(), noLimits, "Continue", tenantId: tenant, userName: user,
                existingConversationId: first.ConversationId, resumeFromRunId: first.RootRunId);

            var client = ResumedRoot();

            await scenario.RunAsync(client, noLimits, "Continue", tenantId: tenant, userName: user,
                existingConversationId: first.ConversationId, resumeFromRunId: first.RootRunId);

            client.Calls[0].AllText.Should().NotContain(Brief);
        }

        [Fact]
        public async Task ARunFromAnotherConversationOrTenantCannotBeResumedAsync()
        {
            var (first, tenant, user) = await StoppedTurnAsync();

            var otherConversation = ResumedRoot();

            await scenario.RunAsync(otherConversation, noLimits, "Continue", tenantId: tenant, userName: user,
                resumeFromRunId: first.RootRunId);

            otherConversation.Calls[0].AllText.Should().NotContain(Brief);

            var (otherTenant, otherUser) = await UserAsync();

            var otherTenantClient = ResumedRoot();

            await scenario.RunAsync(otherTenantClient, noLimits, "Continue", tenantId: otherTenant,
                userName: otherUser, resumeFromRunId: first.RootRunId);

            otherTenantClient.Calls[0].AllText.Should().NotContain(Brief);
        }

        [Fact]
        public async Task WithResumeSwitchedOffNothingIsStoredAndNoContinueIsOfferedAsync()
        {
            var (tenant, user) = await UserAsync();

            var environment = new Dictionary<string, string>(stopsAtSix) { ["AskJoobyResumeEnabled"] = "False" };

            var turn = await scenario.RunAsync(WanderingRoot(), environment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            turn.StopReasonId.Should().Be((byte)TurnStopReason.IterationCap);
            turn.Kinds.Should().NotContain("Resume");

            await using var db = fx.GetDbContext();

            (await db.AskJoobyRun.FirstAsync(w => w.Id == turn.RootRunId)).ResumeDigest.Should().BeNull();
        }

        [Fact]
        public async Task TheDigestIsCappedToTheConfiguredLengthAsync()
        {
            var (tenant, user) = await UserAsync();

            var environment = new Dictionary<string, string>(stopsAtSix) { ["AskJoobyResumeDigestCharacters"] = "200" };

            var turn = await scenario.RunAsync(WanderingRoot(), environment, PlanScripts.Ask, tenantId: tenant,
                userName: user);

            await using var db = fx.GetDbContext();

            (await db.AskJoobyRun.FirstAsync(w => w.Id == turn.RootRunId)).ResumeDigest!.Length
                .Should().BeLessThan(320);
        }
    }
}