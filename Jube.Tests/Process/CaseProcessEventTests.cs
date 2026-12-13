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
using Jube.Data.Context;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseProcessEventTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<DbContext> opened = [];
        private static readonly DateTime start = new(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);

        private readonly List<int> caseIds = [];
        private readonly List<int> statusIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<int> workflowIds = [];
        private readonly List<int> modelIds = [];

        private DbContext Track(DbContext context)
        {
            opened.Add(context);

            return context;
        }

        public Task InitializeAsync()
        {
            ProcessEventEmitter.Enable(true);

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            ProcessEventEmitter.Enable(false);

            await using var dbContext = fx.GetDbContext();

            await dbContext.ProcessEmission.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
            await dbContext.ProcessOutbox.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            await dbContext.GetTable<CaseStatusTransition>().Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();
            await dbContext.CaseChecklistItem.Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();
            await dbContext.Case.Where(w => caseIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflowStatus.Where(w => statusIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        [Fact]
        public async Task ACreatedCaseEmitsOneEventScopedToItsWorkflowWithTheVariablesTheEventDeclaresAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);

            var row = (await OutboxAsync(world)).Should().ContainSingle().Which;
            var variables = JObject.Parse(row.VariablesJson);

            row.EventKindId.Should().Be((short)ProcessEventKind.CaseCreated);
            row.ScopeId.Should().Be(world.WorkflowId);
            row.BusinessKey.Should().Be(world.CaseId.ToString());
            row.OriginProcessInstanceId.Should().BeNull();
            variables["caseId"]!.Value<long>().Should().Be(world.CaseId);
            variables["status"]!.Value<string>().Should().Be("Open");
            variables["priority"]!.Value<long>().Should().Be(3);
            variables.Property("changedByEngine").Should().BeNull("a creation is not a change");
        }

        [Fact]
        public async Task AStatusChangeEmitsAnEventNamingBothStatusesAndWhetherTheEngineMadeItAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.ReviewGuid,
                CaseTransitionEnterReason.StatusChanged, "alice", start.AddMinutes(1));
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Escalated, "Automation", start.AddMinutes(2));
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.ReviewGuid,
                CaseTransitionEnterReason.StatusChanged, null, start.AddMinutes(3));

            var changes = (await OutboxAsync(world))
                .Where(r => r.EventKindId == (short)ProcessEventKind.CaseStatusChanged)
                .OrderBy(r => r.Id).Select(r => JObject.Parse(r.VariablesJson)).ToList();

            changes.Should().HaveCount(3);
            changes[0]["status"]!.Value<string>().Should().Be("Review");
            changes[0]["previousStatus"]!.Value<string>().Should().Be("Open");
            changes[0]["changedByEngine"]!.Value<bool>().Should().BeFalse();
            changes[1]["changedByEngine"]!.Value<bool>().Should().BeTrue("an escalation is the engine's");
            changes[2]["changedByEngine"]!.Value<bool>().Should().BeTrue("no user means the engine");
        }

        [Fact]
        public async Task EnteringTheStatusTheCaseIsAlreadyInEmitsNothingFurtherAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.StatusChanged, "alice", start.AddMinutes(5));

            (await OutboxAsync(world)).Should().ContainSingle();
        }

        [Fact]
        public async Task ClosingACaseWithAnOpenStayEmitsAClosedEventWithTheCloseReasonAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.Case.Where(w => w.Id == world.CaseId).Set(s => s.ClosedStatusId, (byte?)1)
                    .UpdateAsync();
            }

            await repository.CloseAsync(world.CaseId, start.AddHours(1), "alice");
            await repository.CloseAsync(world.CaseId, start.AddHours(2), "alice");

            var closed = (await OutboxAsync(world)).Where(r => r.EventKindId == (short)ProcessEventKind.CaseClosed)
                .Should().ContainSingle("the second close had no open stay to end").Which;

            var variables = JObject.Parse(closed.VariablesJson);

            variables["closeReason"]!.Value<long>().Should().Be(1);
            variables["closedByEngine"]!.Value<bool>().Should().BeFalse();
            closed.Actor.Should().Be("alice");
        }

        [Fact]
        public async Task AChangeMadeWhileAProcessStepRunsCarriesTheOriginatingInstanceAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);

            using (ProcessEventOrigin.Begin("instance-42"))
            {
                await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.ReviewGuid,
                    CaseTransitionEnterReason.StatusChanged, "service-account", start.AddMinutes(1));
            }

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.StatusChanged, "alice", start.AddMinutes(2));

            var rows = (await OutboxAsync(world)).OrderBy(r => r.Id).ToList();

            rows.Select(r => r.OriginProcessInstanceId).Should().Equal(null, "instance-42", null);
            ProcessEventOrigin.Current.Should().BeNull("the scope ended");
        }

        [Fact]
        public async Task NothingIsWrittenWhileTheProcessFeatureIsOffAsync()
        {
            var world = await SeedAsync();

            ProcessEventEmitter.Enable(false);

            await Transitions().EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);

            (await OutboxAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task AStatusMoveForAnUnknownWorkflowNeverBreaksTheCaseOperationAsync()
        {
            var world = await SeedAsync();

            await Transitions().EnterAsync(world.CaseId, Guid.NewGuid(), Guid.NewGuid(),
                CaseTransitionEnterReason.Created, null, start);

            (await OutboxAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task NotesFormsAndAssignmentsEmitTheirOwnEventsWithOnlyDeclaredVariablesAsync()
        {
            var world = await SeedAsync();
            await using var dbContext = fx.GetDbContext();

            await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, world.CaseId, ProcessEventKind.CaseNoteAdded,
                new Dictionary<string, object> { ["noteId"] = 5L, ["undeclared"] = "x" }, "alice");
            await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, world.CaseId, ProcessEventKind.CaseFormSubmitted,
                new Dictionary<string, object> { ["formId"] = 3L, ["formEntryId"] = 8L }, "alice");
            await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, world.CaseId, ProcessEventKind.CaseAssigned,
                new Dictionary<string, object> { ["assignedTo"] = "bob", ["previousAssignee"] = "", ["locked"] = true },
                "alice");

            var rows = (await OutboxAsync(world)).OrderBy(r => r.Id).ToList();

            rows.Select(r => r.EventKindId).Should().Equal(
                (short)ProcessEventKind.CaseNoteAdded, (short)ProcessEventKind.CaseFormSubmitted,
                (short)ProcessEventKind.CaseAssigned);
            rows.Should().OnlyContain(r => r.ScopeId == world.WorkflowId && r.BusinessKey == world.CaseId.ToString());
            rows[0].VariablesJson.Should().Contain("noteId").And.NotContain("undeclared");
            JObject.Parse(rows[1].VariablesJson)["formEntryId"]!.Value<long>().Should().Be(8);
            JObject.Parse(rows[2].VariablesJson)["assignedTo"]!.Value<string>().Should().Be("bob");
        }

        [Fact]
        public void EveryEventKindIsDeclaredWithItsOwnVariablesAndTheNewOnesAreHookable()
        {
            ProcessEventCatalogue.Kinds.Should().BeEquivalentTo(Enum.GetValues<ProcessEventKind>());

            foreach (var kind in ProcessEventCatalogue.Kinds.Where(k => k != ProcessEventKind.ActivationRuleMatched))
            {
                ProcessEventCatalogue.Variables(kind).Should().Contain("caseId");
            }
        }

        [Fact]
        public async Task AnEscalationEmitsAStatusChangeAndAnEscalationEventThatNameBothStatusesAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.ReviewGuid,
                CaseTransitionEnterReason.Escalated, "Administrator", start.AddHours(1));

            var rows = (await OutboxAsync(world)).OrderBy(r => r.Id).ToList();

            rows.Select(r => r.EventKindId).Should().Equal(
                (short)ProcessEventKind.CaseCreated, (short)ProcessEventKind.CaseStatusChanged,
                (short)ProcessEventKind.CaseEscalated);

            var escalated = JObject.Parse(rows[2].VariablesJson);

            escalated["previousStatus"]!.Value<string>().Should().Be("Open");
            escalated["status"]!.Value<string>().Should().Be("Review");
            escalated["priority"]!.Value<long>().Should().Be(2);
        }

        [Fact]
        public async Task ARecordedChecklistSlaBreachEmitsOneEventNamingTheItemAndItsDueDateAsync()
        {
            var world = await SeedAsync();
            var due = start.AddHours(2);

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertWithInt64IdentityAsync(new CaseChecklistItem
                {
                    CaseId = world.CaseId,
                    CaseWorkflowChecklistItemGuid = Guid.NewGuid(),
                    CaseWorkflowChecklistGuid = Guid.NewGuid(),
                    CaseWorkflowStatusGuid = world.OpenGuid,
                    ChecklistName = "Triage",
                    ItemName = "Call the customer",
                    Priority = 1,
                    StateId = 1,
                    FirstShownDate = start,
                    ShownDate = start,
                    DueDate = due,
                    CreatedDate = start
                });
            }

            await using var repositoryContext = fx.GetDbContext();
            var repository = new CaseChecklistItemRepository(repositoryContext, world.TenantId);

            await using var read = fx.GetDbContext();
            var itemId = await read.CaseChecklistItem.Where(w => w.CaseId == world.CaseId).Select(s => s.Id)
                .SingleAsync();

            (await repository.TryRecordSlaBreachAsync(itemId, world.CaseId, due.AddMinutes(1))).Should().BeTrue();
            (await repository.TryRecordSlaBreachAsync(itemId, world.CaseId, due.AddMinutes(2))).Should().BeFalse();

            var row = (await OutboxAsync(world)).Should()
                .ContainSingle(r => r.EventKindId == (short)ProcessEventKind.CaseChecklistBreached).Which;
            var variables = JObject.Parse(row.VariablesJson);

            row.ScopeId.Should().Be(world.WorkflowId);
            variables["itemName"]!.Value<string>().Should().Be("Call the customer");
            variables["checklistName"]!.Value<string>().Should().Be("Triage");
            variables["itemId"]!.Value<long>().Should().Be(itemId);
            variables["dueDate"]!.Value<DateTime>().ToUniversalTime().Should().Be(due);
        }

        [Fact]
        public async Task EveryEventThatReachesTheOutboxIsAlsoTrackedAsJsonThatCanBeSearchedAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.ReviewGuid,
                CaseTransitionEnterReason.StatusChanged, "alice", start.AddMinutes(1));

            await using var dbContext = fx.GetDbContext();

            var emissions = await dbContext.ProcessEmission.Where(w => w.TenantRegistryId == world.TenantId)
                .OrderBy(o => o.Id).ToListAsync();

            var outbox = (await OutboxAsync(world)).OrderBy(r => r.Id).ToList();

            emissions.Should().HaveCount(2);
            emissions.Should().OnlyContain(e => e.StatusId == (short)ProcessEmissionStatus.Recorded);
            emissions.Select(e => e.OutboxId).Should().Equal(outbox.Select(r => (long?)r.Id));
            emissions.Select(e => e.BusinessKey).Should().OnlyContain(k => k == world.CaseId.ToString());

            var found = await dbContext.QueryToListAsync<long>(
                "select \"Id\" from \"ProcessEmission\" where \"EventJson\" @> '{\"kind\":\"CaseStatusChanged\"}'::jsonb "
                + $"and \"TenantRegistryId\" = {world.TenantId}");

            found.Should().Equal(emissions[1].Id);
            JObject.Parse(emissions[1].EventJson)["variables"]!["status"]!.Value<string>().Should().Be("Review");
        }

        [Fact]
        public async Task AnEventThatCannotBeTiedToATenantIsTrackedAsSkippedWithAReasonNotDroppedSilentlyAsync()
        {
            var world = await SeedAsync();

            await Transitions().EnterAsync(world.CaseId, Guid.NewGuid(), Guid.NewGuid(),
                CaseTransitionEnterReason.Created, null, start);

            (await OutboxAsync(world)).Should().BeEmpty();

            await using var dbContext = fx.GetDbContext();

            var skipped = await dbContext.ProcessEmission
                .Where(w => w.BusinessKey == world.CaseId.ToString() &&
                            w.StatusId == (short)ProcessEmissionStatus.Skipped)
                .ToListAsync();

            skipped.Should().ContainSingle().Which.ReasonCode.Should().Be("TenantUnresolved");
            skipped[0].EventKindId.Should().Be((short)ProcessEventKind.CaseCreated);

            await dbContext.ProcessEmission.Where(w => w.BusinessKey == world.CaseId.ToString()).DeleteAsync();
        }

        [Fact]
        public async Task EveryDecideMethodEmitsItsOwnEventWithOnlyDeclaredVariablesAsync()
        {
            var world = await SeedAsync();

            await using var dbContext = fx.GetDbContext();

            var emitted = new (ProcessEventKind Kind, Dictionary<string, object> Extra)[]
            {
                (ProcessEventKind.CaseResearchRecorded,
                    new Dictionary<string, object> { ["researchId"] = 4L, ["source"] = "User", ["undeclared"] = "no" }),
                (ProcessEventKind.CaseDiaryChanged,
                    new Dictionary<string, object> { ["diaryDate"] = "2026-11-20T00:00:00Z", ["cleared"] = false }),
                (ProcessEventKind.CaseHoldDecided,
                    new Dictionary<string, object> { ["decision"] = "released", ["holdState"] = 2L }),
                (ProcessEventKind.CaseMacroRun,
                    new Dictionary<string, object> { ["macroId"] = 3L, ["macroName"] = "Notify" }),
                (ProcessEventKind.CaseOverrideRequested,
                    new Dictionary<string, object> { ["overrideId"] = 8L, ["overrideKey"] = "Card" }),
                (ProcessEventKind.CaseOverrideDecided,
                    new Dictionary<string, object> { ["overrideId"] = 8L, ["decision"] = "approved" })
            };

            foreach (var (kind, extra) in emitted)
            {
                await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, world.CaseId, kind, extra, "alice");
            }

            var rows = (await OutboxAsync(world)).OrderBy(r => r.Id).ToList();

            rows.Select(r => r.EventKindId).Should().Equal(emitted.Select(e => (short)e.Kind));
            rows.Should().OnlyContain(r => !r.VariablesJson.Contains("undeclared"));

            JObject.Parse(rows[2].VariablesJson)["decision"]!.Value<string>().Should().Be("released");
            JObject.Parse(rows[0].VariablesJson)["caseId"]!.Value<long>().Should().Be(world.CaseId);
        }

        [Fact]
        public async Task ReopeningACaseEmitsAReopenedEventBesideTheStatusChangeAsync()
        {
            var world = await SeedAsync();
            var repository = Transitions();

            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.OpenGuid,
                CaseTransitionEnterReason.Created, null, start);
            await repository.EnterAsync(world.CaseId, world.WorkflowGuid, world.ReviewGuid,
                CaseTransitionEnterReason.Reopened, "alice", start.AddMinutes(1));

            var kinds = (await OutboxAsync(world)).OrderBy(r => r.Id).Select(r => r.EventKindId).ToList();

            kinds.Should().Equal((short)ProcessEventKind.CaseCreated, (short)ProcessEventKind.CaseStatusChanged,
                (short)ProcessEventKind.CaseReopened);
        }

        private CaseStatusTransitionRepository Transitions()
        {
            return new CaseStatusTransitionRepository(Track(fx.GetApplicationDbContext()));
        }

        private async Task<List<ProcessOutbox>> OutboxAsync(CaseProcessEventWorld world)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == world.TenantId).ToListAsync();
        }

        private async Task<CaseProcessEventWorld> SeedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}CaseEvt{Guid.NewGuid():N}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenantId);

            var modelId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}EvtModel{Guid.NewGuid():N}"[..40],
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
                Name = DatabaseFixture.Prefix + "Workflow",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            workflowIds.Add(workflowId);

            var open = await StatusAsync("Open", 3);
            var review = await StatusAsync("Review", 2);

            var caseId = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.Case
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                CaseWorkflowGuid = workflowGuid,
                CaseWorkflowStatusGuid = open,
                CreatedDate = start,
                Locked = 0,
                ClosedStatusId = 0,
                CaseKey = "AccountId",
                CaseKeyValue = $"{DatabaseFixture.Prefix}Tr{Guid.NewGuid():N}",
                Diary = 0,
                Rating = 0,
                LastClosedStatus = 0,
                Json = "{}"
            });

            caseIds.Add(caseId);

            return new CaseProcessEventWorld(tenantId, workflowId, workflowGuid, open, review, caseId);

            async Task<Guid> StatusAsync(string name, byte priority)
            {
                var guid = Guid.NewGuid();

                // ReSharper disable once AccessToDisposedClosure
                statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
                {
                    Guid = guid,
                    CaseWorkflowId = workflowId,
                    Name = name,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Priority = priority,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                }));

                return guid;
            }
        }
    }
}