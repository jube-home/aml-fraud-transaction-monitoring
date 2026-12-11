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

using Jube.RespMessageQueue.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Helpers;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;
using BackgroundContext = Jube.Engine.BackgroundTasks.Context.Context;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ActivationRuleProcessDispatchTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<int> tenantIds = [];

        public Task InitializeAsync()
        {
            ProcessEventEmitter.Enable(true);

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            ProcessEventEmitter.Enable(false);

            await using var dbContext = fx.GetDbContext();

            if (tenantIds.Count > 0)
            {
                await dbContext.ProcessEmission.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
                await dbContext.ProcessStepLedger.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessInstance.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessOutbox.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

                var definitionIds = await dbContext.ProcessDefinition
                    .Where(w => tenantIds.Contains(w.TenantRegistryId)).Select(s => s.Id).ToListAsync();

                await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                    .DeleteAsync();

                await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
            }
        }

        private BackgroundContext NewContext(CancellationTokenProvider provider)
        {
            var context = new BackgroundContext
            {
                Services =
                {
                    DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = fx.ConnectionString,
                        ["EnableProcess"] = "True"
                    }),
                    Log = TestLog.NoOp,
                    TaskCoordinator = new TaskCoordinator(provider, TestLog.NoOp)
                }
            };

            return context;
        }

        private static ActivationProcess NewProcess(int tenant, Guid entry, string key)
        {
            return new ActivationProcess
            {
                TenantRegistryId = tenant,
                EntityAnalysisModelId = 41,
                EntityAnalysisModelGuid = Guid.NewGuid(),
                EntityAnalysisModelName = "Payments",
                ActivationRuleId = 7,
                ActivationRuleGuid = Guid.NewGuid(),
                ActivationRuleName = "High value",
                ProcessDefinitionKey = key,
                EntityAnalysisModelInstanceEntryGuid = entry,
                ResponseElevation = 4,
                Forced = true,
                ReferenceDate = new DateTime(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc)
            };
        }

        [Fact]
        public async Task TheDispatchHelperWritesAKindSeventeenOutboxRowForTheProcessAsync()
        {
            var tenant = await SeedTenantAsync();
            var entry = Guid.NewGuid();
            var context = NewContext(new CancellationTokenProvider());

            await DispatchProcessHelpers.DispatchProcessAsync(context, NewProcess(tenant, entry, "review"));

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            row.EventKindId.Should().Be((short)ProcessEventKind.ActivationRuleMatched);
            row.EventKindId.Should().Be(17);
            row.BusinessKey.Should().Be(entry.ToString());

            var variables = JObject.Parse(row.VariablesJson);
            variables["processDefinitionKey"]!.Value<string>().Should().Be("review");
            variables["responseElevation"]!.Value<double>().Should().Be(4);
            variables["forced"]!.Value<bool>().Should().BeTrue();
        }

        [Fact]
        public Task TheDispatchHelperSwallowsAFailureAsync()
        {
            var context = NewContext(new CancellationTokenProvider());
            context.Services.DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1;"
            });

            var act = () => DispatchProcessHelpers.DispatchProcessAsync(context,
                NewProcess(1, Guid.NewGuid(), "review"));

            return act.Should().NotThrowAsync();
        }

        [RespFact]
        public async Task TheConcurrentQueueStarterDrainsTheQueueAndTheDrainerStartsTheProcessAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var entry = Guid.NewGuid();
            var provider = new CancellationTokenProvider();
            var context = NewContext(provider);
            var owner = new RespMessageQueueOwner(tenant, Guid.NewGuid());
            context.ConcurrentQueues.PendingProcesses =
                TestRespMessageQueues.Queue<ActivationProcess>(RespMessageQueueName.Process, owner);
            await context.ConcurrentQueues.PendingProcesses.EnqueueAsync(owner, NewProcess(tenant, entry, "review"),
                CancellationToken.None);

            var starter = new ProcessesViaConcurrentQueueStarter(context).StartAsync();

            await using var dbContext = fx.GetDbContext();
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (DateTime.UtcNow < deadline
                   && await dbContext.ProcessOutbox.CountAsync(w => w.TenantRegistryId == tenant) == 0)
            {
                await Task.Delay(100);
            }

            provider.Cancel();
            await starter;

            (await TestRespMessageQueues.TakeAllAsync(context.ConcurrentQueues.PendingProcesses, owner))
                .Should().BeEmpty();

            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);
            row.EventKindId.Should().Be(17);
            row.BusinessKey.Should().Be(entry.ToString());

            var engine = new RecordingProcessEngine();
            var result = await new ProcessOutboxDrainer(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp)
                .DrainOnceAsync(10);

            result.Done.Should().Be(1);
            engine.Starts.Should().ContainSingle();
            engine.Starts[0].DefinitionKey.Should().Be("review");
            engine.Starts[0].BusinessKey.Should().Be(entry.ToString());
            engine.Starts[0].Variables["activationRuleName"].Raw.Should().Be("High value");
        }

        private async Task SeedProcessAsync(int tenant, string key)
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
                    RunAsUser = "service-account",
                    RequiredPermissionsJson = "[]"
                });
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}RuleProcessDispatch{Guid.NewGuid():N}"[..48],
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
    }
}
