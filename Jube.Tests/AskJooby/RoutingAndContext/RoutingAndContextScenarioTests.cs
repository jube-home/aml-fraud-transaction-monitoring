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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Security;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.RoutingAndContext
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class RoutingAndContextScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Routing = "You are routing a task";
        private const string SummaryMarker = "Summarise the conversation below";
        private const string VariablesAsk = "Explain which variables drive the fraud classifier";
        private const string ShortReply = "yes, do that";
        private const string CasesAsk = "Pull the cases from last week";

        private const string NewSubjectAsk =
            "Describe the retention schedule that applies to archived payment hold elements for the compliance team";

        private const string LastAsk = "Where are we, and carry on with the model 14 search over 500 GBP";

        private const string WellFormed =
            "## Current goal\nFind the best classifier for model 14.\n\n"
            + "## Constraints and user instructions\nOnly transactions over 500 GBP.\n\n"
            + "## Established facts\nDataset 9 is confirmed.\n\n"
            + "## Tried and failed\nThe first search ran out of rows.\n\n"
            + "## Open threads and next step\nRerun with a lower floor.";

        private static readonly IReadOnlyDictionary<string, string> noEnvironment =
            FrozenDictionary<string, string>.Empty;

        private static readonly string[] permissionAgents = ["model-risk", "case-analyst"];

        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private static int RoutingCalls(ScriptedModelClient client)
        {
            return client.UtilityPrompts.Count(c => c.Contains(Routing, StringComparison.Ordinal));
        }

        private static ScriptedModelClient Replying(string reply)
        {
            return new ScriptedModelClient((_, _) => new ScriptStep.Text(reply));
        }

        private async Task<(int Tenant, string User)> DomainUserAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();

            var permissions = permissionAgents
                .SelectMany(a => AgentDefinitions.All[a].RequiredPermissions)
                .Append(AskJoobyPermissions.Access).Distinct().ToArray();

            var user = await scenario.SeedUserAsync(tenant, permissions);

            return (tenant, user);
        }

        private async Task<List<AskJoobyRouting>> RoutingsAsync(int conversationId)
        {
            await using var db = fx.GetDbContext();

            return await db.AskJoobyRouting.Where(w => w.AskJoobyConversationId == conversationId)
                .OrderBy(o => o.Id).ToListAsync();
        }

        private async Task<List<AskJoobyTurnEvent>> EventsAsync(int rootRunId, AskJoobyTurnEventKind kind)
        {
            await using var db = fx.GetDbContext();

            return await db.AskJoobyTurnEvent
                .Where(w => w.AskJoobyRunId == rootRunId && w.KindId == (short)kind).ToListAsync();
        }

        [Fact]
        public async Task R1AFollowUpStaysWithTheLastAgentWithNoModelCallAndAClearChangeOfSubjectStillMovesAsync()
        {
            var (tenant, user) = await DomainUserAsync();

            var embedder = new ScriptedEmbeddingGenerator()
                .Toward(VariablesAsk, "model-risk", 0.92)
                .Toward(ShortReply, "model-risk", 0.15)
                .Toward(CasesAsk, "case-analyst", 0.93)
                .Toward(NewSubjectAsk, "case-analyst", 0.5);

            var cache = new ExemplarEmbeddingCache();
            var client = Replying("Done.");

            var first = await scenario.RunAsync(client, noEnvironment, VariablesAsk, tenant, user,
                embedder: embedder, exemplarCache: cache);

            var conversation = first.ConversationId!.Value;

            await scenario.RunAsync(client, noEnvironment, ShortReply, tenant, user, embedder: embedder,
                existingConversationId: conversation, exemplarCache: cache);

            var routingCallsAfterFollowUp = RoutingCalls(client);

            await scenario.RunAsync(client, noEnvironment, CasesAsk, tenant, user, embedder: embedder,
                existingConversationId: conversation, exemplarCache: cache);

            await scenario.RunAsync(client, noEnvironment, NewSubjectAsk, tenant, user, embedder: embedder,
                existingConversationId: conversation, exemplarCache: cache);

            var routings = await RoutingsAsync(conversation);

            routings.Select(r => (r.AgentType, Stage: (AgentRoutingStage)r.Stage!.Value)).Should().Equal(
                ("model-risk", AgentRoutingStage.Embedding),
                ("model-risk", AgentRoutingStage.Conversation),
                ("case-analyst", AgentRoutingStage.Embedding),
                ("general", AgentRoutingStage.Default));

            routingCallsAfterFollowUp.Should().Be(0,
                "the follow up was settled by the conversation stage so no model was asked to route it");

            RoutingCalls(client).Should().Be(1,
                "only the long message about a new subject, with no clear owner, reached the model stage");
        }

        [Fact]
        public async Task R1TheFollowUpIsRecordedWithTheStageAndTheLastAgentsScoreAsync()
        {
            var (tenant, user) = await DomainUserAsync();

            var embedder = new ScriptedEmbeddingGenerator()
                .Toward(VariablesAsk, "model-risk", 0.92).Toward(ShortReply, "model-risk", 0.15);

            var cache = new ExemplarEmbeddingCache();
            var client = Replying("Done.");

            var first = await scenario.RunAsync(client, noEnvironment, VariablesAsk, tenant, user,
                embedder: embedder, exemplarCache: cache);

            await scenario.RunAsync(client, noEnvironment, ShortReply, tenant, user, embedder: embedder,
                existingConversationId: first.ConversationId, exemplarCache: cache);

            var second = (await RoutingsAsync(first.ConversationId!.Value))[1];

            second.Stage.Should().Be((int)AgentRoutingStage.Conversation);
            second.Score.Should().BeApproximately(0.15, 0.001);
        }

        [Fact]
        public async Task R1WithStickyRoutingTurnedOffTheSameFollowUpGoesToTheModelAsync()
        {
            var (tenant, user) = await DomainUserAsync();

            var embedder = new ScriptedEmbeddingGenerator()
                .Toward(VariablesAsk, "model-risk", 0.92).Toward(ShortReply, "model-risk", 0.15);

            var cache = new ExemplarEmbeddingCache();
            var client = Replying("Done.");
            var off = new Dictionary<string, string> { ["AskJoobyStickyRouting"] = "False" };

            var first = await scenario.RunAsync(client, off, VariablesAsk, tenant, user, embedder: embedder,
                exemplarCache: cache);

            await scenario.RunAsync(client, off, ShortReply, tenant, user, embedder: embedder,
                existingConversationId: first.ConversationId, exemplarCache: cache);

            var routings = await RoutingsAsync(first.ConversationId!.Value);

            routings[1].Stage.Should().NotBe((int)AgentRoutingStage.Conversation);
            RoutingCalls(client).Should().Be(1);
        }

        [Fact]
        public async Task R2TheModelStageSeesTheFirstThreeHundredCharactersOfTheLastReplyAndTheLastAgentAsync()
        {
            var (tenant, user) = await DomainUserAsync();

            var reply = "REPLY-HEAD " + new string('b', 400) + " REPLY-TAIL";
            const string follow = "Please carry on with the analysis you described";

            var embedder = new ScriptedEmbeddingGenerator()
                .Toward(VariablesAsk, "model-risk", 0.92).Toward(follow, "model-risk", 0.1);

            var cache = new ExemplarEmbeddingCache();
            var client = Replying(reply);
            var off = new Dictionary<string, string> { ["AskJoobyStickyRouting"] = "False" };

            var first = await scenario.RunAsync(client, off, VariablesAsk, tenant, user, embedder: embedder,
                exemplarCache: cache);

            await scenario.RunAsync(client, off, follow, tenant, user, embedder: embedder,
                existingConversationId: first.ConversationId, exemplarCache: cache);

            var prompt = client.UtilityPrompts.Single(c => c.Contains(Routing, StringComparison.Ordinal));

            prompt.Should().Contain("handled by model-risk");
            prompt.Should().Contain("REPLY-HEAD " + new string('b', 100));
            prompt.Should().NotContain("REPLY-TAIL");
            prompt.Should().Contain(follow);
        }

        private async Task<(int Conversation, int Tenant, string User)> LongConversationAsync(int messages)
        {
            var (tenant, user) = await DomainUserAsync();
            var conversation = await scenario.SeedConversationAsync(tenant, user);

            await using var db = fx.GetDbContext();
            var repository = new AskJoobyMessageRepository(db);

            for (var i = 1; i <= messages; i++)
            {
                await repository.InsertAsync(new AskJoobyMessage
                {
                    AskJoobyConversationId = conversation,
                    RoleId = i % 2 == 1 ? (byte)AskJoobyMessageRole.User : (byte)AskJoobyMessageRole.Assistant,
                    Content = i % 2 == 1 ? $"Seeded ask number {i}" : $"Seeded reply number {i}"
                });
            }

            return (conversation, tenant, user);
        }

        private async Task<List<AskJoobyMessage>> MessagesAsync(int conversation)
        {
            await using var db = fx.GetDbContext();

            return await new AskJoobyMessageRepository(db).ListMessagesByConversationAsync(conversation);
        }

        private async Task<bool> CompactedAsync(int conversation)
        {
            await using var db = fx.GetDbContext();

            return await db.AskJoobyCompaction.AnyAsync(a => a.AskJoobyConversationId == conversation);
        }

        [Fact]
        public async Task C1AfterCompactionTheWindowIsTheSummaryPlusTheLastSixMessagesAndTheSummaryHasTheHeadingsAsync()
        {
            var (conversation, tenant, user) = await LongConversationAsync(70);
            var client = Replying("Done.").WhenUtilitySaw(SummaryMarker, WellFormed);

            var turn = await scenario.RunAsync(client, noEnvironment, LastAsk, tenant, user,
                embedder: new ScriptedEmbeddingGenerator(), existingConversationId: conversation);

            (await TransientStep.HoldsAsync(() => CompactedAsync(conversation), TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var all = await MessagesAsync(conversation);
            var window = ConversationWindow.Select(all);
            var live = all.Where(m => m.IsCompact != true).OrderBy(m => m.Id).ToList();

            window.Should().HaveCount(7);
            window[0].IsCompact.Should().BeTrue();
            window.Skip(1).Select(m => m.Id).Should().Equal(live.TakeLast(6).Select(m => m.Id));

            foreach (var heading in CompactionSummary.Headings)
            {
                window[0].Content.Should().Contain("## " + heading);
            }

            window[0].Content.Should().Contain("Dataset 9 is confirmed.");
            window[0].Content.Should().EndWith("## Last user ask (verbatim)\n" + LastAsk);

            (await TransientStep.HoldsAsync(async () =>
                    (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.Compacted)).Count > 0,
                TimeSpan.FromSeconds(30))).Should().BeTrue();

            var compacted = await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.Compacted);

            compacted.Should().ContainSingle().Which.DetailJson.Should().Contain("\"kept\":6");
        }

        [Fact]
        public async Task C1AFailingSummariserLeavesTheWindowUnchangedAndRecordsAnEventAsync()
        {
            var (conversation, tenant, user) = await LongConversationAsync(70);
            var client = Replying("Done.").FailUtilityWhenSaw(SummaryMarker);

            var turn = await scenario.RunAsync(client, noEnvironment, LastAsk, tenant, user,
                embedder: new ScriptedEmbeddingGenerator(), existingConversationId: conversation);

            (await TransientStep.HoldsAsync(async () =>
                    (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.CompactionFailed)).Count > 0,
                TimeSpan.FromSeconds(30))).Should().BeTrue();

            var failed = (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.CompactionFailed)).Single();

            failed.DetailJson.Should().Contain("\"reason\":\"Error\"").And.Contain("\"messages\":");
            failed.DetailJson.Should().NotContain("Scripted utility failure");

            var all = await MessagesAsync(conversation);

            all.Should().NotContain(m => m.IsCompact == true);
            ConversationWindow.Select(all).Should().HaveCount(all.Count);
            (await CompactedAsync(conversation)).Should().BeFalse();
        }

        [Fact]
        public async Task C1ASummariserThatNeverAnswersTimesOutAndRecordsATimeoutEventAsync()
        {
            var (conversation, tenant, user) = await LongConversationAsync(70);
            var client = Replying("Done.").HangUtilityWhenSaw(SummaryMarker);

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyCompactionTimeoutSeconds"] = "1" }, LastAsk, tenant, user,
                embedder: new ScriptedEmbeddingGenerator(), existingConversationId: conversation);

            (await TransientStep.HoldsAsync(async () =>
                    (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.CompactionFailed)).Count > 0,
                TimeSpan.FromSeconds(30))).Should().BeTrue();

            (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.CompactionFailed)).Single()
                .DetailJson.Should().Contain("\"reason\":\"Timeout\"").And.Contain("\"timeoutSeconds\":1");

            (await CompactedAsync(conversation)).Should().BeFalse();
        }

        [Fact]
        public async Task C1AnEmptySummaryIsAFailureEventAndNotASilentSkipAsync()
        {
            var (conversation, tenant, user) = await LongConversationAsync(70);
            var client = Replying("Done.").WhenUtilitySaw(SummaryMarker, "   ");

            var turn = await scenario.RunAsync(client, noEnvironment, LastAsk, tenant, user,
                embedder: new ScriptedEmbeddingGenerator(), existingConversationId: conversation);

            (await TransientStep.HoldsAsync(async () =>
                    (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.CompactionFailed)).Count > 0,
                TimeSpan.FromSeconds(30))).Should().BeTrue();

            (await EventsAsync(turn.RootRunId!.Value, AskJoobyTurnEventKind.CompactionFailed)).Single()
                .DetailJson.Should().Contain("EmptySummary");

            (await CompactedAsync(conversation)).Should().BeFalse();
        }

        [Fact]
        public async Task C1WithTheStructuredSummaryOffTheModelsProseIsStoredAsWrittenAsync()
        {
            var (conversation, tenant, user) = await LongConversationAsync(70);
            var client = Replying("Done.").WhenUtilitySaw(SummaryMarker, "unused").WhenUtilitySaw("plain prose",
                "A single plain paragraph.");

            await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyStructuredSummary"] = "False" }, LastAsk, tenant, user,
                embedder: new ScriptedEmbeddingGenerator(), existingConversationId: conversation);

            (await TransientStep.HoldsAsync(() => CompactedAsync(conversation), TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var window = ConversationWindow.Select(await MessagesAsync(conversation));

            window[0].Content.Should().Be("A single plain paragraph.");
            window.Should().HaveCount(7);
        }

        [Fact]
        public async Task C1TheNumberOfMessagesKeptWordForWordFollowsTheSettingAsync()
        {
            var (conversation, tenant, user) = await LongConversationAsync(70);
            var client = Replying("Done.").WhenUtilitySaw(SummaryMarker, WellFormed);

            await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyCompactionKeepVerbatimMessages"] = "10" }, LastAsk, tenant,
                user, embedder: new ScriptedEmbeddingGenerator(), existingConversationId: conversation);

            (await TransientStep.HoldsAsync(() => CompactedAsync(conversation), TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            ConversationWindow.Select(await MessagesAsync(conversation)).Should().HaveCount(11);
        }
    }
}