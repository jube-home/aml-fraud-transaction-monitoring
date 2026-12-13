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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Process;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessInstance;
using Jube.Service.Repository.ProcessMap;
using Jube.Service.Repository.ProcessTask;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessTaskInstructionAndOutcomeTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string DisplayName = "Close review with a display name";

        private const string Diagram =
            "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"close-review\">"
            + "<bpmn:userTask id=\"review\"><bpmn:documentation>Ask for it, then &lt;b&gt;choose&lt;/b&gt; one.</bpmn:documentation>"
            + "<bpmn:extensionElements><camunda:properties>"
            + "<camunda:property name=\"jube.outcomes\" value=\"provided:Information provided|escalate:Escalate\"/>"
            + "<camunda:property name=\"jube.outcomeNeedsReason\" value=\"escalate\"/>"
            + "</camunda:properties></bpmn:extensionElements></bpmn:userTask>"
            + "<bpmn:userTask id=\"plain\"><bpmn:documentation>Do the plain thing.</bpmn:documentation></bpmn:userTask>"
            + "<bpmn:userTask id=\"bare\"/></bpmn:process>";

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessTaskClaim.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessTaskCompletion.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.UserNotification.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        private async Task<GovernedDecisionWorld> PreparedAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);

            await using var dbContext = Fixture.GetDbContext();

            await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Set(s => s.Content, Diagram).UpdateAsync();

            await dbContext.ProcessDefinition.Where(w => w.TenantRegistryId == world.Tenant)
                .Set(s => s.Name, DisplayName).UpdateAsync();

            return world;
        }

        private void AddTask(GovernedDecisionWorld world, string id, string key, string role)
        {
            engine.Tasks.Add((new Jube.Process.Abstractions.Models.ProcessTask(id, "Review the request", null, key,
                    "engine-1", new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, DateTimeOffset.UtcNow),
                role));
        }

        private async Task<string> RoleOfAsync(string user)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from u in dbContext.UserRegistry
                join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                where u.Name == user
                select r.Name).FirstAsync();
        }

        private Task<ProcessTaskService> ServiceAsync(string user)
        {
            return ProcessTaskService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper());
        }

        [Fact]
        public async Task AListedTaskCarriesItsInstructionItsOutcomesAndTheDisplayNameOfItsProcessAsync()
        {
            var world = await PreparedAsync();
            var role = await RoleOfAsync(world.Approver);

            AddTask(world, "t-review", "review", role);
            AddTask(world, "t-plain", "plain", role);
            AddTask(world, "t-bare", "bare", role);

            var listed = (await (await ServiceAsync(world.Approver)).ListAsync()).ToDictionary(t => t.TaskId);

            listed.Values.Should().OnlyContain(t => t.DefinitionName == DisplayName);
            listed.Values.Should().OnlyContain(t => t.DefinitionKey == ProcessKey);

            var review = listed["t-review"];

            review.Description.Should().Be("Ask for it, then choose one.");
            review.OffersOutcome.Should().BeTrue();
            review.Outcomes.Select(o => (o.Key, o.Label, o.NeedsReason)).Should().Equal(
                ("provided", "Information provided", false), ("escalate", "Escalate", true));

            listed["t-plain"].Description.Should().Be("Do the plain thing.");
            listed["t-plain"].Outcomes.Should().BeEmpty();
            listed["t-plain"].OffersOutcome.Should().BeTrue("a decision request is pending on the instance");

            listed["t-bare"].Description.Should().BeNull();
            listed["t-bare"].Outcomes.Should().BeEmpty();
        }

        [Fact]
        public async Task ATaskThatDeclaresOutcomesNeedsOneOfThemAndAReasonWhereTheDiagramSaysSoAsync()
        {
            var world = await PreparedAsync();
            var role = await RoleOfAsync(world.Approver);

            AddTask(world, "t-review", "review", role);

            var service = await ServiceAsync(world.Approver);

            (await Record.ExceptionAsync(() => CompleteAsync(null, null))).Should().BeOfType<DtoValidationException>()
                .Which.Message.Should().Contain("provided").And.Contain("escalate");
            (await Record.ExceptionAsync(() => CompleteAsync("approve", null))).Should()
                .BeOfType<DtoValidationException>()
                .Which.Message.Should().Contain("not one this step offers");
            (await Record.ExceptionAsync(() => CompleteAsync("escalate", null))).Should()
                .BeOfType<DtoValidationException>()
                .Which.Message.Should().Contain("needs a reason");
            (await Record.ExceptionAsync(() => CompleteAsync("escalate", "   "))).Should()
                .BeOfType<DtoValidationException>();

            engine.CompletedTasks.Should().BeEmpty("nothing reaches the engine for a refused outcome");

            await using (var dbContext = Fixture.GetDbContext())
            {
                (await dbContext.ProcessTaskCompletion.CountAsync(w => w.TenantRegistryId == world.Tenant))
                    .Should().Be(0, "a refused outcome must leave no half-finished completion behind");
            }

            await CompleteAsync("escalate", "Needs a supervisor");

            var sent = engine.CompletedTasks.Should().ContainSingle().Which;

            sent.TaskId.Should().Be("t-review");
            sent.Variables!["review_outcome"].Raw.Should().Be("escalate");
            sent.Variables["review_reason"].Raw.Should().Be("Needs a supervisor");

            return;

            Task CompleteAsync(string? outcome, string? reason) => service.CompleteAsync("t-review", null,
                _ => throw new InvalidOperationException(), null, outcome, reason);
        }

        [Fact]
        public async Task AnOutcomeThatNeedsNoReasonCompletesWithoutOneAndSendsTheOutcomeVariableAsync()
        {
            var world = await PreparedAsync();
            var role = await RoleOfAsync(world.Approver);

            AddTask(world, "t-review", "review", role);

            await (await ServiceAsync(world.Approver)).CompleteAsync("t-review", null,
                _ => throw new InvalidOperationException(), null, "provided");

            var sent = engine.CompletedTasks.Single();

            sent.Variables!["review_outcome"].Raw.Should().Be("provided");
            sent.Variables.Should().NotContainKey("review_reason");
        }

        [Fact]
        public async Task ATaskThatDeclaresNoOutcomesKeepsTodaysBehaviourWithOrWithoutAnApproveOrRejectAsync()
        {
            var world = await PreparedAsync();
            var role = await RoleOfAsync(world.Approver);

            AddTask(world, "t-plain", "plain", role);
            AddTask(world, "t-bare", "bare", role);

            var service = await ServiceAsync(world.Approver);

            await service.CompleteAsync("t-plain", null, _ => throw new InvalidOperationException(), null,
                "approve");
            await service.CompleteAsync("t-bare", null, _ => throw new InvalidOperationException());

            engine.CompletedTasks.Single(c => c.TaskId == "t-plain").Variables!["plain_outcome"].Raw.Should()
                .Be("approve");
            engine.CompletedTasks.Single(c => c.TaskId == "t-bare").Variables!.Keys.Should()
                .NotContain(k => k.EndsWith("_outcome", StringComparison.Ordinal));
        }

        [Fact]
        public async Task EveryScreenThatNamesAProcessCarriesItsDisplayNameFromOneLookupPerCallAsync()
        {
            var world = await PreparedAsync();

            await using var dbContext = Fixture.GetDbContext();

            var versionId = await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Select(s => s.Id).FirstAsync();

            await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = versionId,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"name:{Guid.NewGuid():N}",
                EngineInstanceId = "engine-name",
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow,
                StateId = 1
            });

            var instances = await ProcessInstanceService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator,
                TestLog.NoOp, localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper());

            var listed = await instances.ListAsync(null, null);

            listed.Should().NotBeEmpty();
            listed.Should().OnlyContain(i => i.DefinitionName == DisplayName);

            (await instances.GetAsync(listed[0].InstanceId)).Instance.DefinitionName.Should().Be(DisplayName);

            (await (await BindingServiceAsync(world.Administrator)).ListAsync()).Should().NotBeEmpty()
                .And.OnlyContain(b => b.DefinitionName == DisplayName);

            var names = await new ProcessDefinitionRepository(dbContext, world.Tenant, "t")
                .GetNamesByDefinitionKeysAsync([ProcessKey, "nobody-has-this-key", string.Empty, ProcessKey]);

            names.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, string>(ProcessKey, DisplayName));

            (await new ProcessDefinitionRepository(dbContext, world.Tenant + 1000000, "t")
                .GetNamesByDefinitionKeysAsync([ProcessKey])).Should().BeEmpty("another tenant's names are never read");
            (await new ProcessDefinitionRepository(dbContext, world.Tenant, "t").GetNamesByDefinitionKeysAsync([]))
                .Should().BeEmpty();
        }

        [Fact]
        public async Task TheProcessMapNamesAProcessByItsDisplayNameAndKeepsTheKeyInTheDetailAsync()
        {
            var world = await PreparedAsync();

            await using var dbContext = Fixture.GetDbContext();

            var modelGuid = await dbContext.EntityAnalysisModel.Where(w => w.Id == world.ModelId)
                .Select(s => s.Guid).FirstAsync();

            var map = await (await ProcessMapService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator,
                TestLog.NoOp, localizers, new NullServiceChangeBus())).GetAsync(modelGuid);

            var node = map.Nodes.Single(n => n.KindId == (int)ProcessMapKind.Process);

            node.Name.Should().Be(DisplayName);
            node.Detail.Should().Be(ProcessKey);
        }

        [Fact]
        public async Task AWaitingNoticeNamesTheStepAndTheProcessByItsDisplayNameAsync()
        {
            var world = await PreparedAsync();
            var role = await RoleOfAsync(world.Approver);

            AddTask(world, "t-plain", "plain", role);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await new ProcessTaskNotifier(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp)
                    .SweepOnceAsync();
            }

            await using var check = Fixture.GetDbContext();

            var notice = await check.UserNotification.Where(w => w.TenantRegistryId == world.Tenant
                                                                 && w.KindId ==
                                                                 (short)NotificationKind.ProcessTaskWaiting
                                                                 && w.RecipientUser == world.Approver)
                .SingleAsync();

            var arguments = Newtonsoft.Json.Linq.JObject.Parse(notice.ArgumentsJson);

            ((string?)arguments["step"]).Should().Be("Review the request");
            ((string?)arguments["process"]).Should().Be(DisplayName);
        }
    }
}