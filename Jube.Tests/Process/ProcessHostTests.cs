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
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.Repository.ProcessHook;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessBinding;
using Jube.Service.Repository.ProcessHook;
using Jube.Service.Repository.ProcessInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessHostTests(DatabaseFixture fx) : IAsyncLifetime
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
                await dbContext.ProcessEmission.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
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

            if (formWorkflowIds.Count > 0)
            {
                await dbContext.CaseWorkflowForm.Where(w => formWorkflowIds.Contains(w.CaseWorkflowId!.Value))
                    .DeleteAsync();
                await dbContext.CaseWorkflowMacro.Where(w => formWorkflowIds.Contains(w.CaseWorkflowId!.Value))
                    .DeleteAsync();
                await dbContext.CaseWorkflowStatus.Where(w => formWorkflowIds.Contains(w.CaseWorkflowId!.Value))
                    .DeleteAsync();
                await dbContext.CaseWorkflow.Where(w => formWorkflowIds.Contains(w.Id)).DeleteAsync();
                await dbContext.EntityAnalysisModel.Where(w => hookModelIds.Contains(w.Id)).DeleteAsync();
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
        public async Task OnlyAHolderOfTheStartPermissionWhoMeetsTheProcessRequirementsCanStartAnApprovedProcessAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review", required: [81]);
            await SeedProcessAsync(tenant, "unapproved", approved: false);
            var engine = new RecordingProcessEngine();

            var nobody = await InstanceServiceAsync(await SeedUserAsync(tenant, 1), engine);
            var shortService = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var allowed = await InstanceServiceAsync(await SeedUserAsync(tenant, 82, 81), engine);

            (await Record.ExceptionAsync(() =>
                    nobody.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "review" })))
                .Should().BeOfType<ForbiddenException>();

            (await Record.ExceptionAsync(() =>
                    shortService.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "review" })))
                .Should().BeOfType<ForbiddenException>("the process requires a permission this user lacks");

            (await Record.ExceptionAsync(() =>
                    allowed.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "unapproved" })))
                .Should().BeOfType<ConflictException>();

            (await Record.ExceptionAsync(() =>
                    allowed.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "absent" })))
                .Should().BeOfType<NotFoundException>();

            engine.Starts.Should().BeEmpty();

            var started = await allowed.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = "review",
                BusinessKey = "case-7",
                Variables = new Dictionary<string, string> { ["note"] = "hello" }
            });

            started.AlreadyStarted.Should().BeFalse();
            started.BusinessKey.Should().Be("case-7");
            engine.Starts.Should().ContainSingle();
            engine.Starts[0].TenantId.Should().Be(new ProcessTenantMapper().ToEngineTenantId(tenant));
            engine.Starts[0].Variables.Keys.Should().Contain(["note", "jubeInitiator", "jubeRunAs"]);
        }

        [Fact]
        public async Task RepeatingARequestStartsNothingNewAndAStartThatMayHaveReachedTheEngineIsKeptForTheRetryAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var requestId = Guid.NewGuid();
            var request = new ProcessInstanceStartRequestDto { DefinitionKey = "review", RequestId = requestId };

            var first = await service.StartAsync(request);
            var second = await service.StartAsync(request);

            second.AlreadyStarted.Should().BeTrue();
            second.InstanceId.Should().Be(first.InstanceId);
            engine.Starts.Should().ContainSingle();

            var failing = new RecordingProcessEngine
            {
                StartFailure = new ProcessEngineUnavailableException("down")
            };

            var retryUser = await SeedUserAsync(tenant, 82);
            var failingService = await InstanceServiceAsync(retryUser, failing);
            var retried = new ProcessInstanceStartRequestDto { DefinitionKey = "review", RequestId = Guid.NewGuid() };

            (await Record.ExceptionAsync(() => failingService.StartAsync(retried)))
                .Should().BeOfType<ProcessEngineUnavailableException>();

            await using var dbContext = fx.GetDbContext();

            var unconfirmed = await dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenant && w.StateId == 1 && w.EngineInstanceId == null)
                .ToListAsync();

            unconfirmed.Should()
                .ContainSingle("a start that may have reached the engine is kept so the retry can adopt it");
            unconfirmed[0].DedupKey.Should().NotContain(":abandoned:");

            var healthy = new RecordingProcessEngine();
            var retryService = await InstanceServiceAsync(retryUser, healthy);

            var restarted = await retryService.StartAsync(retried);

            restarted.InstanceId.Should().Be(unconfirmed[0].Id, "the retry settles the row it left behind");
            healthy.Starts.Should().ContainSingle();
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant && w.StateId == 1))
                .Should().Be(2);
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant
                                                             && w.EngineInstanceId == null)).Should().Be(0);
        }

        [Fact]
        public async Task ARetryDoesNotAdoptAnEarlierInstanceOfTheSameProcessForTheSameBusinessKeyAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var down = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };
            var user = await SeedUserAsync(tenant, 82);
            var request = new ProcessInstanceStartRequestDto { DefinitionKey = "review", RequestId = Guid.NewGuid() };

            var downService = await InstanceServiceAsync(user, down);
            _ = await Record.ExceptionAsync(() => downService.StartAsync(request));

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.ProcessInstance.SingleAsync(w => w.TenantRegistryId == tenant
                                                                       && w.EngineInstanceId == null);

            var healthy = new RecordingProcessEngine();
            healthy.Instances.Add(new ProcessInstanceSummary("yesterdays-instance", "review", row.BusinessKey,
                new ProcessTenantMapper().ToEngineTenantId(tenant), "COMPLETED", DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(-1), null));
            healthy.Variables["jubeProcessInstance"] = ProcessVariable.Text(Guid.NewGuid().ToString());

            var started = await (await InstanceServiceAsync(user, healthy)).StartAsync(request);

            healthy.Starts.Should()
                .ContainSingle("the earlier instance belongs to another start and must not stand in for this one");
            started.InstanceId.Should().Be(row.Id);
            (await dbContext.ProcessInstance.SingleAsync(w => w.Id == row.Id)).EngineInstanceId.Should()
                .NotBe("yesterdays-instance");
        }

        [Fact]
        public async Task AStartTheEngineRefusedOutrightIsAbandonedSoItDoesNotBlockTheRetryAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var failing = new RecordingProcessEngine { StartFailure = new InvalidOperationException("rejected") };
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), failing);

            (await Record.ExceptionAsync(() => service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = "review", RequestId = Guid.NewGuid()
            }))).Should().BeOfType<InvalidOperationException>();

            await using var dbContext = fx.GetDbContext();

            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant && w.StateId == 1))
                .Should().Be(0);
            var abandoned = await dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenant && w.StateId == 4).ToListAsync();

            abandoned.Should().ContainSingle().Which.DedupKey.Should().Contain(":abandoned:");
        }

        [Fact]
        public async Task TheSweeperAdoptsAnInstanceTheEngineStartedAbandonsOneItNeverSawAndLeavesRecentOnesAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var down = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), down);

            for (var attempt = 0; attempt < 3; attempt++)
            {
                _ = await Record.ExceptionAsync(() => service.StartAsync(new ProcessInstanceStartRequestDto
                {
                    DefinitionKey = "review", RequestId = Guid.NewGuid()
                }));
            }

            await using var dbContext = fx.GetDbContext();
            var rows = await dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenant && w.EngineInstanceId == null).OrderBy(o => o.Id)
                .ToListAsync();

            rows.Should().HaveCount(3);

            var engine = new RecordingProcessEngine();
            var mapper = new ProcessTenantMapper();
            engine.Instances.Add(new ProcessInstanceSummary("engine-started", "review", rows[0].BusinessKey,
                mapper.ToEngineTenantId(tenant), "ACTIVE", DateTimeOffset.UtcNow, null, null));
            engine.Variables["jubeProcessInstance"] = ProcessVariable.Text(rows[0].Guid.ToString());

            var recent = await new ProcessUnconfirmedInstanceSweeper(dbContext, engine, mapper, tenant, TestLog.NoOp)
                .SweepAsync();

            recent.Settled.Should().Be(0, "a start inside the grace period may still be on its way to the engine");

            var settled = await new ProcessUnconfirmedInstanceSweeper(dbContext, engine, mapper, tenant, TestLog.NoOp,
                TimeSpan.Zero).SweepAsync();

            settled.Settled.Should().Be(3);

            var after = await dbContext.ProcessInstance.Where(w => w.TenantRegistryId == tenant)
                .OrderBy(o => o.Id).ToListAsync();

            after[0].EngineInstanceId.Should().Be("engine-started");
            after[0].StateId.Should().Be(1);
            after[1].StateId.Should().Be(4);
            after[1].EndedNote.Should().Be(ProcessUnconfirmedInstanceSweeper.AbandonedNote);
            after[2].StateId.Should().Be(4);
        }

        [Fact]
        public async Task TheSweeperLeavesAnUnconfirmedInstanceAloneWhileTheEngineCannotBeAskedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var down = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), down);

            _ = await Record.ExceptionAsync(() => service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = "review", RequestId = Guid.NewGuid()
            }));

            await using var dbContext = fx.GetDbContext();
            down.FindFailure = new ProcessEngineUnavailableException("down");

            var settled = await new ProcessUnconfirmedInstanceSweeper(dbContext, down, new ProcessTenantMapper(),
                tenant,
                TestLog.NoOp, TimeSpan.Zero).SweepAsync();

            settled.Settled.Should().Be(0);
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant && w.StateId == 1
                && w.EngineInstanceId == null)).Should().Be(1);
        }

        private async Task<(int Tenant, List<long> Ids)> UnconfirmedRowsAsync(int count)
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var down = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), down);

            _ = await Record.ExceptionAsync(() => service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = "review", RequestId = Guid.NewGuid()
            }));

            await using var dbContext = fx.GetDbContext();
            var template = await dbContext.ProcessInstance.SingleAsync(w => w.TenantRegistryId == tenant
                                                                            && w.EngineInstanceId == null);
            var ids = new List<long> { template.Id };

            for (var i = 1; i < count; i++)
            {
                var guid = Guid.NewGuid();
                template.Guid = guid;
                template.DedupKey = guid.ToString("N");
                ids.Add(await dbContext.InsertWithInt64IdentityAsync(template));
            }

            return (tenant, ids);
        }

        [Fact]
        public async Task TheSweeperSettlesEveryUnconfirmedRowPagingUntilNoneAreLeftAsync()
        {
            var (tenant, ids) = await UnconfirmedRowsAsync(230);
            await using var dbContext = fx.GetDbContext();

            var result = await new ProcessUnconfirmedInstanceSweeper(dbContext, new RecordingProcessEngine(),
                new ProcessTenantMapper(), tenant, TestLog.NoOp, TimeSpan.Zero).SweepAsync();

            result.Settled.Should().Be(230, "a sweep pages on past the first hundred rows");
            result.Exhausted.Should().BeTrue();
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant
                                                             && w.EngineInstanceId == null && w.StateId == 1))
                .Should().Be(0);
            ids.Should().HaveCount(230);
        }

        [Fact]
        public async Task ABoundedSweepContinuesAfterRowsItCouldNotSettleAndWrapsWhenItHasReachedTheEndAsync()
        {
            var (tenant, ids) = await UnconfirmedRowsAsync(120);
            await using var dbContext = fx.GetDbContext();
            var mapper = new ProcessTenantMapper();
            var cursor = new ProcessUnconfirmedSweepCursor();
            var down = new RecordingProcessEngine { FindFailure = new ProcessEngineUnavailableException("down") };
            var healthy = new RecordingProcessEngine();

            var first = await CycleAsync(down);
            first.Settled.Should().Be(0);
            first.Examined.Should().Be(50, "a cycle is bounded");
            first.Exhausted.Should().BeFalse();

            var second = await CycleAsync(healthy);
            second.Settled.Should().Be(50, "rows the first cycle could not settle do not hold up the rows after them");

            var third = await CycleAsync(healthy);
            third.Settled.Should().Be(20);
            third.Exhausted.Should().BeTrue();

            var fourth = await CycleAsync(healthy);
            fourth.Settled.Should().Be(50, "after the end the sweep wraps and settles what was left behind");
            (await dbContext.ProcessInstance.CountAsync(w => w.TenantRegistryId == tenant
                                                             && w.EngineInstanceId == null && w.StateId == 1))
                .Should().Be(0);
            ids.Should().HaveCount(120);

            return;

            async Task<ProcessUnconfirmedSweepResult> CycleAsync(RecordingProcessEngine engine)
            {
                // ReSharper disable once AccessToDisposedClosure
                var result = await new ProcessUnconfirmedInstanceSweeper(dbContext, engine, mapper, tenant,
                    TestLog.NoOp, TimeSpan.Zero, 20, 50).SweepAsync(cursor.After(tenant));
                cursor.Record(tenant, result);

                return result;
            }
        }

        [Fact]
        public async Task StartVariablesAreValidatedAndReservedNamesAreRefusedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), new RecordingProcessEngine());

            foreach (var name in new[] { "jubeInitiator", "caseId", "1bad", "has space", new string('a', 65) })
            {
                (await Record.ExceptionAsync(() => service.StartAsync(new ProcessInstanceStartRequestDto
                    {
                        DefinitionKey = "review",
                        Variables = new Dictionary<string, string> { [name] = "x" }
                    })))
                    .Should().BeOfType<DtoValidationException>(name);
            }

            (await Record.ExceptionAsync(() => service.StartAsync(new ProcessInstanceStartRequestDto
                {
                    DefinitionKey = "review",
                    BusinessKey = new string('k', 101)
                })))
                .Should().BeOfType<DtoValidationException>();
        }

        [Fact]
        public async Task ListingShowsOnlyInstancesTheCallerMayStartAndNeverAnotherTenantsAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "open");
            await SeedProcessAsync(tenant, "restricted", required: [81]);
            await SeedProcessAsync(other, "open");
            var engine = new RecordingProcessEngine();
            var admin = await InstanceServiceAsync(await SeedUserAsync(tenant, 82, 81), engine);
            var plain = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var foreigner = await InstanceServiceAsync(await SeedUserAsync(other, 82), engine);

            await admin.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "open", BusinessKey = "a" });
            await admin.StartAsync(new ProcessInstanceStartRequestDto
                { DefinitionKey = "restricted", BusinessKey = "b" });

            (await admin.ListAsync(null, null)).Select(i => i.BusinessKey).Should().BeEquivalentTo("a", "b");
            (await plain.ListAsync(null, null)).Select(i => i.BusinessKey).Should().BeEquivalentTo("a");
            (await foreigner.ListAsync(null, null)).Should().BeEmpty();

            var listed = await admin.ListAsync("a", null);

            listed.Should().ContainSingle().Which.State.Should().Be("ACTIVE");
        }

        [Fact]
        public async Task ListingStillWorksAndSaysUnknownWhenTheEngineCannotBeAskedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "open");
            var engine = new RecordingProcessEngine();
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);

            await service.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "open" });
            engine.FindFailure = new ProcessEngineUnavailableException("down");

            (await service.ListAsync(null, null)).Should().ContainSingle().Which.State.Should().Be("UNKNOWN");
        }

        [Fact]
        public async Task AHookCanOnlyNameAnApprovedProcessAndOnlyVariablesTheEventExposesAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedProcessAsync(tenant, "draft", approved: false);
            var hooks = await HookServiceAsync(await SeedUserAsync(tenant, 85));
            var workflow = await SeedHookWorkflowAsync(tenant);

            (await Record.ExceptionAsync(() => hooks.SaveAsync(Hook("draft")))).Should().BeOfType<ConflictException>();
            (await Record.ExceptionAsync(() => hooks.SaveAsync(Hook("absent")))).Should()
                .BeOfType<DtoValidationException>();

            var withSecret = Hook("review");
            withSecret.VariableMapping = new Dictionary<string, string> { ["x"] = "password" };

            (await Record.ExceptionAsync(() => hooks.SaveAsync(withSecret))).Should().BeOfType<DtoValidationException>(
                "only variables the event declares can be mapped");

            var noMessage = Hook("review");
            noMessage.Mode = 2;

            (await Record.ExceptionAsync(() => hooks.SaveAsync(noMessage))).Should().BeOfType<DtoValidationException>();

            var saved = await hooks.SaveAsync(Hook("review"));

            saved.Id.Should().BeGreaterThan(0);
            (await hooks.ListAsync()).Should().ContainSingle().Which.Name.Should().Be("On create");

            saved.Name = "Renamed";
            (await hooks.SaveAsync(saved)).Name.Should().Be("Renamed");

            await hooks.DeleteAsync(saved.Id);
            (await hooks.ListAsync()).Should().BeEmpty();

            return;

            ProcessHookDto Hook(string key) => new()
            {
                Name = "On create",
                EventKind = (int)ProcessEventKind.CaseCreated,
                ScopeId = workflow,
                DefinitionKey = key
            };
        }

        [Fact]
        public async Task HooksNeedTheirOwnPermissionAndNeverCrossTenantsAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");

            var none = await HookServiceAsync(await SeedUserAsync(tenant, 82));

            (await Record.ExceptionAsync(() => none.ListAsync())).Should().BeOfType<ForbiddenException>();

            var saved = await (await HookServiceAsync(await SeedUserAsync(tenant, 85))).SaveAsync(new ProcessHookDto
            {
                Name = "h",
                EventKind = 1,
                ScopeId = await SeedHookWorkflowAsync(tenant),
                DefinitionKey = "review"
            });

            var foreign = await HookServiceAsync(await SeedUserAsync(other, 85));

            (await foreign.ListAsync()).Should().BeEmpty();
            (await Record.ExceptionAsync(() => foreign.GetAsync(saved.Id))).Should().BeOfType<NotFoundException>();
            (await Record.ExceptionAsync(() => foreign.DeleteAsync(saved.Id))).Should().BeOfType<NotFoundException>();
        }

        [Fact]
        public async Task AnEventIsWrittenWithOnlyTheVariablesItDeclaresAndReachesTheHookAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review", mapping: "{\"theCase\":\"caseId\"}");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-9", new Dictionary<string, object?>
            {
                ["caseId"] = 9L,
                ["undeclared"] = "must not travel"
            });

            await using var dbContext = fx.GetDbContext();
            var stored = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            stored.VariablesJson.Should().Contain("caseId").And.NotContain("undeclared");

            var result = await Drainer(dbContext, engine).DrainOnceAsync(10);

            result.Done.Should().Be(1);
            engine.Starts.Should().ContainSingle();
            engine.Starts[0].BusinessKey.Should().Be("case-9");
            engine.Starts[0].Variables["theCase"].Raw.Should().Be("9");
            engine.Starts[0].Variables.Keys.Should().NotContain("caseId");

            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            row.StatusId.Should().Be((short)ProcessOutboxStatus.Done);
            row.HooksMatched.Should().Be(1);
            row.HooksFired.Should().Be(1);
        }

        [Fact]
        public async Task ARepeatedEventForTheSameBusinessKeyStartsOneInstanceAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1");
            await EmitAsync(tenant, "case-1");
            await EmitAsync(tenant, "case-2");

            await using var dbContext = fx.GetDbContext();
            var result = await Drainer(dbContext, engine).DrainOnceAsync(10);

            result.Done.Should().Be(3);
            engine.Starts.Select(s => s.BusinessKey).Should().BeEquivalentTo("case-1", "case-2");
        }

        [Fact]
        public async Task EventsCausedByAProcessStepAreIgnoredUnlessTheHookIsReEntrantAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1", origin: "instance-123");

            await using var dbContext = fx.GetDbContext();

            await Drainer(dbContext, engine).DrainOnceAsync(10);

            engine.Starts.Should().BeEmpty("a process must not restart itself through its own side effects");

            await dbContext.ProcessHook.Where(w => w.TenantRegistryId == tenant)
                .Set(s => s.ReEntrant, true).UpdateAsync();

            await EmitAsync(tenant, "case-1", origin: "instance-123");
            await Drainer(dbContext, engine).DrainOnceAsync(10);

            engine.Starts.Should().ContainSingle();
        }

        [Fact]
        public async Task DisabledScopedAndOtherTenantHooksDoNotFireAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedProcessAsync(other, "review");
            await SeedHookAsync(tenant, "review", enabled: false);
            await SeedHookAsync(tenant, "review", scopeId: 5);
            await SeedHookAsync(other, "review");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1", scopeId: 6);

            await using var dbContext = fx.GetDbContext();
            var result = await Drainer(dbContext, engine).DrainOnceAsync(10);

            result.Done.Should().Be(1);
            engine.Starts.Should().BeEmpty();
            (await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant)).HooksMatched.Should().Be(0);
        }

        [Fact]
        public async Task AnEngineOutageDefersTheEventWithoutSpendingAttemptsAndItFiresOnRecoveryAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review");
            var engine = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };

            await EmitAsync(tenant, "case-1");

            await using var dbContext = fx.GetDbContext();
            var down = await Drainer(dbContext, engine).DrainOnceAsync(10);

            down.Retried.Should().Be(1);

            var row = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            row.StatusId.Should().Be((short)ProcessOutboxStatus.Pending);
            row.Attempts.Should().Be(0, "an outage is not the event's fault");
            row.ReasonCode.Should().Be("EngineUnavailable");
            row.NextAttemptDate.Should().BeAfter(DateTime.UtcNow);

            engine.StartFailure = null;

            await dbContext.ProcessOutbox.Where(w => w.Id == row.Id)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Done.Should().Be(1);
            engine.Starts.Should().ContainSingle();
        }

        [Fact]
        public async Task ARepeatedlyFailingEventBacksOffAndEndsDeadWithAReasonCodeAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review", approved: false);
            await SeedHookAsync(tenant, "review");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1");

            await using var dbContext = fx.GetDbContext();

            for (var attempt = 1; attempt < ProcessOutboxDrainer.MaximumAttempts; attempt++)
            {
                (await Drainer(dbContext, engine).DrainOnceAsync(10)).Retried.Should().Be(1);

                var pending = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

                pending.Attempts.Should().Be(attempt);
                pending.ReasonCode.Should().Be("NotApproved");

                await dbContext.ProcessOutbox.Where(w => w.Id == pending.Id)
                    .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();
            }

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Dead.Should().Be(1);

            var dead = await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant);

            dead.StatusId.Should().Be((short)ProcessOutboxStatus.Dead);
            dead.ReasonCode.Should().Be("NotApproved");
            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Claimed.Should().Be(0);
        }

        [Fact]
        public async Task TheStartRateAndConcurrentInstanceCapsDeferInsteadOfDroppingAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var hookId = await SeedHookAsync(tenant, "review", maxStartsPerMinute: 1, dedupePerBusinessKey: false);
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1");
            await EmitAsync(tenant, "case-2");

            await using var dbContext = fx.GetDbContext();
            var result = await Drainer(dbContext, engine).DrainOnceAsync(10);

            result.Done.Should().Be(1);
            result.Deferred.Should().Be(1);
            engine.Starts.Should().ContainSingle();

            var waiting = await dbContext.ProcessOutbox.SingleAsync(w =>
                w.TenantRegistryId == tenant && w.StatusId == (short)ProcessOutboxStatus.Pending);

            waiting.ReasonCode.Should().Be("CapacityLimit");

            await dbContext.ProcessHook.Where(w => w.Id == hookId)
                .Set(s => s.MaxStartsPerMinute, 100).Set(s => s.MaxConcurrentInstances, 1).UpdateAsync();
            await dbContext.ProcessOutbox.Where(w => w.Id == waiting.Id)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow.AddSeconds(-1)).UpdateAsync();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Deferred.Should().Be(1,
                "one instance is already running and the cap is one");
            engine.Starts.Should().ContainSingle();
        }

        [Fact]
        public async Task ACorrelatingHookDeliversTheMessageAndSkipsQuietlyWhenNothingIsWaitingAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review", mode: ProcessHookMode.Correlate, messageName: "case.closed");
            var engine = new RecordingProcessEngine { CorrelationMatches = false };

            await EmitAsync(tenant, "case-1");

            await using var dbContext = fx.GetDbContext();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Done.Should().Be(1);

            engine.Correlations.Should().ContainSingle().Which.Should().Be(("case.closed", "case-1"));
            engine.Starts.Should().BeEmpty();
            (await dbContext.ProcessOutbox.SingleAsync(w => w.TenantRegistryId == tenant)).HooksFired.Should().Be(0);
        }

        [FactIfRestrictedApplicationRole]
        public async Task
            ACorrelatedMessageAndAHookStartAnnounceTheProcessChangesOnTheCaseAndAMissAnnouncesNothingAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review", mode: ProcessHookMode.Correlate, messageName: "case.closed");
            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.Zero, settle: TimeSpan.Zero);

            await EmitAsync(tenant, "4812");

            await using (var dbContext = fx.GetApplicationDbContext())
            {
                (await Drainer(dbContext, new RecordingProcessEngine { CorrelationMatches = false }, announcer)
                    .DrainOnceAsync(10)).Done.Should().Be(1);
            }

            bus.Events.Should().BeEmpty("the message found nothing waiting, so no process moved");

            await EmitAsync(tenant, "4812");

            await using (var dbContext = fx.GetApplicationDbContext())
            {
                (await Drainer(dbContext, new RecordingProcessEngine(), announcer).DrainOnceAsync(10)).Done.Should()
                    .Be(1);
            }

            foreach (var change in new[] { "ProcessTask", "ProcessInstance", "ProcessSearch" }
                         .Select(area => bus.Of(area).Should().ContainSingle().Which))
            {
                change.TenantRegistryId.Should().Be(tenant);
                change.EntityId.Should().Be(4812);
            }
        }

        [Fact]
        public async Task ARowAbandonedMidProcessingIsPickedUpAgainOnceItsLeaseExpiresAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review");
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1");

            await using var dbContext = fx.GetDbContext();

            var claimed = await new ProcessOutboxRepository(dbContext)
                .ClaimBatchAsync(10, TimeSpan.FromMinutes(5));

            claimed.Should().ContainSingle();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Claimed.Should().Be(0,
                "a live lease means another worker owns the row");

            await dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == tenant)
                .Set(s => s.LockedUntilDate, DateTime.UtcNow.AddMinutes(-1)).UpdateAsync();

            (await Drainer(dbContext, engine).DrainOnceAsync(10)).Done.Should().Be(1);
        }

        [Fact]
        public async Task TheDetailJoinsTheDiagramEngineHistoryIncidentsLedgerAndVariablesWithoutBookkeepingAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var starter = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var started = await starter.StartAsync(new ProcessInstanceStartRequestDto
                { DefinitionKey = "review", BusinessKey = "c1" });
            var engineId = engine.Instances.Single().Id;

            engine.Activities.Add(new ActivityHistoryItem("Task_1", "Score", "serviceTask", false,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow, null, null));
            engine.Incidents.Add(new ProcessIncident("inc-1", "failedExternalTask", "boom", "Task_2", "ext-9",
                DateTimeOffset.UtcNow, true));
            engine.Variables["score"] = ProcessVariable.Integer(7);
            engine.Variables["jubeInitiator"] = ProcessVariable.Text("hidden");
            engine.Variables["note"] = ProcessVariable.Text(new string('x', 600) is var s ? s[..500] : s);

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new ProcessStepLedger
                {
                    TenantRegistryId = tenant,
                    ExternalTaskId = "ext-1",
                    Topic = "jube.agent.process-operations",
                    ProcessInstanceId = engineId,
                    DefinitionKey = "review",
                    ActivityId = "Task_1",
                    StatusId = 2,
                    Attempts = 1,
                    StartedDate = DateTime.UtcNow
                });
            }

            var reader = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var detail = await reader.GetAsync(started.InstanceId);

            detail.DiagramXml.Should().Be("<x/>");
            detail.VersionNumber.Should().Be(1);
            detail.EngineReachable.Should().BeTrue();
            detail.Instance.State.Should().Be("ACTIVE");
            detail.Activities.Should().ContainSingle().Which.ActivityId.Should().Be("Task_1");
            detail.Variables.Select(v => v.Name).Should().Equal("note", "score");
            detail.Steps.Should().ContainSingle().Which.CorrelationId.Should().Be($"process:{engineId}:ext-1");
            detail.Incidents.Should().ContainSingle().Which.CanRetry.Should().BeFalse("retry needs permission 84");

            var admin = await InstanceServiceAsync(await SeedUserAsync(tenant, 82, 84), engine);

            (await admin.GetAsync(started.InstanceId)).Incidents.Single().CanRetry.Should().BeTrue();
        }

        [Fact]
        public async Task AnInstanceOfAProcessTheCallerMayNotStartOrOfAnotherTenantIsNotFoundAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "restricted", required: [81]);
            var engine = new RecordingProcessEngine();
            var owner = await InstanceServiceAsync(await SeedUserAsync(tenant, 82, 81), engine);
            var started = await owner.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "restricted" });

            var plain = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var foreigner = await InstanceServiceAsync(await SeedUserAsync(other, 82), engine);

            (await Record.ExceptionAsync(() => plain.GetAsync(started.InstanceId))).Should()
                .BeOfType<NotFoundException>();
            (await Record.ExceptionAsync(() => foreigner.GetAsync(started.InstanceId))).Should()
                .BeOfType<NotFoundException>();
            (await Record.ExceptionAsync(() => plain.GetAsync(long.MaxValue))).Should().BeOfType<NotFoundException>();
        }

        [Fact]
        public async Task TheDetailStillReturnsWhatJubeKnowsWhenTheEngineCannotBeAskedAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var service = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var started = await service.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "review" });

            engine.FindFailure = new ProcessEngineUnavailableException("down");

            var detail = await service.GetAsync(started.InstanceId);

            detail.EngineReachable.Should().BeFalse();
            detail.DiagramXml.Should().Be("<x/>");
            detail.Activities.Should().BeEmpty();
        }

        [Fact]
        public async Task RetryNeedsPermission84AnOpenIncidentOnAFailedStepAndSetsTheEnginesRetriesAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            var engine = new RecordingProcessEngine();
            var starter = await InstanceServiceAsync(await SeedUserAsync(tenant, 82), engine);
            var started = await starter.StartAsync(new ProcessInstanceStartRequestDto { DefinitionKey = "review" });

            engine.Incidents.Add(new ProcessIncident("open", "failedExternalTask", null, "T", "ext-1", null, true));
            engine.Incidents.Add(new ProcessIncident("resolved", "failedExternalTask", null, "T", "ext-2", null,
                false));
            engine.Incidents.Add(new ProcessIncident("noTask", "failedJob", null, "T", null, null, true));

            (await Record.ExceptionAsync(() => starter.RetryIncidentAsync(started.InstanceId, "open")))
                .Should().BeOfType<ForbiddenException>();

            var admin = await InstanceServiceAsync(await SeedUserAsync(tenant, 82, 84), engine);

            await admin.RetryIncidentAsync(started.InstanceId, "open");

            engine.RetrySets.Should().ContainSingle().Which.Should()
                .Be(("ext-1", ProcessInstanceService.RetryAttempts));

            (await Record.ExceptionAsync(() => admin.RetryIncidentAsync(started.InstanceId, "resolved")))
                .Should().BeOfType<ConflictException>();
            (await Record.ExceptionAsync(() => admin.RetryIncidentAsync(started.InstanceId, "noTask")))
                .Should().BeOfType<ConflictException>();
            (await Record.ExceptionAsync(() => admin.RetryIncidentAsync(started.InstanceId, "absent")))
                .Should().BeOfType<NotFoundException>();
            engine.RetrySets.Should().ContainSingle();
        }

        private readonly List<int> formWorkflowIds = [];
        private readonly List<int> hookModelIds = [];

        private async Task<int> SeedHookWorkflowAsync(int tenant)
        {
            await using var dbContext = fx.GetDbContext();

            var modelId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Guid = Guid.NewGuid(),
                Name = DatabaseFixture.Prefix + "HostHookModel",
                TenantRegistryId = tenant,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            hookModelIds.Add(modelId);

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = Guid.NewGuid(),
                Name = DatabaseFixture.Prefix + "HostHookWorkflow",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            formWorkflowIds.Add(workflowId);

            return workflowId;
        }

        private async Task<(Guid Form, Guid Macro, Guid Status)> SeedEntitiesAsync(int tenant)
        {
            await using var dbContext = fx.GetDbContext();

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = Guid.NewGuid(),
                Name = DatabaseFixture.Prefix + "HostWorkflow",
                TenantRegistryId = tenant,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            formWorkflowIds.Add(workflowId);

            var form = Guid.NewGuid();
            var macro = Guid.NewGuid();
            var status = Guid.NewGuid();

            await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowForm
            {
                Guid = form,
                CaseWorkflowId = workflowId,
                Name = "Form",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Html = "<div/>",
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowMacro
            {
                Guid = macro,
                CaseWorkflowId = workflowId,
                Name = "Macro",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Guid = status,
                CaseWorkflowId = workflowId,
                Name = "Review",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = 2,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            return (form, macro, status);
        }

        private async Task<ProcessBindingService> BindingServiceAsync(int tenant)
        {
            return await ProcessBindingService.CreateAsync(Track(fx.GetApplicationDbContext()),
                await SeedUserAsync(tenant, 85),
                TestLog.NoOp, localizers, new NullServiceChangeBus());
        }

        private async Task EmitUseAsync(int tenant, ProcessEventKind kind, string businessKey,
            Dictionary<string, object?> variables, string? origin = null)
        {
            await using var dbContext = fx.GetDbContext();

            await new ProcessOutboxEventSink(dbContext).EmitAsync(new ProcessEvent(tenant, kind, null, businessKey,
                variables, "someone", origin, Guid.NewGuid()));
        }

        private async Task SeedEventHookAsync(int tenant, string definitionKey, ProcessEventKind kind)
        {
            await using var dbContext = fx.GetDbContext();

            await new ProcessHookRepository(dbContext, tenant, DatabaseFixture.Prefix).InsertAsync(new ProcessHook
            {
                Name = "event hook",
                EventKindId = (short)kind,
                ModeId = (short)ProcessHookMode.Start,
                DefinitionKey = definitionKey,
                Enabled = true,
                DedupePerBusinessKey = true,
                MaxStartsPerMinute = 1000,
                MaxConcurrentInstances = 1000
            });
        }

        [Fact]
        public async Task AFormBoundProcessRunsOncePerSubmissionOfThatFormOnlyAndOrdinaryHooksAreUnchangedAsync()
        {
            var tenant = await SeedTenantAsync();
            var (formA, _, _) = await SeedEntitiesAsync(tenant);
            var (formB, _, _) = await SeedEntitiesAsync(tenant);

            await SeedProcessAsync(tenant, "procA");
            await SeedProcessAsync(tenant, "procB");
            await SeedProcessAsync(tenant, "procAny");

            var bindings = await BindingServiceAsync(tenant);

            await bindings.SaveAsync(new ProcessBindingDto
                { EntityKind = 1, EntityGuid = formA, DefinitionKey = "procA" });
            await bindings.SaveAsync(new ProcessBindingDto
                { EntityKind = 1, EntityGuid = formB, DefinitionKey = "procB" });
            await SeedEventHookAsync(tenant, "procAny", ProcessEventKind.CaseFormSubmitted);

            await EmitUseAsync(tenant, ProcessEventKind.CaseFormSubmitted, "42", Variables());
            await EmitUseAsync(tenant, ProcessEventKind.CaseFormSubmitted, "42", Variables());

            var engine = new RecordingProcessEngine();
            await using var dbContext = fx.GetDbContext();

            await Drainer(dbContext, engine).DrainOnceAsync(10);

            engine.Starts.Count(r => r.DefinitionKey == "procA").Should().Be(2,
                "each submission of the bound form starts its own process");
            engine.Starts.Count(r => r.DefinitionKey == "procB").Should().Be(0, "it belongs to a different form");
            engine.Starts.Count(r => r.DefinitionKey == "procAny").Should().Be(1,
                "an ordinary event hook is unchanged and still starts one per case");
            engine.Starts.First(r => r.DefinitionKey == "procA").Variables.Keys.Should().Contain("caseId",
                "with no mapping given the process receives every variable the event declares");

            return;

            Dictionary<string, object?> Variables() => new()
            {
                ["caseId"] = 42L,
                ["formGuid"] = formA.ToString(),
                ["formEntryId"] = 1L
            };
        }

        [Fact]
        public async Task AMacroAndAStatusStartTheirProcessesAndADisabledBindingStartsNothingAsync()
        {
            var tenant = await SeedTenantAsync();
            var (_, macro, status) = await SeedEntitiesAsync(tenant);

            await SeedProcessAsync(tenant, "onMacro");
            await SeedProcessAsync(tenant, "onStatus");
            await SeedProcessAsync(tenant, "off");

            var bindings = await BindingServiceAsync(tenant);

            await bindings.SaveAsync(new ProcessBindingDto
                { EntityKind = 2, EntityGuid = macro, DefinitionKey = "onMacro" });
            await bindings.SaveAsync(new ProcessBindingDto
                { EntityKind = 3, EntityGuid = status, DefinitionKey = "onStatus" });

            await EmitUseAsync(tenant, ProcessEventKind.CaseMacroRun, "7",
                new Dictionary<string, object?>
                    { ["caseId"] = 7L, ["macroGuid"] = macro.ToString(), ["macroName"] = "Macro" });
            await EmitUseAsync(tenant, ProcessEventKind.CaseStatusChanged, "7",
                new Dictionary<string, object?>
                    { ["caseId"] = 7L, ["statusGuid"] = status.ToString(), ["status"] = "Review" });
            await EmitUseAsync(tenant, ProcessEventKind.CaseStatusChanged, "8",
                new Dictionary<string, object?>
                    { ["caseId"] = 8L, ["statusGuid"] = Guid.NewGuid().ToString(), ["status"] = "Other" });

            var engine = new RecordingProcessEngine();
            await using (var dbContext = fx.GetDbContext())
            {
                await Drainer(dbContext, engine).DrainOnceAsync(10);
            }

            engine.Starts.Select(r => r.DefinitionKey).Should().BeEquivalentTo("onMacro", "onStatus");

            await bindings.SaveAsync(new ProcessBindingDto
            {
                EntityKind = 3,
                EntityGuid = status,
                DefinitionKey = "off",
                Enabled = false
            });

            await EmitUseAsync(tenant, ProcessEventKind.CaseStatusChanged, "9",
                new Dictionary<string, object?> { ["caseId"] = 9L, ["statusGuid"] = status.ToString() });

            await using var again = fx.GetDbContext();
            await Drainer(again, engine).DrainOnceAsync(10);

            engine.Starts.Should().HaveCount(2, "a disabled binding starts nothing");
        }

        [Fact]
        public async Task AUseOfAnEntityCausedByAProcessStartsNothingUnlessTheBindingIsReEntrantAsync()
        {
            var tenant = await SeedTenantAsync();
            var (formG, _, _) = await SeedEntitiesAsync(tenant);
            var (formC, _, _) = await SeedEntitiesAsync(tenant);

            await SeedProcessAsync(tenant, "guarded");
            await SeedProcessAsync(tenant, "cyclic");

            var bindings = await BindingServiceAsync(tenant);

            await bindings.SaveAsync(new ProcessBindingDto
                { EntityKind = 1, EntityGuid = formG, DefinitionKey = "guarded" });
            await bindings.SaveAsync(new ProcessBindingDto
            {
                EntityKind = 1,
                EntityGuid = formC,
                DefinitionKey = "cyclic",
                ReEntrant = true
            });

            foreach (var form in new[] { formG, formC })
            {
                await EmitUseAsync(tenant, ProcessEventKind.CaseFormSubmitted, "42",
                    new Dictionary<string, object?> { ["caseId"] = 42L, ["formGuid"] = form.ToString() },
                    origin: "engine-instance-1");
            }

            var engine = new RecordingProcessEngine();
            await using var dbContext = fx.GetDbContext();

            await Drainer(dbContext, engine).DrainOnceAsync(10);

            engine.Starts.Select(r => r.DefinitionKey).Should().Equal("cyclic");
        }

        [Fact]
        public async Task ABindingIsValidatedAgainstTheTenantsEntitiesAndApprovedProcessesAndManagesItsHookAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            var (form, _, _) = await SeedEntitiesAsync(tenant);
            var (foreign, _, _) = await SeedEntitiesAsync(other);

            await SeedProcessAsync(tenant, "review");
            await SeedProcessAsync(tenant, "draft", approved: false);

            var bindings = await BindingServiceAsync(tenant);

            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(foreign)))).Should()
                .BeOfType<DtoValidationException>(
                    "another tenant's form must not be nameable");
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(Guid.NewGuid())))).Should()
                .BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(form, kind: 9)))).Should()
                .BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(form, mode: 2)))).Should()
                .BeOfType<DtoValidationException>(
                    "a process that decides is not available yet");
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(form, "draft")))).Should()
                .BeOfType<ConflictException>();
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(form, "absent")))).Should()
                .BeOfType<DtoValidationException>();

            var saved = await bindings.SaveAsync(Binding(form));

            saved.EntityName.Should().Contain("Form");
            (await bindings.GetAsync(1, form, 0))!.DefinitionKey.Should().Be("review");

            var again = await bindings.SaveAsync(Binding(form));

            again.Id.Should().Be(saved.Id, "one binding per entity: saving again updates it");

            await using (var dbContext = fx.GetDbContext())
            {
                var hooks = await dbContext.ProcessHook.Where(w => w.TenantRegistryId == tenant).ToListAsync();

                hooks.Should().ContainSingle().Which.BindingId.Should().Be(saved.Id);
            }

            var hookService = await HookServiceAsync(await SeedUserAsync(tenant, 85));
            var managed = (await hookService.ListAsync()).Should().ContainSingle().Which;

            managed.ManagedByBinding.Should().BeTrue();
            (await Record.ExceptionAsync(() => hookService.DeleteAsync(managed.Id))).Should()
                .BeOfType<ConflictException>();

            managed.Name = "renamed";
            (await Record.ExceptionAsync(() => hookService.SaveAsync(managed))).Should().BeOfType<ConflictException>();

            (await bindings.DeleteAsync(1, form, 0)).Should().BeTrue();
            (await bindings.GetAsync(1, form, 0)).Should().BeNull();
            (await hookService.ListAsync()).Should().BeEmpty("removing the binding removes the hook it managed");

            (await (await BindingServiceAsync(other)).ListAsync()).Should().BeEmpty();

            return;

            ProcessBindingDto Binding(Guid guid, string key = "review", int kind = 1, int mode = 1) =>
                new() { EntityKind = kind, EntityGuid = guid, DefinitionKey = key, Mode = mode };
        }

        [Fact]
        public async Task AnEngineOutageWritesOneWarnForTheTenantAndNotOneForEveryEventAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review");
            var engine = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };

            await EmitAsync(tenant, "case-1");
            await EmitAsync(tenant, "case-2");

            await using var dbContext = fx.GetDbContext();
            var log = new TestLog();

            var result = await new ProcessOutboxDrainer(dbContext, engine, new ProcessTenantMapper(), log)
                .DrainOnceAsync(10);

            result.Retried.Should().Be(2);

            var warnings = log.Entries.Where(e => e.Level == "WARN" && e.Message.Contains("EngineUnavailable")
                                                                    && e.Message.Contains($"tenant {tenant} "))
                .ToList();

            warnings.Should().ContainSingle("an outage must leave a trace without a line per event per retry");
            warnings[0].Exception.Should().BeOfType<ProcessEngineUnavailableException>();
        }

        [Fact]
        public async Task ACapacityDeferralWritesAWarnNamingTheReasonAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "review");
            await SeedHookAsync(tenant, "review", maxStartsPerMinute: 1, dedupePerBusinessKey: false);
            var engine = new RecordingProcessEngine();

            await EmitAsync(tenant, "case-1");
            await EmitAsync(tenant, "case-2");

            await using var dbContext = fx.GetDbContext();
            var log = new TestLog();

            var result = await new ProcessOutboxDrainer(dbContext, engine, new ProcessTenantMapper(), log)
                .DrainOnceAsync(10);

            result.Deferred.Should().Be(1);

            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("CapacityLimit")
                                                                      && e.Message.Contains($"tenant {tenant} "));
        }

        private static ProcessOutboxDrainer Drainer(
            DbContext dbContext, RecordingProcessEngine engine, ProcessChangeAnnouncer? announcer = null)
        {
            return new ProcessOutboxDrainer(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp, announcer);
        }

        private async Task EmitAsync(int tenant, string businessKey,
            IReadOnlyDictionary<string, object?>? variables = null,
            string? origin = null, int? scopeId = null)
        {
            await using var dbContext = fx.GetDbContext();

            await new ProcessOutboxEventSink(dbContext).EmitAsync(new ProcessEvent(tenant,
                ProcessEventKind.CaseCreated, scopeId, businessKey, variables ?? new Dictionary<string, object?>(),
                "someone", origin, Guid.NewGuid()));
        }

        private Task<ProcessInstanceService> InstanceServiceAsync(string userName, RecordingProcessEngine engine)
        {
            return ProcessInstanceService.CreateAsync(Track(fx.GetApplicationDbContext()), userName, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper());
        }

        private Task<ProcessHookService> HookServiceAsync(string userName)
        {
            return ProcessHookService.CreateAsync(Track(fx.GetApplicationDbContext()), userName, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        private async Task SeedProcessAsync(int tenant, string key, bool approved = true, int[]? required = null)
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
                    RequiredPermissionsJson = Newtonsoft.Json.JsonConvert.SerializeObject(required ?? [])
                });
        }

        private async Task<int> SeedHookAsync(
            int tenant, string definitionKey, string? mapping = null, bool enabled = true, int? scopeId = null,
            int maxStartsPerMinute = 1000, bool dedupePerBusinessKey = true,
            ProcessHookMode mode = ProcessHookMode.Start, string? messageName = null)
        {
            await using var dbContext = fx.GetDbContext();

            var hook = await new ProcessHookRepository(dbContext, tenant, DatabaseFixture.Prefix).InsertAsync(
                new ProcessHook
                {
                    Name = "hook",
                    EventKindId = (short)ProcessEventKind.CaseCreated,
                    ScopeId = scopeId,
                    ModeId = (short)mode,
                    DefinitionKey = definitionKey,
                    MessageName = messageName,
                    VariableMappingJson = mapping,
                    Enabled = enabled,
                    DedupePerBusinessKey = dedupePerBusinessKey,
                    MaxStartsPerMinute = maxStartsPerMinute,
                    MaxConcurrentInstances = 1000
                });

            return hook.Id;
        }

        [Fact]
        public async Task AnOutboxEventAnotherDrainerNowHoldsCannotBeSettledByTheDrainerThatLostItsLeaseAsync()
        {
            var tenant = await SeedTenantAsync();
            await using var dbContext = fx.GetDbContext();
            var repository = new ProcessOutboxRepository(dbContext);

            var id = await repository.InsertAsync(new ProcessOutbox
            {
                TenantRegistryId = tenant,
                EventKindId = 1,
                BusinessKey = "lease-1",
                CorrelationId = Guid.NewGuid()
            });

            var first = (await repository.ClaimBatchAsync(100, TimeSpan.FromMinutes(2))).Single(w => w.Id == id);
            var firstLease = first.LockedUntilDate;

            (await repository.ClaimBatchAsync(100, TimeSpan.FromMinutes(2))).Should().NotContain(w => w.Id == id,
                "a row whose lease is still running is not claimable");

            await dbContext.ProcessOutbox.Where(w => w.Id == id)
                .Set(s => s.LockedUntilDate, DateTime.UtcNow.AddSeconds(-5)).UpdateAsync();

            var second = (await repository.ClaimBatchAsync(100, TimeSpan.FromMinutes(2))).Single(w => w.Id == id);

            second.LockedUntilDate.Should().NotBe(firstLease);

            (await repository.CompleteAsync(id, firstLease, 1, 1)).Should().Be(0,
                "the drainer that lost the lease must not settle the row");

            (await repository.RetryAsync(id, firstLease, 1, DateTime.UtcNow, "Late")).Should().Be(0);
            (await repository.CompleteAsync(id, second.LockedUntilDate, 1, 1)).Should().Be(1);
            (await repository.RetryAsync(id, firstLease, 2, DateTime.UtcNow, "Late")).Should().Be(0,
                "a row already Done must not be sent back to Pending by the slower drainer");

            (await dbContext.ProcessOutbox.SingleAsync(w => w.Id == id)).StatusId.Should()
                .Be((short)ProcessOutboxStatus.Done);
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcessHost{Guid.NewGuid():N}"[..48],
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
                Name = $"{DatabaseFixture.Prefix}HostRole{suffix}",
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

            var userName = $"{DatabaseFixture.Prefix}HostUser{suffix}";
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