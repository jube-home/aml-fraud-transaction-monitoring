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
using System.IO;
using System.Net.Http;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.Case;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova;
using Jube.Process.Guard;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity;
using Jube.Service.Repository.Case;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Repository.ProcessBinding;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using JubeDynamicEnvironment = Jube.DynamicEnvironment.DynamicEnvironment;
using RequestRow = Jube.Data.Poco.CaseDecisionRequest;
using ValidationException = Jube.Service.Exceptions.Repository.ProcessDefinition.ValidationException;


namespace Jube.Test.Process
{
    public abstract class GovernedDecisionTestBase(DatabaseFixture fx) : IAsyncLifetime
    {
        protected const string ProcessKey = "close-review";

        protected static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        protected static readonly EngineJsonSerializationHelper jsonSerializationHelper = new();

        protected readonly List<int> caseIds = [];
        protected readonly List<DbContext> opened = [];
        protected readonly List<int> roleIds = [];
        protected readonly List<int> statusIds = [];
        protected readonly List<int> tenantIds = [];
        protected readonly List<string> users = [];
        protected readonly List<int> workflowIds = [];
        protected readonly List<int> modelIds = [];
        protected RecordingProcessEngine engine = new();

        public virtual Task InitializeAsync()
        {
            ProcessServiceRegistry.Register(engine, new ProcessTenantMapper(), new ProcessDefinitionGuard());

            return Task.CompletedTask;
        }

        public virtual async Task DisposeAsync()
        {
            ProcessServiceRegistry.Clear();

            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await using var dbContext = fx.GetDbContext();

            await dbContext.CaseDecisionRequest.Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();

            if (tenantIds.Count > 0)
            {
                await dbContext.ProcessTaskCompletion.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessBinding.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessEmission.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
                await dbContext.ProcessDecisionLog.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessStepLedger.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessInstance.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessOutbox.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessHook.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

                var definitionIds = await dbContext.ProcessDefinition
                    .Where(w => tenantIds.Contains(w.TenantRegistryId)).Select(s => s.Id).ToListAsync();

                await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                    .DeleteAsync();
                await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await dbContext.CaseEvent.Where(w => w.CaseId != null && caseIds.Contains(w.CaseId.Value)).DeleteAsync();
            await dbContext.Case.Where(w => caseIds.Contains(w.Id)).DeleteAsync();

            var statusGuids = await dbContext.CaseWorkflowStatus.Where(w => statusIds.Contains(w.Id))
                .Select(s => s.Guid).ToListAsync();
            var workflowGuids = await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id))
                .Select(s => s.Guid).ToListAsync();

            await dbContext.CaseWorkflowStatusRole.Where(w => statusGuids.Contains(w.CaseWorkflowStatusGuid)).DeleteAsync();
            await dbContext.CaseWorkflowRole.Where(w => workflowGuids.Contains(w.CaseWorkflowGuid)).DeleteAsync();
            await dbContext.CaseWorkflowStatus.Where(w => statusIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        protected async Task<RequestRow> RequestCloseAsync(World world)
        {
            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>();

            return (await RequestsAsync(world)).Single();
        }

        protected Task<StepOutcome> ApplyAsync(World world, RequestRow request,
            IReadOnlyDictionary<string, ProcessVariable>? extra = null, string? engineInstance = null)
        {
            return DecideAsync(world, request, ProcessTopicCatalogue.DecisionApply, extra, engineInstance);
        }

        protected async Task<StepOutcome> DecideAsync(World world, RequestRow request, string topic,
            IReadOnlyDictionary<string, ProcessVariable>? extra, string? engineInstance = null)
        {
            var variables = new Dictionary<string, ProcessVariable>
            {
                ["requestId"] = ProcessVariable.Integer(request.Id)
            };

            foreach (var (name, value) in extra ?? new Dictionary<string, ProcessVariable>())
            {
                variables[name] = value;
            }

            var task = new ExternalTask("t", topic, "w", "A", "ai", "ex", engineInstance ?? "engine-1", ProcessKey,
                world.CaseId.ToString(), new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, null,
                variables);

            var executor = new DecisionStepExecutor(() => fx.GetDbContext(),
                new ServiceAgentServiceProvider(TestLog.NoOp, localizers, new NullServiceChangeBus(), null,
                    TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = fx.ConnectionString
                    })), TestLog.NoOp);

            return await executor.ExecuteAsync(
                new StepContext(world.Tenant, task, new ProcessIdentity(request.Requester, world.Tenant, _ => true),
                    request.Requester, null), CancellationToken.None);
        }

        protected async Task CompleteTaskAsync(World world, RequestRow request, string user,
            string? taskDefinitionKey = null)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new ProcessTaskCompletion
            {
                TenantRegistryId = world.Tenant,
                EngineTaskId = $"task-{Guid.NewGuid():N}",
                ProcessInstanceId = "engine-1",
                CompletedUser = user,
                TaskDefinitionKey = taskDefinitionKey,
                StartedDate = DateTime.UtcNow
            });
        }

        protected async Task<List<RequestRow>> RequestsAsync(World world)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.CaseDecisionRequest.Where(w => w.CaseId == world.CaseId).OrderBy(o => o.Id)
                .ToListAsync();
        }

        protected async Task<Jube.Data.Poco.Case> ReadCaseAsync(World world)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.Case.FirstAsync(w => w.Id == world.CaseId);
        }

        protected static CaseDto CloseModel(World world)
        {
            return new CaseDto
            {
                Id = world.CaseId,
                CaseWorkflowStatusGuid = world.StatusGuid,
                ClosedStatusId = 3,
                Rating = 0,
                Payload = "{}"
            };
        }

        protected DbContext Track(DbContext context)
        {
            opened.Add(context);

            return context;
        }

        protected async Task<CaseService> CaseServiceAsync(string user)
        {
            return await CaseService.CreateAsync(Track(fx.GetApplicationDbContext()), user, TestLog.NoOp, localizers,
                new NullServiceChangeBus(),
                TestDynamicEnvironment.Create(new Dictionary<string, string> { ["ConnectionString"] = fx.ConnectionString }),
                jsonSerializationHelper, TestLog.NoOp);
        }

        protected async Task<ProcessBindingService> BindingServiceAsync(string user)
        {
            return await ProcessBindingService.CreateAsync(Track(fx.GetApplicationDbContext()), user, TestLog.NoOp,
                new NullServiceChangeBus());
        }

        protected async Task SeedProcessAsync(int tenant, string key, string[] topics, string content = "<x/>")
        {
            await using var dbContext = fx.GetDbContext();

            var definition = await new ProcessDefinitionRepository(dbContext, tenant, DatabaseFixture.Prefix)
                .InsertAsync(new ProcessDefinition
                {
                    DefinitionKey = key,
                    KindId = (byte)ProcessDefinitionKind.Bpmn,
                    Name = key
                });

            await new ProcessDefinitionVersionRepository(dbContext, DatabaseFixture.Prefix)
                .InsertAsync(new ProcessDefinitionVersion
                {
                    ProcessDefinitionId = definition.Id,
                    VersionNumber = 1,
                    StatusId = (byte)ProcessDefinitionVersionStatus.Approved,
                    Content = content,
                    ContentHash = Guid.NewGuid().ToString("N"),
                    GuardVersion = 2,
                    RunAsUser = "service-account",
                    TopicsJson = JsonConvert.SerializeObject(topics),
                    RequiredPermissionsJson = "[]"
                });
        }

        protected async Task<(string User, Guid RoleGuid)> SeedUserAsync(
            int tenantId, Guid? roleGuid, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var guid = roleGuid ?? Guid.NewGuid();

            if (roleGuid is null)
            {
                var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
                {
                    Guid = guid,
                    Name = $"{DatabaseFixture.Prefix}GcRole{suffix}",
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    TenantRegistryId = tenantId,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });

                roleIds.Add(roleId);

                foreach (var permission in permissions)
                {
                    await dbContext.InsertAsync(new RoleRegistryPermission
                    {
                        Guid = Guid.NewGuid(),
                        PermissionSpecificationId = permission,
                        RoleRegistryId = roleId,
                        Active = 1,
                        Locked = 0,
                        Deleted = 0,
                        Version = 1,
                        CreatedDate = DateTime.UtcNow,
                        CreatedUser = DatabaseFixture.Prefix
                    });
                }
            }

            var userName = $"{DatabaseFixture.Prefix}GcUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = guid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenantId });

            return (userName, guid);
        }

        protected async Task<World> SeedAsync(bool bind = true)
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}GovClose{Guid.NewGuid():N}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenantId);

            var requester = await SeedUserAsync(tenantId, null, 1, 68, 83);
            var approver = await SeedUserAsync(tenantId, null, 1, 83, 44);
            var admin = await SeedUserAsync(tenantId, null, 1, 85, 84, 44, 82);
            var none = await SeedUserAsync(tenantId, null, 82);

            var modelId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}GcModel{Guid.NewGuid():N}",
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenantId,
                Active = 1,
                Locked = 0,
                Deleted = 0
            });

            modelIds.Add(modelId);

            var workflowGuid = Guid.NewGuid();

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = workflowGuid,
                Name = DatabaseFixture.Prefix + "DecWorkflow",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            workflowIds.Add(workflowId);

            var statusGuid = Guid.NewGuid();

            statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Guid = statusGuid,
                CaseWorkflowId = workflowId,
                Name = "Open",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = 3,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));

            foreach (var role in new[] { requester.RoleGuid, approver.RoleGuid, admin.RoleGuid, none.RoleGuid })
            {
                await dbContext.InsertAsync(new CaseWorkflowRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowGuid = workflowGuid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });

                await dbContext.InsertAsync(new CaseWorkflowStatusRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowStatusGuid = statusGuid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var caseId = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.Case
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                CaseWorkflowGuid = workflowGuid,
                CaseWorkflowStatusGuid = statusGuid,
                CreatedDate = DateTime.UtcNow,
                Locked = 0,
                ClosedStatusId = 0,
                CaseKey = "AccountId",
                CaseKeyValue = $"{DatabaseFixture.Prefix}Gc{Guid.NewGuid():N}",
                Diary = 0,
                Rating = 0,
                LastClosedStatus = 0,
                Json = "{}"
            });

            caseIds.Add(caseId);

            var world = new World(tenantId, caseId, workflowGuid, statusGuid, requester.User, approver.User,
                admin.User, none.User, modelId, workflowId);

            await SeedProcessAsync(tenantId, ProcessKey, [ProcessTopicCatalogue.DecisionApply]);

            if (bind)
            {
                await (await BindingServiceAsync(admin.User)).SaveAsync(new ProcessBindingDto
                {
                    EntityKind = (int)ProcessBindingEntityKind.Workflow,
                    EntityGuid = workflowGuid,
                    DefinitionKey = ProcessKey,
                    Mode = 2,
                    Decision = 1,
                    Enabled = true
                });
            }

            return world;
        }

        protected sealed record World(
            int Tenant, int CaseId, Guid WorkflowGuid, Guid StatusGuid, string Requester, string Approver,
            string Administrator, string NoPermission, int ModelId, int WorkflowId);
    }
}
