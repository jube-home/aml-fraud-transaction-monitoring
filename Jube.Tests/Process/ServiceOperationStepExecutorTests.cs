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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ServiceOperationStepExecutorTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string HookTopic = "jube.case.probe-hooks";
        private const string VersionsTopic = "jube.case.probe-versions";
        private const string InstancesTopic = "jube.case.probe-instances";

        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            ProcessServiceRegistry.Clear();

            await using var dbContext = fx.GetDbContext();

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

        [Fact]
        public async Task OnlyTheTopicsInItsTableAreHandledAsync()
        {
            var executor = Executor();

            executor.Handles(HookTopic).Should().BeTrue();
            executor.Handles("jube.case.add-note").Should().BeFalse("it was given its own table");
            executor.Handles("jube.step.anything").Should().BeFalse();
            executor.IdentityMode.Should().Be(StepIdentityMode.RunAs);

            ProcessCaseOperations.ServiceOperations.Keys.Should().BeEquivalentTo(
                ProcessTopicCatalogue.CaseOperations.Select(o => ProcessTopicCatalogue.CasePrefix + o.Key));

            await Task.CompletedTask;
        }

        [Fact]
        public async Task AnOperationRunsAsTheRunAsUserAndItsResultReturnsAsJsonAsync()
        {
            var tenant = await SeedTenantAsync();
            var user = await SeedUserAsync(tenant, 85);

            var outcome = await RunAsync(HookTopic, tenant, user);

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            outcome.Variables["ok"].Should().Be(true);
            outcome.Variables["result"].Should().BeAssignableTo<JArray>();
        }

        [Fact]
        public async Task TheSamePermissionRuleAsTheEndpointAppliesAndRefusalIsAModelledErrorAsync()
        {
            var tenant = await SeedTenantAsync();
            var user = await SeedUserAsync(tenant, 1);

            var outcome = await RunAsync(HookTopic, tenant, user);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.NotPermitted);
        }

        [Fact]
        public async Task ProcessVariablesBecomeTypedArgumentsAndServiceRefusalsBecomeStepRefusedAsync()
        {
            ProcessServiceRegistry.Register(new RecordingProcessEngine(), new ProcessTenantMapper(),
                new ProcessDefinitionGuard());

            var tenant = await SeedTenantAsync();
            var user = await SeedUserAsync(tenant, 81);

            var outcome = await RunAsync(VersionsTopic, tenant, user, new Dictionary<string, ProcessVariable>
            {
                ["definitionId"] = ProcessVariable.Integer(987_654_321),
                ["jubeDefinitionId"] = ProcessVariable.Integer(1),
                ["unrelated"] = ProcessVariable.Text("ignored")
            });

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused,
                "the integer reached the service as definitionId, which does not exist, rather than failing to bind");
        }

        [Fact]
        public async Task AnOperationThatIsNotAvailableOnThisDeploymentIsRefusedNotCrashedAsync()
        {
            ProcessServiceRegistry.Clear();

            var tenant = await SeedTenantAsync();
            var user = await SeedUserAsync(tenant, 82);

            var outcome = await RunAsync(InstancesTopic, tenant, user);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
        }

        private ServiceOperationStepExecutor Executor()
        {
            return new ServiceOperationStepExecutor(() => fx.GetDbContext(),
                new ServiceAgentServiceProvider(TestLog.NoOp,
                    new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                        NullLoggerFactory.Instance),
                    new NullServiceChangeBus(), null, new Jube.DynamicEnvironment.DynamicEnvironment()),
                Environment.GetEnvironmentVariable("JubeTestConnectionString"), TestLog.NoOp,
                new Dictionary<string, string>
                {
                    [HookTopic] = "ProcessHookList",
                    [VersionsTopic] = "ProcessDefinitionListVersions",
                    [InstancesTopic] = "ProcessInstanceList"
                });
        }

        private async Task<StepOutcome> RunAsync(string topic, int tenant, string user,
            IReadOnlyDictionary<string, ProcessVariable>? variables = null)
        {
            var identity = new ProcessIdentity(user, tenant, _ => true);

            var task = new ExternalTask("t", topic, "w", "A", "ai", "ex", "pi", "review", "bk",
                new ProcessTenantMapper().ToEngineTenantId(tenant), null, null,
                variables ?? new Dictionary<string, ProcessVariable>());

            return await Executor().ExecuteAsync(new StepContext(tenant, task, identity, null, user),
                CancellationToken.None);
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcessOps{Guid.NewGuid():N}"[..48],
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
                Name = $"{DatabaseFixture.Prefix}OpsRole{suffix}",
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

            var userName = $"{DatabaseFixture.Prefix}OpsUser{suffix}";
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
