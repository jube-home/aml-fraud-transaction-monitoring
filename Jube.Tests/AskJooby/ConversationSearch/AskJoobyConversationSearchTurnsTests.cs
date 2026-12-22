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
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Exceptions.Query.AskJoobyConversationSearch;
using Jube.Service.Query.AskJoobyConversationSearch;
using Jube.Service.Query.AskJoobyConversationSearch.Models;
using Jube.Test.AskJooby.RunMonitor;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.AskJooby.ConversationSearch
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyConversationSearchTurnsTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int ReadConversations = AskJoobyConversationSearchService.ReadPermission;
        private const int ReadTurns = AskJoobyConversationSearchService.ReadTurnsPermission;
        private const int ControlTurns = AskJoobyConversationSearchService.ControlTurnsPermission;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> conversations = [];
        private readonly List<DbContext> opened = [];
        private readonly RunMonitorSeed seed = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyMessage
                    .Where(w => conversations.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
            }

            await seed.DisposeAsync();
        }

        private Task<AskJoobyConversationSearchService> ServiceAsync(string user)
        {
            var context = fx.GetApplicationDbContext();
            opened.Add(context);

            return AskJoobyConversationSearchService.CreateAsync(context, user, TestLog.NoOp, localizers,
                TestLog.NoOp);
        }

        private async Task<int> ConversationAsync(int tenant, string user, string title)
        {
            var id = await seed.ConversationAsync(tenant, user);
            conversations.Add(id);

            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyConversation.Where(w => w.Id == id).Set(s => s.Title, title).UpdateAsync();

            return id;
        }

        private async Task<int> TurnAsync(int tenant, string user, int conversation, string ask,
            AskJoobyRunStatus status = AskJoobyRunStatus.Completed, byte? stop = 1, string agent = "general",
            DateTime? created = null, DateTime? lastActivity = null, string? stamp = null,
            string? answer = "the answer")
        {
            var run = await seed.RunAsync(tenant, user, agent, ask, status, created ?? DateTime.UtcNow, stop: stop,
                conversation: conversation, stamp: stamp, lastActivity: lastActivity, result: answer);

            await using var dbContext = fx.GetDbContext();
            var messages = new AskJoobyMessageRepository(dbContext);

            await messages.InsertAsync(new AskJoobyMessage
            {
                AskJoobyConversationId = conversation, RoleId = (byte)AskJoobyMessageRole.User, Content = ask
            });

            if (answer is not null)
            {
                await messages.InsertAsync(new AskJoobyMessage
                {
                    AskJoobyConversationId = conversation, RoleId = (byte)AskJoobyMessageRole.Assistant,
                    Content = answer, AskJoobyRunId = run
                });
            }

            return run;
        }

        private async Task GradeAsync(int run, AskJoobyRunHealthFlag flags, TurnHealthLevel level,
            TurnEffortGrade effort)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyRun.Where(w => w.Id == run)
                .Set(s => s.HealthFlags, (int)flags)
                .Set(s => s.HealthLevelId, (byte)level)
                .Set(s => s.HealthEffortId, (byte)effort)
                .Set(s => s.PeakHealthLevelId, (byte)level)
                .Set(s => s.PeakHealthEffortId, (byte)effort)
                .UpdateAsync();
        }

        private static async Task<int[]> IdsAsync(AskJoobyConversationSearchService service,
            AskJoobyConversationSearchFilter filter)
        {
            return [.. (await service.ListAsync(filter)).Rows.Select(s => s.Id)];
        }

        [Fact]
        public async Task AReaderOfRunsWithoutConversationsSeesTheRunsAndNoneOfWhatWasSaidAsync()
        {
            var tenant = await seed.TenantAsync();
            var reader = await seed.UserAsync(tenant, ReadTurns);
            var conversation = await ConversationAsync(tenant, reader, "SECRET-TITLE");
            var run = await TurnAsync(tenant, reader, conversation, "what is the question", answer: "SECRET-ANSWER");

            var service = await ServiceAsync(reader);
            var list = await service.ListAsync(null);

            list.CanReadTurns.Should().BeTrue();
            list.CanReadTranscript.Should().BeFalse();
            list.CanControl.Should().BeFalse();
            list.Rows.Should().ContainSingle().Which.Title.Should().BeNull();

            var detail = await service.GetAsync(conversation);

            detail.CanReadTranscript.Should().BeFalse();
            detail.Entries.Should().BeEmpty();
            detail.Turns.Select(s => s.RootRunId).Should().Equal(run);
            detail.Turns[0].ConversationId.Should().Be(conversation);

            JsonSerializer.Serialize(new { list, detail }).Should().NotContain("SECRET");

            await ((Func<Task>)(() => service.GetTranscriptAsync(conversation))).Should()
                .ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListAsync(new AskJoobyConversationSearchFilter(Text: "question"))))
                .Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task AReaderOfConversationsWithoutRunsSeesWhatWasSaidAndNoRunFactsAsync()
        {
            var tenant = await seed.TenantAsync();
            var reader = await seed.UserAsync(tenant, ReadConversations);
            var conversation = await ConversationAsync(tenant, reader, "a title");
            var run = await TurnAsync(tenant, reader, conversation, "a question", AskJoobyRunStatus.Running,
                null, lastActivity: DateTime.UtcNow);

            await seed.ModelCallAsync(run, 900, 90, 300, DateTime.UtcNow);
            await GradeAsync(run, AskJoobyRunHealthFlag.RetryLoop, TurnHealthLevel.OffTrack, TurnEffortGrade.Extreme);

            var service = await ServiceAsync(reader);
            var list = await service.ListAsync(null);

            list.CanReadTranscript.Should().BeTrue();
            list.CanReadTurns.Should().BeFalse();
            list.LiveCount.Should().Be(0);

            var row = list.Rows.Should().ContainSingle().Subject;

            row.Title.Should().Be("a title");
            row.HealthLevel.Should().BeNull();
            row.HealthEffort.Should().BeNull();
            row.Health.Should().BeEmpty();
            row.LiveTurns.Should().Be(0);
            row.InputTokens.Should().Be(0);

            var detail = await service.GetAsync(conversation);

            detail.Turns.Should().BeEmpty();
            detail.Entries.Should().NotBeEmpty();

            await ((Func<Task>)(() => service.ListAsync(new AskJoobyConversationSearchFilter(
                TurnStateId: (int)AskJoobyRunMonitorState.Live)))).Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task ControlOfRunsOpensThePageAndIsReportedAndNoPermissionAtAllIsForbiddenAsync()
        {
            var tenant = await seed.TenantAsync();
            var controller = await seed.UserAsync(tenant, ControlTurns);
            var nobody = await seed.UserAsync(tenant, 65);
            var conversation = await ConversationAsync(tenant, controller, "t");
            var run = await TurnAsync(tenant, controller, conversation, "q");

            var allowed = await ServiceAsync(controller);

            (await allowed.ListAsync(null)).CanControl.Should().BeTrue();
            (await allowed.GetAsync(conversation)).CanControl.Should().BeTrue();

            var denied = await ServiceAsync(nobody);

            await ((Func<Task>)(() => denied.ListAsync(null))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => denied.GetAsync(conversation))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => denied.GetTurnAsync(run))).Should().ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task EachRunStateFilterFindsTheConversationsWithARunInThatStateAndCountsTheLiveOnesAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, ReadTurns);
            var now = DateTime.UtcNow;

            var live = await OneAsync("live", AskJoobyRunStatus.Running, null, now.AddHours(-3), now.AddSeconds(-5));
            var abandoned = await OneAsync("stale", AskJoobyRunStatus.Running, null, now.AddMinutes(-2),
                now.AddMinutes(-1));
            var completed = await OneAsync("done", AskJoobyRunStatus.Completed, 1);
            var wrapped = await OneAsync("wrapped", AskJoobyRunStatus.Completed, 4);
            var stopped = await OneAsync("stopped", AskJoobyRunStatus.Cancelled, 14);
            var failed = await OneAsync("failed", AskJoobyRunStatus.Failed, 13);

            var service = await ServiceAsync(user);

            (await StateAsync(AskJoobyRunMonitorState.Live)).Should().Equal(live);
            (await StateAsync(AskJoobyRunMonitorState.Abandoned)).Should().Equal(abandoned);
            (await StateAsync(AskJoobyRunMonitorState.Completed)).Should().Equal(completed);
            (await StateAsync(AskJoobyRunMonitorState.WrappedUp)).Should().Equal(wrapped);
            (await StateAsync(AskJoobyRunMonitorState.Stopped)).Should().Equal(stopped);
            (await StateAsync(AskJoobyRunMonitorState.Failed)).Should().Equal(failed);

            var all = await service.ListAsync(null);

            all.LiveCount.Should().Be(1);
            all.Rows.Single(s => s.Id == live).LiveTurns.Should().Be(1);
            all.Rows.Single(s => s.Id == abandoned).LiveTurns.Should().Be(0);

            return;

            async Task<int> OneAsync(string name, AskJoobyRunStatus status, byte? stop, DateTime? created = null,
                DateTime? lastActivity = null)
            {
                var conversation = await ConversationAsync(tenant, user, name);

                await TurnAsync(tenant, user, conversation, name, status, stop, created: created,
                    lastActivity: lastActivity);

                return conversation;
            }

            Task<int[]> StateAsync(AskJoobyRunMonitorState state)
            {
                return IdsAsync(service, new AskJoobyConversationSearchFilter(TurnStateId: (int)state));
            }
        }

        [Fact]
        public async Task StopReasonAgentBadgeLevelAndEffortFiltersEachNarrowToConversationsWithSuchARunAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, ReadTurns);

            var quiet = await ConversationAsync(tenant, user, "quiet");
            var quietRun = await TurnAsync(tenant, user, quiet, "quiet", stop: 1);

            await GradeAsync(quietRun, AskJoobyRunHealthFlag.None, TurnHealthLevel.OnTrack,
                TurnEffortGrade.Proportionate);

            var loud = await ConversationAsync(tenant, user, "loud");
            var first = await TurnAsync(tenant, user, loud, "first", stop: 1);
            var second = await TurnAsync(tenant, user, loud, "second", stop: (byte)TurnStopReason.WallClock,
                agent: "case-analyst-trend");

            await GradeAsync(first, AskJoobyRunHealthFlag.None, TurnHealthLevel.Watching,
                TurnEffortGrade.Proportionate);
            await GradeAsync(second, AskJoobyRunHealthFlag.RetryLoop | AskJoobyRunHealthFlag.WrapUp,
                TurnHealthLevel.OffTrack, TurnEffortGrade.Heavy);

            var service = await ServiceAsync(user);

            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                StopReasonId: (int)TurnStopReason.WallClock))).Should().Equal(loud);
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(Agent: "case-analyst-trend")))
                .Should().Equal(loud);
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                HealthFlagId: (int)AskJoobyRunHealthFlag.RetryLoop))).Should().Equal(loud);
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                HealthFlagId: (int)AskJoobyRunHealthFlag.FanOut))).Should().BeEmpty();
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                HealthLevelId: (int)TurnHealthLevel.Watching))).Should().Equal(loud);
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                HealthEffortId: (int)TurnEffortGrade.Heavy))).Should().Equal(loud);
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                HealthEffortId: (int)TurnEffortGrade.Extreme))).Should().BeEmpty();
            (await IdsAsync(service, new AskJoobyConversationSearchFilter(
                    Agent: "general", StopReasonId: (int)TurnStopReason.WallClock))).Should()
                .BeEmpty("the filters are met by one run, not by two different runs between them");

            var row = (await service.ListAsync(null)).Rows.Single(s => s.Id == loud);

            row.HealthLevel.Should().Be("OffTrack");
            row.HealthEffort.Should().Be("Heavy");
            row.Health.Should().BeEquivalentTo("RetryLoop", "WrapUp");
        }

        [Theory]
        [InlineData("State", 0)]
        [InlineData("State", 99)]
        [InlineData("Stop", 0)]
        [InlineData("Stop", 99)]
        [InlineData("Badge", 0)]
        [InlineData("Badge", 3)]
        [InlineData("Level", 0)]
        [InlineData("Level", 4)]
        [InlineData("Effort", 0)]
        [InlineData("Effort", 4)]
        public async Task ARunFilterValueThatIsNotRecognisedIsRefusedWithoutDatabaseTextAsync(string which, int value)
        {
            var tenant = await seed.TenantAsync();
            var service = await ServiceAsync(await seed.UserAsync(tenant, ReadTurns));

            var filter = which switch
            {
                "State" => new AskJoobyConversationSearchFilter(TurnStateId: value),
                "Stop" => new AskJoobyConversationSearchFilter(StopReasonId: value),
                "Badge" => new AskJoobyConversationSearchFilter(HealthFlagId: value),
                "Level" => new AskJoobyConversationSearchFilter(HealthLevelId: value),
                _ => new AskJoobyConversationSearchFilter(HealthEffortId: value)
            };

            var act = async () => await service.ListAsync(filter);

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Message.Should()
                .NotContainAny("SQL", "Npgsql", "relation");
        }

        [Fact]
        public async Task TheListSumsTheTokensOfEveryRunOfAConversationAcrossItsSpecialistsAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, ReadTurns);
            var now = DateTime.UtcNow;
            var conversation = await ConversationAsync(tenant, user, "tokens");

            var first = await TurnAsync(tenant, user, conversation, "one");
            var child = await seed.RunAsync(tenant, user, "case-analyst-trend", "t", AskJoobyRunStatus.Completed,
                now, first, 1, conversation: conversation);
            var second = await TurnAsync(tenant, user, conversation, "two");

            await seed.ModelCallAsync(first, 1000, 100, 400, now);
            await seed.ModelCallAsync(child, 700, 70, 0, now);
            await seed.ModelCallAsync(second, 300, 30, 100, now);

            var row = (await (await ServiceAsync(user)).ListAsync(null)).Rows.Should().ContainSingle().Subject;

            row.Turns.Should().Be(2);
            row.InputTokens.Should().Be(2000);
            row.OutputTokens.Should().Be(200);
            row.CachedInputTokens.Should().Be(500);
        }

        [Fact]
        public async Task TheRunsOfAConversationComeOldestFirstWithWhereTheTimeWentAndWhatWentWrongAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, ReadTurns);
            var now = DateTime.UtcNow;
            var conversation = await ConversationAsync(tenant, user, "runs");

            var first = await TurnAsync(tenant, user, conversation, "first", created: now.AddMinutes(-5),
                stamp: "aaaa1111");
            var second = await TurnAsync(tenant, user, conversation, "second", created: now.AddMinutes(-3),
                stamp: "aaaa1111");
            var third = await TurnAsync(tenant, user, conversation, "third", created: now.AddMinutes(-1),
                stamp: "bbbb2222");

            await seed.ModelCallAsync(second, 100, 10, 0, now.AddMinutes(-3));
            await seed.ModelCallAsync(second, 100, 10, 0, now.AddMinutes(-3));
            await seed.ToolCallAsync(second, "SearchRag", "{\"q\":\"same\"}", "r", now.AddMinutes(-3), duration: 40);
            await seed.ToolCallAsync(second, "SearchRag", "{\"q\":\"same\"}", "r", now.AddMinutes(-3), duration: 60);
            await seed.ToolCallAsync(second, "RunSqlQuery", "{}", null, now.AddMinutes(-3),
                AskJoobyToolCallStatus.Failed, 900);
            await seed.EventAsync(tenant, second, AskJoobyTurnEventKind.OnTaskVerdict,
                "{\"addresses\":\"Partial\",\"unaddressedSteps\":[2],\"hadPlan\":true}", user, now.AddMinutes(-3));
            await seed.EventAsync(tenant, second, AskJoobyTurnEventKind.UserFlag,
                "{\"messageId\":1,\"label\":\"NotWhatIAsked\"}", user, now.AddMinutes(-2));
            await seed.EventAsync(tenant, third, AskJoobyTurnEventKind.Compacted, "{\"messages\":8,\"kept\":2}", user,
                now.AddMinutes(-1));

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyRun.Where(w => w.Id == third).Set(s => s.ResumeFromRunId, second)
                    .UpdateAsync();
            }

            var turns = (await (await ServiceAsync(user)).GetAsync(conversation)).Turns;

            turns.Select(s => s.RootRunId).Should().Equal(first, second, third);
            turns.Select(s => s.SettingsChanged).Should().Equal(false, false, true);

            turns[1].ModelMs.Should().Be(200);
            turns[1].ToolMs.Should().Be(1000);
            turns[1].FirstChunkMs.Should().Be(20);
            turns[1].SlowestTool.Should().Be("RunSqlQuery");
            turns[1].SlowestToolMs.Should().Be(900);
            turns[1].FailedToolCalls.Should().Be(1);
            turns[1].RepeatedToolCalls.Should().Be(1);
            turns[1].Verdict.Should().Be("Partial");
            turns[1].Flagged.Should().BeTrue();

            turns[0].Verdict.Should().BeNull();
            turns[0].Flagged.Should().BeFalse();
            turns[2].ResumeFromRunId.Should().Be(second);
            turns[2].Compacted.Should().BeTrue();
        }

        [Fact]
        public async Task ARunIsLookedUpToItsConversationOnlyInsideTheTenantAndOnlyAtTheTopLevelAsync()
        {
            var tenant = await seed.TenantAsync();
            var other = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, ReadTurns);
            var stranger = await seed.UserAsync(other, ReadTurns, ControlTurns, ReadConversations);
            var conversation = await ConversationAsync(tenant, user, "lookup");
            var run = await TurnAsync(tenant, user, conversation, "q");
            var child = await seed.RunAsync(tenant, user, "case-analyst-trend", "t", AskJoobyRunStatus.Completed,
                DateTime.UtcNow, run, 1, conversation: conversation);
            var loose = await seed.RunAsync(tenant, user, "general", "no conversation", AskJoobyRunStatus.Completed,
                DateTime.UtcNow);

            var service = await ServiceAsync(user);
            var found = await service.GetTurnAsync(run);

            found.RootRunId.Should().Be(run);
            found.ConversationId.Should().Be(conversation);

            await ((Func<Task>)(() => service.GetTurnAsync(child))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.GetTurnAsync(loose))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.GetTurnAsync(int.MaxValue))).Should().ThrowAsync<NotFoundException>();

            var elsewhere = await ServiceAsync(stranger);

            await ((Func<Task>)(() => elsewhere.GetTurnAsync(run))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => elsewhere.GetAsync(conversation))).Should().ThrowAsync<NotFoundException>();
            (await elsewhere.ListAsync(null)).Rows.Should().BeEmpty();
        }
    }
}