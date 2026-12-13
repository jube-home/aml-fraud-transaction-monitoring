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

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.Data.Poco;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;
using Jube.Dto.Options;
using Jube.Dto.Query.AskJoobyRunMonitor;

namespace Jube.Test.AskJooby.RunMonitor
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyRunMonitorScenarioTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private const string Specialist = "case-analyst-summary-statistics";
        private const string Other = "case-analyst-trend";
        private const string Stable = "case-analyst";

        private readonly List<Data.Context.DbContext> opened = [];
        private readonly TurnScenario scenario = new(fx);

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

            await scenario.DisposeAsync();
        }

        private async Task GrantEverythingAsync(string user)
        {
            await using var dbContext = fx.GetDbContext();

            var roleGuid = await dbContext.UserRegistry.Where(w => w.Name == user)
                .Select(s => s.RoleRegistryGuid).FirstAsync();

            var roleId = await dbContext.RoleRegistry.Where(w => w.Guid == roleGuid).Select(s => s.Id).FirstAsync();
            var held = await dbContext.RoleRegistryPermission.Where(w => w.RoleRegistryId == roleId)
                .Select(s => s.PermissionSpecificationId!.Value).ToListAsync();

            foreach (var permission in (await dbContext.PermissionSpecification.Select(s => s.Id).ToListAsync())
                     .Where(permission => !held.Contains(permission)))
            {
                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = permission, RoleRegistryId = roleId,
                    Active = 1, Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }
        }

        private async Task<AskJoobyRunMonitorRowDto> OnlyRowAsync(string user)
        {
            await using var dbContext = fx.GetDbContext();

            var roots = await dbContext.AskJoobyRun
                .Where(w => w.CreatedUser == user && w.ParentAskJoobyRunId == null).Select(s => s.Id).ToListAsync();

            return (await (await MonitorAsync(user)).GetAsync(roots.Should().ContainSingle().Subject)).Summary;
        }

        private async Task<AskJoobyRunMonitorService> MonitorAsync(string user)
        {
            await using (var dbContext = fx.GetDbContext())
            {
                var roleGuid = await dbContext.UserRegistry.Where(w => w.Name == user)
                    .Select(s => s.RoleRegistryGuid).FirstAsync();

                var roleId = await dbContext.RoleRegistry.Where(w => w.Guid == roleGuid).Select(s => s.Id)
                    .FirstAsync();

                if (!await dbContext.RoleRegistryPermission.AnyAsync(w =>
                        w.RoleRegistryId == roleId &&
                        w.PermissionSpecificationId == AskJoobyRunMonitorService.ReadPermission))
                {
                    await dbContext.InsertAsync(new RoleRegistryPermission
                    {
                        Guid = Guid.NewGuid(), PermissionSpecificationId = AskJoobyRunMonitorService.ReadPermission,
                        RoleRegistryId = roleId, Active = 1, Locked = 0, Deleted = 0, Version = 1,
                        CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
                    });
                }
            }

            var context = fx.GetApplicationDbContext();
            opened.Add(context);

            return await AskJoobyRunMonitorService.CreateAsync(context, user, TestLog.NoOp, localizers,
                audit: TestLog.NoOp);
        }

        private static ScriptStep.ToolCall Plan(params (string Step, string Specialist)[] steps)
        {
            var list = steps.Select(object (s) => new Dictionary<string, object?>
            {
                ["step"] = s.Step, ["specialist"] = s.Specialist, ["check"] = "a result is returned"
            }).ToList();

            return new ScriptStep.ToolCall("WritePlan", new Dictionary<string, object?> { ["steps"] = list });
        }

        private static ScriptStep.ToolCall Spawn(string agent, string task)
        {
            return new ScriptStep.ToolCall("SpawnAgent",
                new Dictionary<string, object?> { ["agentType"] = agent, ["task"] = task });
        }

        [Fact]
        public async Task AScriptedTurnAppearsInTheListWithItsAskStampStateAndCountsAndInTheDetailAsOneNodeAsync()
        {
            var (tenant, user) = await scenario.SeedTenantAsync();

            var client = ScriptedModelClient.FromSteps(ScriptedModelClient.Sql("SELECT 1 AS \"V\""),
                new ScriptStep.Text("The scripted answer."));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>(), tenantId: tenant,
                userName: user);

            var row = await OnlyRowAsync(user);

            row.Ask.Should().Be(TurnScenario.DefaultAsk);
            row.StateId.Should().Be((int)AskJoobyRunMonitorState.Completed);
            row.CreatedUser.Should().Be(user);
            row.SettingsStamp.Should().Be(turn.SettingsStamp).And.NotBeNullOrEmpty();
            row.ToolCalls.Should().BeGreaterThanOrEqualTo(1);
            row.ModelCalls.Should().BeGreaterThanOrEqualTo(2);
            row.Health.Should().BeEmpty();

            var detail = await (await MonitorAsync(user)).GetAsync(row.RootRunId);

            detail.Nodes.Should().ContainSingle();
            detail.Path.HasPlan.Should().BeFalse();
            detail.Path.Items.Should().Contain(i =>
                i.KindId == (int)AskJoobyRunMonitorPathItemKind.ToolCall && i.Name == "RunSqlQuery");
        }

        [Fact]
        public async Task ATurnWrappedUpAtTheCallLimitShowsAsWrappedUpWithItsStopReasonAndBadgeAsync()
        {
            var (tenant, user) = await scenario.SeedTenantAsync();

            var client = new ScriptedModelClient((index, _) =>
                ScriptedModelClient.Sql($"SELECT {index} AS \"V\""));

            await scenario.RunAsync(client, new Dictionary<string, string> { ["AskJoobyMaxModelCallsPerTurn"] = "4" },
                tenantId: tenant, userName: user);

            var row = await OnlyRowAsync(user);

            row.StateId.Should().Be((int)AskJoobyRunMonitorState.WrappedUp);
            row.StopReasonId.Should().Be((byte)TurnStopReason.IterationCap);
            row.StopReason.Should().Be("IterationCap");
            row.Health.Should().Contain("WrapUp");
        }

        [Fact]
        public async Task APlannedTurnShowsItsPlanItsDelegationAndTheStepItServedAsync()
        {
            var (tenant, user) = await scenario.SeedTenantAsync();

            var client = new ScriptedModelClient((index, _) => index switch
            {
                1 => Plan(("Count the cases", Specialist), ("Look at the trend", Other)),
                2 => Spawn(Stable, "Count the open cases."),
                3 => new ScriptStep.Text("There are no open cases."),
                _ => new ScriptStep.Text("Here is what the specialist found.")
            });

            await GrantEverythingAsync(user);

            await scenario.RunAsync(client, new Dictionary<string, string>(), tenantId: tenant, userName: user);

            var monitor = await MonitorAsync(user);
            var row = await OnlyRowAsync(user);
            var detail = await monitor.GetAsync(row.RootRunId);

            detail.Path.HasPlan.Should()
                .BeTrue(string.Join(", ", detail.ToolCalls.Select(s => $"{s.Tool}:{s.StatusId}")));
            detail.Path.Steps.Should().HaveCount(2);
            detail.Path.Items.Should().Contain(i => i.KindId == (int)AskJoobyRunMonitorPathItemKind.Plan);

            var delegation = detail.Path.Items.Should().ContainSingle(
                s => s.KindId == (int)AskJoobyRunMonitorPathItemKind.Delegation,
                string.Join(" | ", detail.ToolCalls.Select(s => $"{s.Tool}:{s.StatusId}:{s.Result}"))).Subject;

            delegation.Name.Should().Be(Stable);
            delegation.Alignment.Should().Be("OnPlan");
            delegation.PlanStepNumber.Should().Be(1);
            detail.Path.StepStatusFromEvents.Should().BeTrue("the plan was recorded as it ran");
            detail.Path.Steps[0].StatusId.Should().Be((int)AskJoobyRunMonitorPathStepStatus.Returned,
                "the specialist reported and the scripted model never checked the step");
            detail.Path.Steps[0].Delegations.Should().BeGreaterThan(0);
            detail.Path.Steps[1].StatusId.Should().Be((int)AskJoobyRunMonitorPathStepStatus.Pending);
            detail.Nodes.Should().HaveCount(2);
            row.Agents.Should().Be(1);
        }
    }
}