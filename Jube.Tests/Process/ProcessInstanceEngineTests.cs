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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova;
using Jube.Process.Fluxnova.Models;
using Jube.Process.Guard;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "ProcessContract")]
    [Collection("Database")]
    public sealed class ProcessInstanceEngineTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private const string Topic = "jube.step.contract";

        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            if (tenantIds.Count > 0)
            {
                await dbContext.ProcessInstance.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

                var definitionIds = await dbContext.ProcessDefinition
                    .Where(w => tenantIds.Contains(w.TenantRegistryId)).Select(s => s.Id).ToListAsync();

                await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                    .DeleteAsync();

                await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            if (users.Count > 0)
            {
                await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
                await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            }

            if (roleIds.Count > 0)
            {
                await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value))
                    .DeleteAsync();

                await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            }

            if (tenantIds.Count > 0)
            {
                await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
            }
        }

        [FactIfEngine]
        public async Task ARealInstanceShowsActiveThenAnIncidentThatRetryResolvesAsync()
        {
            var options = new FluxnovaOptions
            {
                BaseUri = new Uri(Environment.GetEnvironmentVariable(FactIfEngineAttribute.UrlVariable)!),
                Username = Environment.GetEnvironmentVariable(FactIfEngineAttribute.UserVariable) ?? "jubesvc",
                Password = Environment.GetEnvironmentVariable(FactIfEngineAttribute.PasswordVariable)!
            };

            using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            var client = new FluxnovaClient(http, options, TimeProvider.System);

            var mapper = new ProcessTenantMapper();
            var engine = new FluxnovaProcessEngine(client, mapper);
            var tasks = new FluxnovaExternalTaskSource(client, options);

            var tenant = await SeedTenantAsync();
            var engineTenant = mapper.ToEngineTenantId(tenant);
            var starter = await SeedUserAsync(tenant, 82, 84);

            var document = ProcessDocuments.Bpmn(ProcessDocuments.Plain(Topic, "contract"), "Contract", tenant);
            var inspected = new ProcessDefinitionGuard().Inspect(document);

            inspected.IsAccepted.Should().BeTrue();
            await engine.DeployAsync(inspected.Definition!);
            await SeedApprovedAsync(tenant, "contract",
                System.Text.Encoding.UTF8.GetString(inspected.Definition!.Content));

            var service = await ProcessInstanceService.CreateAsync(fx.GetDbContext(), starter, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, mapper);

            var started = await service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = "contract",
                BusinessKey = "case-" + Guid.NewGuid().ToString("N")[..8],
                Variables = new Dictionary<string, string> { ["amount"] = "250" }
            });

            var detail = await service.GetAsync(started.InstanceId);

            detail.EngineReachable.Should().BeTrue();
            detail.Instance.State.Should().Be("ACTIVE");
            detail.DiagramXml.Should().Contain("jube.step.contract");
            detail.Activities.Should().Contain(a => a.EndTime == null, "the service task is waiting");
            detail.Variables.Select(v => v.Name).Should().Contain("amount").And.NotContain("jubeInitiator");
            detail.Incidents.Should().BeEmpty();

            var task = (await tasks.FetchAndLockAsync(new ExternalTaskFetchRequest("w", 5, TimeSpan.FromSeconds(1),
                    [new ExternalTaskTopic(Topic, TimeSpan.FromSeconds(30), [engineTenant], null)])))
                .Single(t => t.BusinessKey == started.BusinessKey);

            task.Variables.Should().ContainKey("jubeInitiator");
            task.Variables["jubeInitiator"].Raw.Should().Be(starter);

            await tasks.FailAsync(task.Id, "w", "boom", null, 0, TimeSpan.Zero);

            var failed = await service.GetAsync(started.InstanceId);
            var incident = failed.Incidents.Should().ContainSingle().Which;

            incident.Open.Should().BeTrue();
            incident.CanRetry.Should().BeTrue();

            await service.RetryIncidentAsync(started.InstanceId, incident.Id);

            (await service.GetAsync(started.InstanceId)).Incidents.Should().ContainSingle().Which.Open
                .Should().BeFalse();

            (await tasks.FetchAndLockAsync(new ExternalTaskFetchRequest("w2", 5, TimeSpan.FromSeconds(1),
                    [new ExternalTaskTopic(Topic, TimeSpan.FromSeconds(30), [engineTenant], null)])))
                .Should().Contain(t => t.Id == task.Id);

            await tasks.CompleteAsync(task.Id, "w2", null);

            var done = await service.GetAsync(started.InstanceId);

            done.Instance.State.Should().Be("ACTIVE", "the next element is a user task");
            done.Activities.Where(a => a.EndTime == null).Select(a => a.ActivityId).Should().Equal("u");
            done.Activities.Where(a => a.EndTime != null).Select(a => a.ActivityId).Should().Contain("t");
            done.Incidents.Should().ContainSingle().Which.Open.Should().BeFalse();
        }

        private async Task SeedApprovedAsync(int tenant, string key, string content)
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
                    RunAsUser = "svc"
                });
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcEng{Guid.NewGuid():N}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenantId);

            return tenantId;
        }

        private async Task<string> SeedUserAsync(int tenantId, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}EngRole{suffix}",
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

            var userName = $"{DatabaseFixture.Prefix}EngUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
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

            return userName;
        }
    }
}