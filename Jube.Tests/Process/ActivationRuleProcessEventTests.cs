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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Repository.ProcessInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ActivationRuleProcessEventTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly string[] declaredVariables =
        [
            "entityAnalysisModelInstanceEntryGuid", "entityAnalysisModelId", "entityAnalysisModelGuid",
            "entityAnalysisModelName", "activationRuleId", "activationRuleGuid", "activationRuleName",
            "processDefinitionKey", "responseElevation", "forced", "referenceDate"
        ];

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

        [Fact]
        public void TheCatalogueDeclaresTheActivationRuleMatchedEventWithItsVariables()
        {
            ProcessEventCatalogue.IsDeclared(ProcessEventKind.ActivationRuleMatched).Should().BeTrue();
            ((int)ProcessEventKind.ActivationRuleMatched).Should().Be(17);
            ProcessEventCatalogue.Name(ProcessEventKind.ActivationRuleMatched).Should().Be("Activation rule matched");
            ProcessEventCatalogue.Variables(ProcessEventKind.ActivationRuleMatched).Should().Equal(declaredVariables);
        }

        [Fact]
        public async Task AMatchWritesOneOutboxRowKeyedByTheEntryGuidAndScopedToTheModelAsync()
        {
            var tenant = await SeedTenantAsync();
            var entry = Guid.NewGuid();
            var ruleGuid = Guid.NewGuid();
            var modelGuid = Guid.NewGuid();
            var referenceDate = new DateTime(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc);

            await EmitAsync(tenant, entry, ruleGuid, modelGuid, "review", 3.5, true, referenceDate);

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);
            var variables = JObject.Parse(row.VariablesJson);
            var storedDate = JsonConvert.DeserializeObject<JObject>(row.VariablesJson,
                    new JsonSerializerSettings { DateParseHandling = DateParseHandling.None })!["referenceDate"]!
                .Value<string>();

            row.EventKindId.Should().Be((short)ProcessEventKind.ActivationRuleMatched);
            row.ScopeId.Should().Be(41);
            row.BusinessKey.Should().Be(entry.ToString());
            row.Actor.Should().BeNull();
            variables.Properties().Select(p => p.Name).Should().BeEquivalentTo(declaredVariables);
            variables["entityAnalysisModelInstanceEntryGuid"]!.Value<string>().Should().Be(entry.ToString());
            variables["entityAnalysisModelId"]!.Value<long>().Should().Be(41);
            variables["entityAnalysisModelGuid"]!.Value<string>().Should().Be(modelGuid.ToString());
            variables["entityAnalysisModelName"]!.Value<string>().Should().Be("Payments");
            variables["activationRuleId"]!.Value<long>().Should().Be(7);
            variables["activationRuleGuid"]!.Value<string>().Should().Be(ruleGuid.ToString());
            variables["activationRuleName"]!.Value<string>().Should().Be("High value");
            variables["processDefinitionKey"]!.Value<string>().Should().Be("review");
            variables["responseElevation"]!.Value<double>().Should().Be(3.5);
            variables["forced"]!.Value<bool>().Should().BeTrue();
            storedDate.Should().Be(referenceDate.ToString("o"));

            var emission = await dbContext.ProcessEmission.SingleAsync(w => w.TenantRegistryId == tenant);

            emission.EventKindId.Should().Be((short)ProcessEventKind.ActivationRuleMatched);
            emission.BusinessKey.Should().Be(entry.ToString());
            emission.StatusId.Should().Be((short)ProcessEmissionStatus.Recorded);
            emission.OutboxId.Should().Be(row.Id);
        }

        [Fact]
        public async Task AMatchWithoutAReferenceDateWritesANullDateAsync()
        {
            var tenant = await SeedTenantAsync();

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            JObject.Parse(row.VariablesJson)["referenceDate"]!.Type.Should().Be(JTokenType.Null);
        }

        [Fact]
        public async Task NothingIsWrittenWhileTheEmitterIsDisabledAsync()
        {
            var tenant = await SeedTenantAsync();

            ProcessEventEmitter.Enable(false);

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await dbContext.ProcessOutbox.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(0);
            (await dbContext.ProcessEmission.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(0);
        }

        [Fact]
        public async Task TheDrainerStartsTheKeyedProcessWithoutAHookAndDeduplicatesARedeliveryAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var entry = Guid.NewGuid();
            var ruleGuid = Guid.NewGuid();
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, entry, ruleGuid, Guid.NewGuid(), "review", 2, false, null);

            await using var dbContext = fx.GetDbContext();
            var result = await Drainer(dbContext, engine).DrainOnceAsync(10);

            result.Done.Should().Be(1);
            engine.Starts.Should().ContainSingle();
            engine.Starts[0].DefinitionKey.Should().Be("review");
            engine.Starts[0].BusinessKey.Should().Be(entry.ToString());
            engine.Starts[0].Variables["activationRuleName"].Raw.Should().Be("High value");
            engine.Starts[0].Variables["responseElevation"].Raw.Should().Be("2");

            var outbox = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            outbox.StatusId.Should().Be((short)ProcessOutboxStatus.Done);
            outbox.HooksMatched.Should().Be(1);
            outbox.HooksFired.Should().Be(1);

            var instance = await dbContext.ProcessInstance.SingleAsync(w => w.TenantRegistryId == tenant);

            instance.HookId.Should().BeNull();
            instance.OutboxId.Should().Be(outbox.Id);
            instance.StartedVia.Should().Be(ProcessInstanceService.ActivationRuleStartedVia);
            instance.DedupKey.Should().Be($"rule:{ruleGuid}:ev:{outbox.Id}");

            await dbContext.ProcessOutbox.Where(w => w.Id == outbox.Id)
                .Set(s => s.StatusId, (short)ProcessOutboxStatus.Pending)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Should().ContainSingle("a redelivery of the same event must not start a second instance");
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(1);
        }

        [Fact]
        public async Task AMatchWithAnEmptyKeyStartsNothingAndCompletesAsync()
        {
            var tenant = await SeedTenantAsync();
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Should().BeEmpty();
            (await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant)).HooksMatched.Should()
                .Be(0);
        }

        [Fact]
        public async Task AMissingDefinitionIsRetriedAsDefinitionMissingAsync()
        {
            var tenant = await SeedTenantAsync();
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "absent", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Retried.Should().Be(1);

            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            row.StatusId.Should().Be((short)ProcessOutboxStatus.Pending);
            row.Attempts.Should().Be(1);
            row.ReasonCode.Should().Be("DefinitionMissing");
            engine.Starts.Should().BeEmpty();
        }

        [Fact]
        public async Task AnUnapprovedDefinitionIsRetriedAsNotApprovedAndEndsDeadAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review", approved: false);
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            for (var attempt = 1; attempt < ProcessOutboxDrainer.MaximumAttempts; attempt++)
            {
                (await Drainer(dbContext, engine).DrainOnceAsync(10)).Retried.Should().Be(1);

                var pending = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

                pending.ReasonCode.Should().Be("NotApproved");

                await dbContext.ProcessOutbox.Where(w => w.Id == pending.Id)
                    .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();
            }

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Dead.Should().Be(1);

            var dead = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            dead.StatusId.Should().Be((short)ProcessOutboxStatus.Dead);
            dead.ReasonCode.Should().Be("NotApproved");
            engine.Starts.Should().BeEmpty();
        }

        [Fact]
        public async Task AStandaloneHookOnTheEventStillFiresAlongsideTheRuleStartAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedProcessAsync(tenant, "audit");
            var engine = new RecordingProcessEngine();

            await using (var seed = fx.GetDbContext())
            {
                await new ProcessHookRepository(seed, tenant, DatabaseFixture.Prefix).InsertAsync(new ProcessHook
                {
                    Name = "hook",
                    EventKindId = (short)ProcessEventKind.ActivationRuleMatched,
                    ModeId = (short)ProcessHookMode.Start,
                    DefinitionKey = "audit",
                    Enabled = true,
                    DedupePerBusinessKey = true,
                    MaxStartsPerMinute = 1000,
                    MaxConcurrentInstances = 1000
                });
            }

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Select(s => s.DefinitionKey).Should().BeEquivalentTo("audit", "review");
            (await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant)).HooksFired.Should().Be(2);

            await dbContext.ProcessHook.Where(w => w.TenantRegistryId == tenant).DeleteAsync();
        }

        private async Task EmitAsync(int tenant, Guid entry, Guid ruleGuid, Guid modelGuid, string key,
            double responseElevation, bool forced, DateTime? referenceDate)
        {
            await using var dbContext = fx.GetDbContext();

            await ProcessEventEmitter.EmitActivationRuleMatchedAsync(dbContext, tenant, 41, modelGuid, "Payments", 7,
                ruleGuid, "High value", key, entry, responseElevation, forced, referenceDate);
        }

        private static ProcessOutboxDrainer Drainer(DbContext dbContext, RecordingProcessEngine engine,
            ActivationRuleProcessLimits? limits = null)
        {
            return new ProcessOutboxDrainer(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp,
                activationRuleLimits: limits);
        }

        private static async Task ExpectDeferredAsync(DbContext dbContext, int tenant)
        {
            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            row.StatusId.Should().Be((short)ProcessOutboxStatus.Pending);
            row.ReasonCode.Should().Be("CapacityLimit");
            row.NextAttemptDate.Should().BeAfter(DateTime.UtcNow.AddSeconds(15));
        }

        [Fact]
        public async Task OverThePerMinuteCapTheRowIsDeferredAndNothingIsStartedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var limits = new ActivationRuleProcessLimits(1);

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);
            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();
            var result = await Drainer(dbContext, engine, limits).DrainOnceAsync(10);

            result.Done.Should().Be(1);
            result.Deferred.Should().Be(1);
            engine.Starts.Should().ContainSingle();
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(1);

            var pending = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant
                                                                         && w.StatusId ==
                                                                         (short)ProcessOutboxStatus.Pending);

            pending.ReasonCode.Should().Be("CapacityLimit");
            pending.NextAttemptDate.Should().BeAfter(DateTime.UtcNow.AddSeconds(15));
        }

        [Fact]
        public async Task UnderThePerMinuteCapTheProcessIsStartedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine, new ActivationRuleProcessLimits(2)).DrainOnceAsync(10)).Done
                .Should().Be(1);
            engine.Starts.Should().ContainSingle();
        }

        [Fact]
        public async Task OverTheConcurrentCapTheRowIsDeferredUntilCapacityFreesAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var engineTenant = new ProcessTenantMapper().ToEngineTenantId(tenant);

            engine.Instances.Add(new ProcessInstanceSummary("busy-1", "review", "other", engineTenant, "ACTIVE",
                DateTimeOffset.UtcNow, null, null));

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();
            var limits = new ActivationRuleProcessLimits(600, 1);

            (await Drainer(dbContext, engine, limits).DrainOnceAsync(10)).Deferred.Should().Be(1);
            engine.Starts.Should().BeEmpty();
            await ExpectDeferredAsync(dbContext, tenant);

            engine.Instances.Clear();

            await dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == tenant)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();

            (await Drainer(dbContext, engine, limits).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Should().ContainSingle();
            (await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant)).HooksFired.Should().Be(1);
        }

        [Fact]
        public async Task TheConcurrentCapCountsEveryUnfinishedInstanceEvenWhenTheNewestHaveFinishedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var engineTenant = new ProcessTenantMapper().ToEngineTenantId(tenant);

            engine.Instances.Add(new ProcessInstanceSummary("done-1", "review", "a", engineTenant, "COMPLETED",
                DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1));
            engine.Instances.Add(new ProcessInstanceSummary("busy-1", "review", "b", engineTenant, "ACTIVE",
                DateTimeOffset.UtcNow, null, null));
            engine.Instances.Add(new ProcessInstanceSummary("busy-2", "review", "c", engineTenant, "ACTIVE",
                DateTimeOffset.UtcNow, null, null));

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine, new ActivationRuleProcessLimits(600, 2)).DrainOnceAsync(10)).Deferred
                .Should().Be(1, "two instances are still running and the cap is two, whatever finished recently");
            engine.Starts.Should().BeEmpty();
        }

        [Fact]
        public async Task BelowTheConcurrentCapAFinishedInstanceDoesNotCountAndTheProcessStartsAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var engineTenant = new ProcessTenantMapper().ToEngineTenantId(tenant);

            engine.Instances.Add(new ProcessInstanceSummary("done-1", "review", "a", engineTenant, "COMPLETED",
                DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1));
            engine.Instances.Add(new ProcessInstanceSummary("busy-1", "review", "b", engineTenant, "ACTIVE",
                DateTimeOffset.UtcNow, null, null));

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine, new ActivationRuleProcessLimits(600, 2)).DrainOnceAsync(10)).Done
                .Should().Be(1);
            engine.Starts.Should().ContainSingle();
        }

        [Fact]
        public async Task ADeferredRuleStartDoesNotStopTheStandaloneHookAndARedeliveryStartsNothingTwiceAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedProcessAsync(tenant, "audit");
            var engine = new RecordingProcessEngine();
            var engineTenant = new ProcessTenantMapper().ToEngineTenantId(tenant);

            await using (var seed = fx.GetDbContext())
            {
                await new ProcessHookRepository(seed, tenant, DatabaseFixture.Prefix).InsertAsync(new ProcessHook
                {
                    Name = "hook",
                    EventKindId = (short)ProcessEventKind.ActivationRuleMatched,
                    ModeId = (short)ProcessHookMode.Start,
                    DefinitionKey = "audit",
                    Enabled = true,
                    DedupePerBusinessKey = true,
                    MaxStartsPerMinute = 1000,
                    MaxConcurrentInstances = 1000
                });
            }

            engine.Instances.Add(new ProcessInstanceSummary("busy-1", "review", "other", engineTenant, "ACTIVE",
                DateTimeOffset.UtcNow, null, null));

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();
            var limits = new ActivationRuleProcessLimits(600, 1);

            (await Drainer(dbContext, engine, limits).DrainOnceAsync(10)).Deferred.Should().Be(1);
            engine.Starts.Select(s => s.DefinitionKey).Should().Equal("audit");

            engine.Instances.RemoveAll(i => i.Id == "busy-1");

            await dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == tenant)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();

            (await Drainer(dbContext, engine, limits).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Select(s => s.DefinitionKey).Should().BeEquivalentTo("audit", "review");
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(2);

            await dbContext.ProcessHook.Where(w => w.TenantRegistryId == tenant).DeleteAsync();
        }

        [Fact]
        public async Task AnAlreadyStartedRuleInstanceIsNotDeferredOnRedeliveryEvenAtTheCapAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var limits = new ActivationRuleProcessLimits(1, 1);

            await EmitAsync(tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "review", 0, false, null);

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine, limits).DrainOnceAsync(10)).Done.Should().Be(1);

            await dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == tenant)
                .Set(s => s.StatusId, (short)ProcessOutboxStatus.Pending)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();

            (await Drainer(dbContext, engine, limits).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Should().ContainSingle();
        }

        [Theory]
        [InlineData(null, null, 600, 1000)]
        [InlineData("", "abc", 600, 1000)]
        [InlineData("0", "-5", 600, 1000)]
        [InlineData("12", "34", 12, 34)]
        public void TheLimitsParseTheSettingsAndFallBackToTheDefaults(string? perMinute, string? concurrent,
            int expectedPerMinute, int expectedConcurrent)
        {
            var limits = ActivationRuleProcessLimits.FromSettings(name => name switch
            {
                ActivationRuleProcessLimits.MaxStartsPerMinuteSetting => perMinute,
                ActivationRuleProcessLimits.MaxConcurrentInstancesSetting => concurrent,
                _ => null
            });

            limits.MaxStartsPerMinute.Should().Be(expectedPerMinute);
            limits.MaxConcurrentInstances.Should().Be(expectedConcurrent);
        }

        private async Task SeedProcessAsync(int tenant, string key, bool approved = true)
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
                    StatusId = (byte)(approved
                        ? ProcessDefinitionVersionStatus.Approved
                        : ProcessDefinitionVersionStatus.Draft),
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
                Name = $"{DatabaseFixture.Prefix}RuleProcess{Guid.NewGuid():N}"[..48],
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