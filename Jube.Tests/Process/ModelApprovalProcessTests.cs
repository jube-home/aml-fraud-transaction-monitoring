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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Process;
using Jube.Service.Process.Library;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessTask;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ConflictException = Jube.Service.Exceptions.Repository.ProcessDefinition.ConflictException;
using ForbiddenException = Jube.Service.Exceptions.Repository.ProcessDefinition.ForbiddenException;
using ValidationException = Jube.Service.Exceptions.Repository.ProcessDefinition.ValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelApprovalProcessTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const EntityApprovalKind Kind = EntityApprovalKind.EntityAnalysisModelRequestXPath;
        private readonly List<int> xpathIds = [];

        public override async Task DisposeAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                var kind = (int)Kind;

                await dbContext.EntityApproval.Where(w => w.EntityApprovalKindId == kind
                                                          && xpathIds.Contains(w.EntityId ?? 0)).DeleteAsync();
                await dbContext.EntityAnalysisModelRequestXpath.Where(w => xpathIds.Contains(w.Id)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public async Task AModelBindingNeedsAnApprovalStepAndOnlyAnApprovalCanRefuseTheButtonsAsync()
        {
            var world = await SeedAsync(bind: false);
            var modelGuid = await ModelGuidAsync(world);
            var service = await BindingServiceAsync(world.Administrator);
            var model = (int)ProcessBindingEntityKind.Model;

            ProcessBindingDto Dto(string key = ProcessKey, int decision = 9, bool outside = true, int? hours = null) =>
                new()
                {
                    EntityKind = model,
                    EntityGuid = modelGuid,
                    DefinitionKey = key,
                    Decision = decision,
                    Mode = 2,
                    AllowOutside = outside,
                    ExpireAfterHours = hours,
                    Enabled = true
                };

            (await Record.ExceptionAsync(() => service.SaveAsync(Dto())))
                .Should().BeOfType<ValidationException>("the seeded test process has no approval step");

            await SeedProcessAsync(world.Tenant, "approve-model", [ProcessTopicCatalogue.ApprovalApprove]);

            (await service.SaveAsync(Dto("approve-model", outside: false))).AllowOutside.Should().BeFalse();
            (await Record.ExceptionAsync(() => service.SaveAsync(Dto("approve-model", 1))))
                .Should().BeOfType<ValidationException>("a model takes only decision 9");
            (await Record.ExceptionAsync(() => service.SaveAsync(Dto("approve-model", hours: 5))))
                .Should().BeOfType<ValidationException>("an approval does not expire");

            (await Record.ExceptionAsync(() => service.SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)ProcessBindingEntityKind.Workflow,
                EntityGuid = world.WorkflowGuid,
                DefinitionKey = ProcessKey,
                Decision = 1,
                Mode = 2,
                AllowOutside = false
            }))).Should().BeOfType<ValidationException>("only an approval can refuse the buttons");
        }

        [Fact]
        public async Task AChangeIsSentToTheModelsApprovalProcessOnceAndOnlyWhenItIsCurrentAndBoundAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            var starter = await ApprovalProcessService.CreateAsync(Track(fx.GetApplicationDbContext()), world.Approver,
                TestLog.NoOp, 1);

            (await Record.ExceptionAsync(() => starter.StartAsync(Kind, id, 1)))
                .Should().BeOfType<ConflictException>("no approval process is switched on for the model");

            await BindModelAsync(world, outside: false);

            (await Record.ExceptionAsync(() => starter.StartAsync(Kind, id, 7)))
                .Should().BeOfType<ConflictException>("version 7 is not the current version");

            var none = await ApprovalProcessService.CreateAsync(Track(fx.GetApplicationDbContext()), world.NoPermission,
                TestLog.NoOp, 1);

            (await Record.ExceptionAsync(() => none.StartAsync(Kind, id, 1))).Should().BeOfType<ForbiddenException>();

            var started = await starter.StartAsync(Kind, id, 1);

            started.AlreadyStarted.Should().BeFalse();
            started.DefinitionKey.Should().Be("approve-model");

            (await starter.StartAsync(Kind, id, 1)).AlreadyStarted.Should().BeTrue("one process per version");

            var start = engine.Starts.Should().ContainSingle().Subject;

            start.BusinessKey.Should().Be($"approval:{(int)Kind}:{id}:1");
            start.Variables["entityId"].Raw.Should().Be(id.ToString());
            start.Variables["maker"].Raw.Should().Be(world.Requester);
            start.Variables["requester"].Raw.Should().Be(world.Approver);
        }

        [Fact]
        public async Task WhileAProcessTakesTheApprovalsTheButtonsAreRefusedUnlessTheBindingLeavesThemOnAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            await BindModelAsync(world, outside: false);

            var approver = await EntityApprovalService.CreateAsync(Track(fx.GetApplicationDbContext()), world.Approver,
                TestLog.NoOp, 1);

            (await Record.ExceptionAsync(() => approver.ApproveAsync(Kind, id, 1)))
                .Should().BeOfType<ApprovalRefusedException>().Which.Reasons.Single().Should().Contain("approve-model");
            (await Record.ExceptionAsync(() => approver.RejectAsync(Kind, id, 1, "no")))
                .Should().BeOfType<ApprovalRefusedException>();

            await SetBindingAsync(world, enabled: true, outside: true);

            (await approver.ApproveAsync(Kind, id, 1)).Should().NotBeNull("the buttons stay usable beside the process");
        }

        [Fact]
        public async Task TheApproveStepRecordsEachReviewersApprovalThroughTheOrdinaryServiceAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            await BindModelAsync(world, outside: false);
            await StartAsync(world, id);

            await CompleteApprovalTaskAsync(world, world.Approver);

            var outcome = await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove);

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);

            await using var dbContext = fx.GetDbContext();

            var kind = (int)Kind;
            var rows = await dbContext.EntityApproval.Where(w => w.EntityApprovalKindId == kind && w.EntityId == id)
                .ToListAsync();

            rows.Should().ContainSingle().Which.CreatedUser.Should().Be(world.Approver);

            (await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove)).Kind.Should().Be(
                StepOutcomeKind.Completed, "a redelivered step finds the approval already recorded");
        }

        [Fact]
        public async Task TheApproveStepRefusesTheMakerSomeoneWithoutThePermissionAndTooFewReviewersAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            await BindModelAsync(world, outside: false, required: 2);
            await StartAsync(world, id);

            (await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove)).Code
                .Should().Be(ProcessErrorCodes.DecisionNotApproved, "nobody has reviewed it");

            await CompleteApprovalTaskAsync(world, world.Requester);
            await CompleteApprovalTaskAsync(world, world.NoPermission);

            (await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove)).Code
                .Should().Be(ProcessErrorCodes.DecisionNotApproved, "the maker and someone without permission 44 do not count");

            await CompleteApprovalTaskAsync(world, world.Approver);

            (await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove)).Code
                .Should().Be(ProcessErrorCodes.DecisionNotApproved, "the binding asks for two reviewers and one qualifies");

            await using var dbContext = fx.GetDbContext();

            (await dbContext.EntityApproval.CountAsync(w => w.EntityId == id
                                                            && w.EntityApprovalKindId == (int)Kind)).Should().Be(0);
        }

        [Fact]
        public async Task AChangeEditedWhileItWaitedIsStaleAndTheRejectStepRecordsTheReviewersReasonAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            await BindModelAsync(world, outside: false);
            await StartAsync(world, id);
            await CompleteApprovalTaskAsync(world, world.Approver);

            var rejected = await RunAsync(world, id, ProcessTopicCatalogue.ApprovalReject, new Dictionary<string, ProcessVariable>
            {
                ["review_reason"] = ProcessVariable.Text("Wrong path")
            });

            rejected.Kind.Should().Be(StepOutcomeKind.Completed);

            await using (var dbContext = fx.GetDbContext())
            {
                var row = await dbContext.EntityApproval.SingleAsync(w => w.EntityId == id
                                                                          && w.EntityApprovalKindId == (int)Kind);

                row.StateId.Should().Be((int)EntityApprovalState.Rejected);
                row.Note.Should().Be("Wrong path");
                row.CreatedUser.Should().Be(world.Approver);

                await dbContext.EntityAnalysisModelRequestXpath.Where(w => w.Id == id)
                    .Set(s => s.Version, 2).UpdateAsync();
            }

            (await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove)).Code
                .Should().Be(ProcessErrorCodes.DecisionStale, "the change moved on to version 2");
        }

        [Fact]
        public async Task AStepCannotActOnAChangeThatBelongsToAnotherProcessAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            await BindModelAsync(world, outside: false);
            await StartAsync(world, id);
            await CompleteApprovalTaskAsync(world, world.Approver);

            (await RunAsync(world, id, ProcessTopicCatalogue.ApprovalApprove, null, "engine-of-another-process")).Code
                .Should().Be(ProcessErrorCodes.StepRefused);
        }

        [Fact]
        public async Task AnApprovalTaskOffersAnOutcomeAndNamesTheChangeAsync()
        {
            var world = await SeedAsync(bind: false);
            var id = await AddXPathAsync(world);

            await BindModelAsync(world, outside: false);
            await StartAsync(world, id);

            await using var dbContext = fx.GetDbContext();

            var role = await (from u in dbContext.UserRegistry
                              join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                              where u.Name == world.Approver
                              select r.Name).FirstAsync();

            engine.Tasks.Add((new Jube.Process.Abstractions.Models.ProcessTask("approve-1", "Review the change", null,
                "review", "engine-1", new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null,
                DateTimeOffset.UtcNow), role));

            var listed = (await (await ProcessTaskService.CreateAsync(Track(fx.GetApplicationDbContext()), world.Approver,
                TestLog.NoOp, new NullServiceChangeBus(), engine, new ProcessTenantMapper())).ListAsync())
                .Should().ContainSingle().Subject;

            listed.OffersOutcome.Should().BeTrue();
            listed.Subject.Should().Contain("version 1").And.Contain("approve-model-change");
        }

        private async Task<Guid> ModelGuidAsync(World world)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.EntityAnalysisModel.Where(w => w.Id == world.ModelId).Select(s => s.Guid)
                .FirstAsync();
        }

        private async Task<int> AddXPathAsync(World world)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = world.ModelId,
                Name = "approve-model-change",
                DataTypeId = 1,
                XPath = "$.x",
                Active = 1,
                Locked = 0,
                Version = 1,
                CreatedUser = world.Requester,
                CreatedDate = DateTime.UtcNow,
                Deleted = 0
            });

            xpathIds.Add(id);

            return id;
        }

        private async Task BindModelAsync(World world, bool outside, int required = 1)
        {
            await SeedProcessAsync(world.Tenant, "approve-model", [ProcessTopicCatalogue.ApprovalApprove]);

            await (await BindingServiceAsync(world.Administrator)).SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)ProcessBindingEntityKind.Model,
                EntityGuid = await ModelGuidAsync(world),
                DefinitionKey = "approve-model",
                Decision = 9,
                Mode = 2,
                AllowOutside = outside,
                Enabled = true,
                RequiredApprovers = required
            });
        }

        private async Task SetBindingAsync(World world, bool enabled, bool outside)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.ProcessBinding.Where(w => w.TenantRegistryId == world.Tenant)
                .Set(s => s.Enabled, enabled).Set(s => s.AllowOutside, outside).UpdateAsync();
        }

        private async Task StartAsync(World world, int id)
        {
            await (await ApprovalProcessService.CreateAsync(Track(fx.GetApplicationDbContext()), world.Approver, TestLog.NoOp, 1))
                .StartAsync(Kind, id, 1);
        }

        private async Task CompleteApprovalTaskAsync(World world, string user)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new Jube.Data.Poco.ProcessTaskCompletion
            {
                TenantRegistryId = world.Tenant,
                EngineTaskId = $"task-{Guid.NewGuid():N}",
                ProcessInstanceId = "engine-1",
                CompletedUser = user,
                StartedDate = DateTime.UtcNow
            });
        }

        private async Task<StepOutcome> RunAsync(World world, int id, string topic,
            IReadOnlyDictionary<string, ProcessVariable>? extra = null, string? engineInstance = null)
        {
            var variables = new Dictionary<string, ProcessVariable>
            {
                ["approvalKind"] = ProcessVariable.Integer((int)Kind),
                ["entityId"] = ProcessVariable.Integer(id),
                ["version"] = ProcessVariable.Integer(1),
                ["maker"] = ProcessVariable.Text(world.Requester),
                ["requiredApprovers"] = ProcessVariable.Integer(await RequiredAsync(world))
            };

            foreach (var (name, value) in extra ?? new Dictionary<string, ProcessVariable>())
            {
                variables[name] = value;
            }

            var task = new ExternalTask("t", topic, "w", "A", "ai", "ex", engineInstance ?? "engine-1", "approve-model",
                $"approval:{(int)Kind}:{id}:1", new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, null,
                variables);

            var executor = new ApprovalStepExecutor(() => fx.GetDbContext(),
                new Jube.Service.Agent.PageAgentToolBinder.ServiceAgentServiceProvider(TestLog.NoOp,
                    new Microsoft.Extensions.Localization.ResourceManagerStringLocalizerFactory(
                        Microsoft.Extensions.Options.Options.Create(
                            new Microsoft.Extensions.Localization.LocalizationOptions()),
                        Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance),
                    new NullServiceChangeBus(), null,
                    TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = fx.ConnectionString
                    })), TestLog.NoOp);

            return await executor.ExecuteAsync(
                new StepContext(world.Tenant, task, new ProcessIdentity(world.Approver, world.Tenant, _ => true),
                    world.Approver, null), CancellationToken.None);
        }

        private async Task<int> RequiredAsync(World world)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ProcessBinding.Where(w => w.TenantRegistryId == world.Tenant)
                .Select(s => s.RequiredApprovers).FirstAsync();
        }
    }
}
