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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessInstance;
using Jube.Service.Repository.ProcessMonitoring;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessMonitoringTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<DbContext> opened = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        private DbContext Track(DbContext context)
        {
            opened.Add(context);

            return context;
        }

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

            await using var dbContext = fx.GetDbContext();

            if (tenantIds.Count > 0)
            {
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
        public async Task EveryReadNeedsPermission86AndRequeueNeeds84Async()
        {
            var tenant = await SeedTenantAsync();
            var plain = await ServiceAsync(await SeedUserAsync(tenant, 82), new RecordingProcessEngine());

            foreach (var call in new Func<Task>[]
                     {
                         () => plain.GetStatusAsync(), () => plain.GetBacklogAsync(), () => plain.ListOutboxAsync(null),
                         () => plain.GetMetricsAsync()
                     })
            {
                (await Record.ExceptionAsync(call)).Should().BeOfType<ForbiddenException>();
            }

            var viewer = await ServiceAsync(await SeedUserAsync(tenant, 86), new RecordingProcessEngine());

            (await Record.ExceptionAsync(() => viewer.RequeueOutboxAsync(1))).Should().BeOfType<ForbiddenException>(
                "viewing is not administering");
        }

        [Fact]
        public async Task TheStatusJoinsEngineHealthLoadBacklogQueueStepsHooksAndDefinitionsForTheTenantOnlyAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review", ["jube.step.b", "jube.step.a"]);
            await SeedProcessAsync(other, "elsewhere", ["jube.step.z"]);

            foreach (var (status, id) in new[]
                     {
                         (ProcessOutboxStatus.Pending, 1), (ProcessOutboxStatus.Dead, 2), (ProcessOutboxStatus.Dead, 3)
                     })
            {
                await SeedOutboxAsync(tenant, status, "k" + id);
            }

            await SeedOutboxAsync(other, ProcessOutboxStatus.Dead, "foreign");

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.ProcessHook.InsertAsync(() => new ProcessHook
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenant,
                    Name = "h",
                    EventKindId = 1,
                    ModeId = 1,
                    DefinitionKey = "review",
                    Enabled = true,
                    DedupePerBusinessKey = true,
                    MaxStartsPerMinute = 5,
                    MaxConcurrentInstances = 5
                });

                foreach (var (status, task) in new[]
                         {
                             (ProcessStepStatus.Completed, "a"), (ProcessStepStatus.Failed, "b"),
                             (ProcessStepStatus.Running, "c")
                         })
                {
                    await dbContext.InsertAsync(new ProcessStepLedger
                    {
                        TenantRegistryId = tenant,
                        ExternalTaskId = task,
                        Topic = "jube.step.a",
                        ProcessInstanceId = "pi",
                        DefinitionKey = "review",
                        StatusId = (short)status,
                        Attempts = 1,
                        StartedDate = DateTime.UtcNow,
                        FinishedDate = status == ProcessStepStatus.Running ? null : DateTime.UtcNow
                    });
                }
            }

            var engine = new RecordingProcessEngine
            {
                Load = new EngineLoad(4, 9, 2,
                [
                    new TopicBacklog("jube.step.a", 3, 1, DateTimeOffset.UtcNow.AddSeconds(-90)),
                    new TopicBacklog("jube.step.b", 0, 0, null)
                ])
            };

            var starter = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);

            await starter.StartAsync(new ProcessInstanceStartRequestDto
                { DefinitionKey = "review", BusinessKey = "k" });

            var service = await ServiceAsync(await SeedUserAsync(tenant, 86), engine);
            var status2 = await service.GetStatusAsync();

            status2.Engine.Reachable.Should().BeTrue();
            status2.Engine.Authenticated.Should().BeTrue();
            status2.Engine.Version.Should().Be("3.2.0-test");
            status2.Engine.Problem.Should().BeNull();
            status2.Engine.RoundTripMilliseconds.Should().BeGreaterThanOrEqualTo(0);
            status2.Load.Should().BeEquivalentTo(new { ActiveInstances = 4, CompletedLastDay = 9, OpenIncidents = 2 });
            engine.LastTopics.Should().Equal("jube.step.a", "jube.step.b");
            status2.Backlog.Single(b => b.Topic == "jube.step.a").OldestWaitingSeconds.Should()
                .BeGreaterThanOrEqualTo(89);
            status2.Backlog.Single(b => b.Topic == "jube.step.b").OldestWaitingSeconds.Should().BeNull();
            status2.Outbox.Pending.Should().Be(1);
            status2.Outbox.Dead.Should().Be(2, "the other tenant's dead letter is not ours");
            status2.Outbox.OldestPendingSeconds.Should().NotBeNull();
            status2.Steps.Should().BeEquivalentTo(new
                { Completed = 1, Failed = 1, Running = 1, ModelledErrors = 0, Unacknowledged = 2 });
            status2.EnabledHooks.Should().Be(1);

            var definition = status2.Definitions.Should().ContainSingle().Which;

            definition.DefinitionKey.Should().Be("review");
            definition.ApprovedVersion.Should().Be(1);
            definition.InstancesStarted.Should().Be(1);
            definition.LastStarted.Should().NotBeNull();
            status2.Metrics.InstancesStarted.Should().BeGreaterThanOrEqualTo(1);
        }

        [Fact]
        public async Task AnUnreachableOrRefusedEngineIsReportedInWordsAndLoadIsLeftOutAsync()
        {
            var tenant = await SeedTenantAsync();
            var user = await SeedUserAsync(tenant, 86);
            var down = new RecordingProcessEngine { HealthThrows = true };

            var status = await (await ServiceAsync(user, down)).GetStatusAsync();

            status.Engine.Reachable.Should().BeFalse();
            status.Engine.Problem.Should().Be("The engine could not be reached.");
            status.Load.Should().BeNull();
            status.Backlog.Should().BeEmpty();
            status.Outbox.Should().NotBeNull("Jube's own side is still reported");

            var refused = new RecordingProcessEngine { Health = new EngineHealth(true, false, null, "secret detail") };
            var refusedStatus = await (await ServiceAsync(user, refused)).GetStatusAsync();

            refusedStatus.Engine.Problem.Should().Be("The engine refused the service credentials.");
            refusedStatus.Load.Should().BeNull();
        }

        [Fact]
        public async Task ALoadFailureLeavesTheStatusWithoutLoadRatherThanFailingAsync()
        {
            var tenant = await SeedTenantAsync();
            var engine = new RecordingProcessEngine
            {
                FindFailure = new Jube.Process.Abstractions.Exceptions.ProcessEngineUnavailableException("down")
            };

            var status = await (await ServiceAsync(await SeedUserAsync(tenant, 86), engine)).GetStatusAsync();

            status.Engine.Reachable.Should().BeTrue();
            status.Load.Should().BeNull();
            (await (await ServiceAsync(await SeedUserAsync(tenant, 86), engine)).GetBacklogAsync()).Should().BeEmpty();
        }

        [Fact]
        public async Task TheOutboxListFiltersByStatusIsTenantScopedAndRefusesAnUnknownStatusAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedOutboxAsync(tenant, ProcessOutboxStatus.Dead, "dead-1");
            await SeedOutboxAsync(tenant, ProcessOutboxStatus.Pending, "pending-1");
            await SeedOutboxAsync(other, ProcessOutboxStatus.Dead, "foreign");
            var service = await ServiceAsync(await SeedUserAsync(tenant, 86), new RecordingProcessEngine());

            (await service.ListOutboxAsync(null)).Select(r => r.BusinessKey).Should()
                .BeEquivalentTo("dead-1", "pending-1");
            (await service.ListOutboxAsync(4)).Should().ContainSingle().Which.BusinessKey.Should().Be("dead-1");
            (await Record.ExceptionAsync(() => service.ListOutboxAsync(9))).Should().BeOfType<DtoValidationException>();
        }

        [Fact]
        public async Task RequeueingOnlyRevivesADeadEventOfTheCallersTenantAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            var dead = await SeedOutboxAsync(tenant, ProcessOutboxStatus.Dead, "dead-1");
            var pending = await SeedOutboxAsync(tenant, ProcessOutboxStatus.Pending, "pending-1");
            var foreign = await SeedOutboxAsync(other, ProcessOutboxStatus.Dead, "foreign");
            var admin = await ServiceAsync(await SeedUserAsync(tenant, 86, 84), new RecordingProcessEngine());

            await admin.RequeueOutboxAsync(dead);

            (await Record.ExceptionAsync(() => admin.RequeueOutboxAsync(pending))).Should()
                .BeOfType<ConflictException>();
            (await Record.ExceptionAsync(() => admin.RequeueOutboxAsync(foreign))).Should()
                .BeOfType<ConflictException>();

            await using var dbContext = fx.GetDbContext();

            (await dbContext.ProcessOutbox.SingleAsync(w => w.Id == dead)).StatusId.Should()
                .Be((short)ProcessOutboxStatus.Pending);
            (await dbContext.ProcessOutbox.SingleAsync(w => w.Id == foreign)).StatusId.Should()
                .Be((short)ProcessOutboxStatus.Dead);
        }

        [Fact]
        public async Task CountersMoveWhenWorkHappensAndTheMetricsReadBackAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review", []);
            var engine = new RecordingProcessEngine();
            var service = await ServiceAsync(await SeedUserAsync(tenant, 86), engine);
            var before = (await service.GetMetricsAsync()).InstancesStarted;

            await (await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine))
                .StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "review" });

            (await service.GetMetricsAsync()).InstancesStarted.Should().Be(before + 1);
        }

        [Fact]
        public async Task EmissionsAreCountedListedByProblemAndFoundByBusinessKeyForTheTenantOnlyAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                var repository = new ProcessEmissionRepository(dbContext);

                async Task AddAsync(int owner, ProcessEmissionStatus status, string key, string? reason)
                {
                    await repository.InsertAsync(new ProcessEmission
                    {
                        TenantRegistryId = owner,
                        EventKindId = 1,
                        BusinessKey = key,
                        StatusId = (short)status,
                        ReasonCode = reason,
                        EventJson = "{\"caseId\":" + key + "}"
                    });
                }

                await AddAsync(tenant, ProcessEmissionStatus.Recorded, "1", null);
                await AddAsync(tenant, ProcessEmissionStatus.Failed, "2", "NpgsqlException");
                await AddAsync(tenant, ProcessEmissionStatus.Skipped, "3", "CaseNotFound");
                await AddAsync(other, ProcessEmissionStatus.Failed, "4", "NpgsqlException");
            }

            var service = await ServiceAsync(await SeedUserAsync(tenant, 86), new RecordingProcessEngine());

            var counts = (await service.GetStatusAsync()).Emissions;

            counts.Recorded.Should().Be(1);
            counts.Failed.Should().Be(1);
            counts.Skipped.Should().Be(1);

            (await service.ListEmissionsAsync(null, true, null)).Select(e => e.BusinessKey).Should()
                .BeEquivalentTo("2", "3");
            (await service.ListEmissionsAsync(1, false, null)).Should().ContainSingle().Which.BusinessKey.Should()
                .Be("1");
            (await service.ListEmissionsAsync(null, false, "3")).Should().ContainSingle()
                .Which.ReasonCode.Should().Be("CaseNotFound");
            (await Record.ExceptionAsync(() => service.ListEmissionsAsync(9, false, null)))
                .Should().BeOfType<DtoValidationException>();

            await using var cleanup = fx.GetDbContext();

            await cleanup.ProcessEmission.Where(w => w.TenantRegistryId == tenant || w.TenantRegistryId == other)
                .DeleteAsync();
        }

        private Task<ProcessMonitoringService> ServiceAsync(string user, RecordingProcessEngine engine)
        {
            return ProcessMonitoringService.CreateAsync(Track(fx.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper());
        }

        private Task<ProcessInstanceService> InstanceServiceAsync(string user, RecordingProcessEngine engine)
        {
            return ProcessInstanceService.CreateAsync(Track(fx.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper());
        }

        private async Task<long> SeedOutboxAsync(int tenant, ProcessOutboxStatus status, string businessKey)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await new ProcessOutboxRepository(dbContext).InsertAsync(new ProcessOutbox
            {
                TenantRegistryId = tenant,
                EventKindId = 1,
                BusinessKey = businessKey,
                CorrelationId = Guid.NewGuid(),
                VariablesJson = "{}"
            });

            await dbContext.ProcessOutbox.Where(w => w.Id == id).Set(s => s.StatusId, (short)status).UpdateAsync();

            return id;
        }

        private async Task SeedProcessAsync(int tenant, string key, string[] topics)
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
                    Content = "<x/>",
                    ContentHash = Guid.NewGuid().ToString("N"),
                    GuardVersion = 2,
                    RunAsUser = "svc",
                    TopicsJson = JsonConvert.SerializeObject(topics)
                });
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcMon{Guid.NewGuid():N}",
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
                Name = $"{DatabaseFixture.Prefix}MonRole{suffix}",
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

            var userName = $"{DatabaseFixture.Prefix}MonUser{suffix}";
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