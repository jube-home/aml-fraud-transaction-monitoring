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

using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Service.Exceptions.Query.AskJoobyRunMonitor;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;
using Jube.Dto.Options;
using Jube.Dto.Query.AskJoobyRunMonitor;

namespace Jube.Test.AskJooby.RunMonitor
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyRunMonitorServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private const int Read = 89;
        private const int Control = 90;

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

            await seed.DisposeAsync();
        }

        private Task<AskJoobyRunMonitorService> ServiceAsync(string user)
        {
            var context = fx.GetApplicationDbContext();
            opened.Add(context);

            return AskJoobyRunMonitorService.CreateAsync(context, user, TestLog.NoOp, localizers, audit: TestLog.NoOp);
        }

        private async Task<AskJoobyRunMonitorRowDto> RowAsync(string user, int rootRunId)
        {
            return (await (await ServiceAsync(user)).GetAsync(rootRunId)).Summary;
        }

        private static string Marker(int length, string seedText = "x")
        {
            return string.Concat(Enumerable.Repeat(seedText, length));
        }

        private static string JsonMarker(int length)
        {
            return "\"" + Marker(length - 2, "a") + "\"";
        }

        [Fact]
        public async Task WithoutThePermissionEveryOperationIsForbiddenAndControlImpliesReadAsync()
        {
            var tenant = await seed.TenantAsync();
            var none = await seed.UserAsync(tenant, 65);
            var control = await seed.UserAsync(tenant, Control);
            var root = await seed.RunAsync(tenant, control, "general", "q", AskJoobyRunStatus.Completed,
                DateTime.UtcNow);
            var call = await seed.ToolCallAsync(root, "SearchRag", "{}", "r", DateTime.UtcNow);

            var denied = await ServiceAsync(none);

            await ((Func<Task>)(() => denied.GetAsync(root))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => denied.GetToolCallAsync(root, call))).Should().ThrowAsync<ForbiddenException>();

            var allowed = await ServiceAsync(control);

            var detail = await allowed.GetAsync(root);

            detail.CanControl.Should().BeTrue();
            detail.Summary.RootRunId.Should().Be(root);
        }

        [Fact]
        public Task AnAnonymousCallerIsNotAuthenticatedAsync()
        {
            var act = async () => await ServiceAsync("");

            return act.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task TheRowOfEachTurnCarriesItsStateAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow;

            var live = await seed.RunAsync(tenant, user, "general", "live", AskJoobyRunStatus.Running,
                now.AddHours(-3), lastActivity: now.AddSeconds(-5));
            var abandoned = await seed.RunAsync(tenant, user, "general", "stale", AskJoobyRunStatus.Running,
                now.AddMinutes(-2), lastActivity: now.AddMinutes(-1));
            var completed = await seed.RunAsync(tenant, user, "general", "done", AskJoobyRunStatus.Completed, now,
                stop: 1);
            var wrapped = await seed.RunAsync(tenant, user, "general", "wrapped", AskJoobyRunStatus.Completed, now,
                stop: 4);
            var stopped = await seed.RunAsync(tenant, user, "general", "stopped", AskJoobyRunStatus.Cancelled, now,
                stop: 14);
            var failed = await seed.RunAsync(tenant, user, "general", "failed", AskJoobyRunStatus.Failed, now,
                stop: 13);

            (await StateAsync(live)).Should().Be((int)AskJoobyRunMonitorState.Live);
            (await StateAsync(abandoned)).Should().Be((int)AskJoobyRunMonitorState.Abandoned);
            (await StateAsync(completed)).Should().Be((int)AskJoobyRunMonitorState.Completed);
            (await StateAsync(wrapped)).Should().Be((int)AskJoobyRunMonitorState.WrappedUp);
            (await StateAsync(stopped)).Should().Be((int)AskJoobyRunMonitorState.Stopped);
            (await StateAsync(failed)).Should().Be((int)AskJoobyRunMonitorState.Failed);

            return;

            async Task<int> StateAsync(int rootRunId)
            {
                return (await RowAsync(user, rootRunId)).StateId;
            }
        }

        [Fact]
        public async Task TheRowCarriesAnExcerptOfTheAskAndNeverTheAnswerOrAnyPayloadAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);

            var run = await seed.RunAsync(tenant, user, "general", Marker(450, "ask "), AskJoobyRunStatus.Completed,
                DateTime.UtcNow, result: "CUSTOMER-SECRET-ANSWER");

            await seed.ToolCallAsync(run, "RunSqlQuery", "{\"sql\":\"SELECT 1\"}", "CUSTOMER-SECRET-ROW",
                DateTime.UtcNow);

            var row = await RowAsync(user, run);

            row.Ask.Length.Should().Be(AskJoobyRunMonitorService.AskCharacters);

            var json = JsonSerializer.Serialize(row);

            json.Should().NotContain("CUSTOMER-SECRET");
        }

        [Fact]
        public async Task TokensCostAndCountsAreSummedAcrossTheWholeTreeAndMatchTheRecordedTurnCostAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow;

            var root = await seed.RunAsync(tenant, user, "general", "q", AskJoobyRunStatus.Completed, now);
            var child = await seed.RunAsync(tenant, user, "case-analyst-trend", "t", AskJoobyRunStatus.Completed,
                now.AddSeconds(1), root, 1);
            var grandchild = await seed.RunAsync(tenant, user, "case-analyst-summary-statistics", "s",
                AskJoobyRunStatus.Completed, now.AddSeconds(2), child, 2);

            await seed.ModelCallAsync(root, 1000, 100, 400, now);
            await seed.ModelCallAsync(root, 1500, 50, 900, now.AddSeconds(3));
            await seed.ModelCallAsync(child, 700, 70, 0, now.AddSeconds(1));
            await seed.ModelCallAsync(grandchild, 300, 30, 100, now.AddSeconds(2));
            await seed.ToolCallAsync(child, "RunSqlQuery", "{}", "r", now.AddSeconds(1));
            await seed.ToolCallAsync(grandchild, "RunSqlQuery", "{\"a\":1}", "r", now.AddSeconds(2));
            await seed.CostAsync(root, 0.25);

            var row = await RowAsync(user, root);

            row.InputTokens.Should().Be(3500);
            row.OutputTokens.Should().Be(250);
            row.CachedInputTokens.Should().Be(1400);
            row.Cost.Should().Be(0.25);
            row.Agents.Should().Be(2);
            row.ToolCalls.Should().Be(2);
            row.ModelCalls.Should().Be(4);
        }

        [Fact]
        public async Task AStoppedWithAReasonTurnRaisesTheWrapUpBadgeAndTheRoutingStageIsNamedAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var routing = await seed.RoutingAsync(tenant, null, 2, "general");

            var slow = await seed.RunAsync(tenant, user, "general", "slow", AskJoobyRunStatus.Completed,
                DateTime.UtcNow, stop: 4, routing: routing, stamp: "ab12cd34");

            var row = await RowAsync(user, slow);

            row.Health.Should().Contain("WrapUp");
            row.RoutingStage.Should().Be("Embedding");
            row.StopReason.Should().Be("WallClock");
            row.SettingsStamp.Should().Be("ab12cd34");
        }

        [Fact]
        public async Task TheDetailReturnsTheTreeInOrderWithDepthPerNodeTokensAndStatusAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow;

            var root = await seed.RunAsync(tenant, user, "general", "q", AskJoobyRunStatus.Completed, now);
            var second = await seed.RunAsync(tenant, user, "case-analyst-summary-statistics", "s",
                AskJoobyRunStatus.Failed, now.AddSeconds(5), root, 1);
            var first = await seed.RunAsync(tenant, user, "case-analyst-trend", "t", AskJoobyRunStatus.Completed,
                now.AddSeconds(1), root, 1);
            var deep = await seed.RunAsync(tenant, user, "advanced-analytics-model-inspector", "d",
                AskJoobyRunStatus.Cancelled, now.AddSeconds(2), first, 2);

            await seed.ModelCallAsync(first, 11, 22, 3, now.AddSeconds(1));

            var detail = await (await ServiceAsync(user)).GetAsync(root);

            detail.Nodes.Select(s => s.RunId).Should().Equal(root, first, second, deep);
            detail.Nodes.Select(s => s.Depth).Should().Equal(0, 1, 1, 2);
            detail.Nodes.Select(s => s.StateId).Should().Equal((int)AskJoobyRunStatus.Completed,
                (int)AskJoobyRunStatus.Completed, (int)AskJoobyRunStatus.Failed, (int)AskJoobyRunStatus.Cancelled);
            detail.Nodes.Single(s => s.RunId == first).InputTokens.Should().Be(11);
            detail.Nodes.Single(s => s.RunId == deep).ParentRunId.Should().Be(first);
            detail.ModelCalls.Should().ContainSingle().Which.FinishReason.Should().Be("Stop");
            detail.Summary.Agents.Should().Be(3);
        }

        [Fact]
        public async Task WithoutControlTasksResultsAndToolPayloadsAreCutAndWithControlTheyAreFullAsync()
        {
            var tenant = await seed.TenantAsync();
            var reader = await seed.UserAsync(tenant, Read);
            var controller = await seed.UserAsync(tenant, Control);
            var now = DateTime.UtcNow;

            var root = await seed.RunAsync(tenant, reader, "general", Marker(900, "t"), AskJoobyRunStatus.Completed,
                now, result: Marker(900, "r"));
            var call = await seed.ToolCallAsync(root, "RunSqlQuery", JsonMarker(900), Marker(900, "b"), now);

            var cut = await (await ServiceAsync(reader)).GetAsync(root);
            var full = await (await ServiceAsync(controller)).GetAsync(root);

            cut.CanControl.Should().BeFalse();
            cut.PayloadLimit.Should().Be(AskJoobyRunMonitorService.PayloadCharacters);
            cut.Nodes[0].Task!.Length.Should().Be(AskJoobyRunMonitorService.ExcerptCharacters);
            cut.Nodes[0].Result!.Length.Should().Be(AskJoobyRunMonitorService.ExcerptCharacters);
            cut.Nodes[0].Truncated.Should().BeTrue();
            cut.ToolCalls.Single().Arguments!.Length.Should().Be(AskJoobyRunMonitorService.PayloadCharacters);
            cut.ToolCalls.Single().Result!.Length.Should().Be(AskJoobyRunMonitorService.PayloadCharacters);
            cut.ToolCalls.Single().Truncated.Should().BeTrue();

            full.CanControl.Should().BeTrue();
            full.Nodes[0].Task!.Length.Should().Be(900);
            full.Nodes[0].Truncated.Should().BeFalse();
            full.ToolCalls.Single().Arguments!.Length.Should().Be(900);
            full.ToolCalls.Single().Id.Should().Be(call);
        }

        [Fact]
        public async Task TheFullToolCallNeedsControlAndIsNotFoundForAnotherTenantOrAnotherTurnAsync()
        {
            var a = await seed.TenantAsync();
            var b = await seed.TenantAsync();
            var controlA = await seed.UserAsync(a, Control);
            var controlB = await seed.UserAsync(b, Control);
            var readA = await seed.UserAsync(a, Read);
            var now = DateTime.UtcNow;

            var rootA = await seed.RunAsync(a, controlA, "general", "q", AskJoobyRunStatus.Completed, now);
            var otherRootA = await seed.RunAsync(a, controlA, "general", "q2", AskJoobyRunStatus.Completed, now);
            var rootB = await seed.RunAsync(b, controlB, "general", "q", AskJoobyRunStatus.Completed, now);
            var call = await seed.ToolCallAsync(rootA, "RunSqlQuery", JsonMarker(900), Marker(900, "b"), now);

            var fullCall = await (await ServiceAsync(controlA)).GetToolCallAsync(rootA, call);

            fullCall.Arguments!.Length.Should().Be(900);
            fullCall.Result!.Length.Should().Be(900);
            fullCall.Truncated.Should().BeFalse();

            await ((Func<Task>)(async () => await (await ServiceAsync(readA)).GetToolCallAsync(rootA, call)))
                .Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(async () => await (await ServiceAsync(controlB)).GetToolCallAsync(rootA, call)))
                .Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(async () => await (await ServiceAsync(controlB)).GetToolCallAsync(rootB, call)))
                .Should().ThrowAsync<NotFoundException>("the call belongs to another turn");
            await ((Func<Task>)(async () => await (await ServiceAsync(controlA)).GetToolCallAsync(otherRootA, call)))
                .Should().ThrowAsync<NotFoundException>("the call is not in that turn's tree");
        }

        [Fact]
        public async Task AnotherTenantsTurnAndAChildRunAreBothNotFoundForALandlordTooUntilSwitchedAsync()
        {
            var a = await seed.TenantAsync();
            var b = await seed.TenantAsync();
            var l = await seed.TenantAsync(true);
            var userA = await seed.UserAsync(a, Read);
            var userB = await seed.UserAsync(b, Read);
            var landlord = await seed.UserAsync(l, Read);
            var now = DateTime.UtcNow;

            var rootA = await seed.RunAsync(a, userA, "general", "q", AskJoobyRunStatus.Completed, now);
            var childA = await seed.RunAsync(a, userA, "case-analyst-trend", "t", AskJoobyRunStatus.Completed, now,
                rootA, 1);

            await ((Func<Task>)(async () => await (await ServiceAsync(userB)).GetAsync(rootA)))
                .Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(async () => await (await ServiceAsync(userA)).GetAsync(childA)))
                .Should().ThrowAsync<NotFoundException>("only the top level run of a turn is a turn");
            await ((Func<Task>)(async () => await (await ServiceAsync(userA)).GetAsync(int.MaxValue)))
                .Should().ThrowAsync<NotFoundException>();

            await ((Func<Task>)(async () => await (await ServiceAsync(landlord)).GetAsync(rootA)))
                .Should().ThrowAsync<NotFoundException>();

            await using (var switching = fx.GetDbContext())
            {
                await switching.UserInTenant.Where(w => w.User == landlord)
                    .Set(s => s.TenantRegistryId, a).UpdateAsync();
            }

            (await (await ServiceAsync(landlord)).GetAsync(rootA)).Summary.RootRunId.Should().Be(rootA);
        }

        [Fact]
        public async Task ThePathOfARecordedTurnShowsThePlanTheDelegationsUnderTheirStepsAndWhereItLeftThePlanAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow.AddMinutes(-1);

            var root = await seed.RunAsync(tenant, user, "general", "q", AskJoobyRunStatus.Completed, now, stop: 4);

            const string plan = "{\"steps\":[{\"step\":\"Count\",\"specialist\":\"case-analyst-summary-statistics\"," +
                                "\"check\":\"n\"},{\"step\":\"Trend\",\"specialist\":\"case-analyst-trend\",\"check\":\"t\"}," +
                                "{\"step\":\"Inspect\",\"specialist\":\"advanced-analytics-model-inspector\",\"check\":\"m\"}]}";

            await seed.ToolCallAsync(root, "WritePlan", plan, "Plan recorded", now.AddSeconds(1));
            await seed.ToolCallAsync(root, "SearchRag", "{\"q\":\"x\"}", "hit", now.AddSeconds(2));
            await seed.RunAsync(tenant, user, "case-analyst-summary-statistics", "count open",
                AskJoobyRunStatus.Completed,
                now.AddSeconds(3), root, 1);
            await seed.RunAsync(tenant, user, "case-analyst-trend", "trend", AskJoobyRunStatus.Completed,
                now.AddSeconds(4), root, 1);
            await seed.RunAsync(tenant, user, "stray-specialist", "other", AskJoobyRunStatus.Completed,
                now.AddSeconds(5), root, 1);

            var detail = await (await ServiceAsync(user)).GetAsync(root);

            detail.Path.HasPlan.Should().BeTrue();
            detail.Path.Steps.Select(s => s.StatusId).Should().Equal((int)AskJoobyRunMonitorPathStepStatus.Delegated,
                (int)AskJoobyRunMonitorPathStepStatus.Delegated, (int)AskJoobyRunMonitorPathStepStatus.NoEvidence);
            detail.Path.Marker!.Reason.Should().Be("UnplannedSpecialist");
            detail.Path.Marker.Subject.Should().Be("stray-specialist");
            detail.Path.Marker.Outcome.Should().Be("WallClock");
            detail.Summary.PlanSteps.Should().Be(3);
            detail.Summary.PlanStepsDelegated.Should().Be(2);
            detail.Summary.OffPlan.Should().Be(1);
            detail.Summary.Health.Should().Contain("OffPlan").And.Contain("WrapUp");
            detail.Findings.Select(s => s.Flag).Should().Contain(["OffPlan", "WrapUp"]);
            detail.Nodes.Single(s => s.Agent == "stray-specialist").Alignment.Should().Be("OffPlan");
            detail.Nodes.Single(s => s.Agent == "case-analyst-trend").PlanStepNumber.Should().Be(2);
        }

        [Fact]
        public async Task GuardRejectionsOnTheConversationDuringTheTurnRaiseTheGuardBlockBadgeAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var conversation = await seed.ConversationAsync(tenant, user);
            var now = DateTime.UtcNow.AddMinutes(-1);

            var root = await seed.RunAsync(tenant, user, "general", "q", AskJoobyRunStatus.Completed, now,
                durationMs: 30_000, conversation: conversation);

            for (var i = 0; i < 3; i++)
            {
                await seed.GuardAsync(tenant, conversation, "topic-boundary", now.AddSeconds(5 + i));
            }

            await seed.GuardAsync(tenant, conversation, "topic-boundary", now.AddMinutes(10));

            var detail = await (await ServiceAsync(user)).GetAsync(root);

            detail.GuardRejections.Should().HaveCount(3);
            detail.Summary.Health.Should().Contain("GuardBlock");
        }

        [Fact]
        public async Task ATurnWithNoPlanAndNoDelegationsHasAnEmptyPathAndNoBadgesAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);

            var root = await seed.RunAsync(tenant, user, "general", "q", AskJoobyRunStatus.Completed, DateTime.UtcNow);

            var detail = await (await ServiceAsync(user)).GetAsync(root);

            detail.Path.HasPlan.Should().BeFalse();
            detail.Path.Items.Should().BeEmpty();
            detail.Path.Marker.Should().BeNull();
            detail.Summary.Health.Should().BeEmpty();
        }

        [Fact]
        public async Task AUserStopIsStoppedWithTheStoppedByUserBadgeAndAnAbandonedTurnIsNeverFailedAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow;

            var userStopped = await seed.RunAsync(tenant, user, "general", "stopped by a person",
                AskJoobyRunStatus.Completed, now, stop: 15);

            var abandoned = await seed.RunAsync(tenant, user, "general", "node died", AskJoobyRunStatus.Failed,
                now, stop: 17);

            var stoppedRow = await RowAsync(user, userStopped);
            var abandonedRow = await RowAsync(user, abandoned);

            stoppedRow.StateId.Should().Be((int)AskJoobyRunMonitorState.Stopped);
            stoppedRow.StopReason.Should().Be("UserStopped");
            stoppedRow.Health.Should().Contain("UserStopped");
            abandonedRow.StateId.Should().Be((int)AskJoobyRunMonitorState.Abandoned);
            abandonedRow.StopReason.Should().Be("Abandoned");
        }

        [Fact]
        public async Task GuidanceRaisesTheSteeredBadgeAndTheDetailListsTheEventsInOrderWithoutTheirTextAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow;

            var root = await seed.RunAsync(tenant, user, "general", "steered", AskJoobyRunStatus.Completed, now,
                stop: 1);

            await seed.EventAsync(tenant, root, AskJoobyTurnEventKind.UserSteer,
                "{\"by\":\"admin\",\"characters\":\"12\"}",
                "admin", now.AddSeconds(2));
            await seed.EventAsync(tenant, root, AskJoobyTurnEventKind.UserStop, "{\"outcome\":\"graceful\"}", "admin",
                now.AddSeconds(4));

            var detail = await (await ServiceAsync(user)).GetAsync(root);

            detail.Summary.Health.Should().Contain("Steered").And.Contain("UserStopped");
            detail.Events.Select(s => s.KindId).Should().Equal((int)AskJoobyTurnEventKind.UserSteer,
                (int)AskJoobyTurnEventKind.UserStop);
            detail.Events.Select(s => s.CreatedUser).Should().OnlyContain(c => c == "admin");
            detail.Events[0].Detail.Should().NotContain("restrict");
        }

        [Fact]
        public async Task ATurnIsLiveOnItsHeartbeatNotOnHowLongAgoItStartedAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow;

            var longRunning = await seed.RunAsync(tenant, user, "general", "started yesterday",
                AskJoobyRunStatus.Running, now.AddHours(-30), lastActivity: now.AddSeconds(-3));

            var lapsed = await seed.RunAsync(tenant, user, "general", "no heartbeat", AskJoobyRunStatus.Running,
                now.AddSeconds(-90));

            (await RowAsync(user, longRunning)).StateId.Should().Be((int)AskJoobyRunMonitorState.Live,
                "a turn that has run for a day is live while it heartbeats");
            (await RowAsync(user, lapsed)).StateId.Should().Be((int)AskJoobyRunMonitorState.Abandoned,
                "with no heartbeat the creation date stands in and it is stale");
        }
    }
}