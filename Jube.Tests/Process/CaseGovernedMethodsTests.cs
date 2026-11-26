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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Helpers;
using Jube.Data.Repository.Models.Hold;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseHold;
using Jube.Dto.Query.CaseWorkflowMacroExecution;
using Jube.Dto.Repository.Case;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Query.CaseHold;
using Jube.Service.Query.CaseWorkflowMacroExecution;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseWorkflowFormEntry;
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
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseGovernedMethodsTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private readonly List<Guid> entryGuids = [];
        private readonly List<int> formIds = [];
        private readonly List<int> macroIds = [];
        private readonly List<int> actionIds = [];
        private readonly List<Guid> actionGuids = [];
        private readonly List<Guid> formGuids = [];
        private readonly List<Guid> macroGuids = [];

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                var entries = await dbContext.CaseWorkflowFormEntry
                    .Where(w => w.CaseId != null && caseIds.Contains(w.CaseId.Value)).Select(s => s.Id).ToListAsync();

                await dbContext.CaseWorkflowFormEntryValue
                    .Where(w => w.CaseWorkflowFormEntryId != null && entries.Contains(w.CaseWorkflowFormEntryId.Value))
                    .DeleteAsync();
                await dbContext.CaseWorkflowFormEntry.Where(w => entries.Contains(w.Id)).DeleteAsync();
                await dbContext.CaseWorkflowFormRole.Where(w => formGuids.Contains(w.CaseWorkflowFormGuid))
                    .DeleteAsync();
                await dbContext.CaseWorkflowMacroRole.Where(w => macroGuids.Contains(w.CaseWorkflowMacroGuid))
                    .DeleteAsync();
                await dbContext.CaseNote.Where(w => w.CaseId != null && caseIds.Contains(w.CaseId.Value)).DeleteAsync();
                await dbContext.CaseWorkflowActionRole.Where(w => actionGuids.Contains(w.CaseWorkflowActionGuid))
                    .DeleteAsync();
                await dbContext.CaseWorkflowAction.Where(w => actionIds.Contains(w.Id)).DeleteAsync();
                await dbContext.CaseWorkflowForm.Where(w => formIds.Contains(w.Id)).DeleteAsync();
                await dbContext.CaseWorkflowMacro.Where(w => macroIds.Contains(w.Id)).DeleteAsync();

                await ArchiveKeySeed.CleanupAsync(dbContext, modelIds, archiveGuids: entryGuids);

                var archiveIds = await dbContext.Archive
                    .Where(a => entryGuids.Contains(a.EntityAnalysisModelInstanceEntryGuid))
                    .Select(a => a.Id).ToListAsync();

                await dbContext.ArchiveVersion.Where(v => archiveIds.Contains(v.ArchiveId)).DeleteAsync();
                await dbContext.Archive.Where(a => entryGuids.Contains(a.EntityAnalysisModelInstanceEntryGuid))
                    .DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public async Task AStatusMoveIntoABoundStatusIsHeldForReviewAndAppliedWhenApprovedAsync()
        {
            var world = await SeedAsync(bind: false);
            var review = await AddStatusAsync(world);

            await BindAsync(world, CaseDecisionKind.StatusMove, review);

            var thrown = await Record.ExceptionAsync(async () =>
                await (await CaseServiceAsync(world.Requester)).UpdateAsync(MoveModel(world, review)));

            thrown.Should().BeOfType<DecisionPendingException>().Which.Kind.Should()
                .Be((int)CaseDecisionKind.StatusMove);
            (await ReadCaseAsync(world)).CaseWorkflowStatusGuid.Should().Be(world.StatusGuid);

            var start = engine.Starts.Should().ContainSingle().Subject;

            start.Variables["decision"].Raw.Should().Be("status-move");
            start.Variables["statusGuid"].Raw.Should().Be(review.ToString());
            start.Variables["previousStatusGuid"].Raw.Should().Be(world.StatusGuid.ToString());

            var request = (await RequestsAsync(world)).Single();

            await CompleteTaskAsync(world, request, world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed);
            (await ReadCaseAsync(world)).CaseWorkflowStatusGuid.Should().Be(review);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Applied);
        }

        [Fact]
        public async Task AStatusMoveIntoAnUnboundStatusIsMadeAtOnceAsync()
        {
            var world = await SeedAsync(bind: false);
            var review = await AddStatusAsync(world);
            var elsewhere = await AddStatusAsync(world);

            await BindAsync(world, CaseDecisionKind.StatusMove, elsewhere);

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(MoveModel(world, review));

            (await ReadCaseAsync(world)).CaseWorkflowStatusGuid.Should().Be(review);
            engine.Starts.Should().BeEmpty();
        }

        [Fact]
        public async Task AReopenOfAClosedCaseIsHeldForReviewAndAppliedWhenApprovedAsync()
        {
            var world = await SeedAsync(bind: false);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.Case.Where(w => w.Id == world.CaseId).Set(s => s.ClosedStatusId, (byte?)3)
                    .Set(s => s.ClosedUser, world.Requester).Set(s => s.ClosedDate, DateTime.UtcNow).UpdateAsync();
            }

            await BindAsync(world, CaseDecisionKind.Reopen, world.WorkflowGuid);

            var reopen = CloseModel(world);

            reopen.ClosedStatusId = 2;

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(reopen)))
                .Should().BeOfType<DecisionPendingException>().Which.Kind.Should().Be((int)CaseDecisionKind.Reopen);

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);

            var request = (await RequestsAsync(world)).Single();

            await CompleteTaskAsync(world, request, world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(2);
        }

        [Fact]
        public async Task ACloseBindingDoesNotGateAReopenAndDifferentKindsDoNotBlockEachOtherAsync()
        {
            var world = await SeedAsync();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.Case.Where(w => w.Id == world.CaseId).Set(s => s.ClosedStatusId, (byte?)3)
                    .UpdateAsync();
            }

            var reopen = CloseModel(world);

            reopen.ClosedStatusId = 2;

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(reopen);

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(2, "only close is bound");

            await BindAsync(world, CaseDecisionKind.Reopen, world.WorkflowGuid);

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>();

            await using var other = Fixture.GetDbContext();

            (await other.CaseDecisionRequest.CountAsync(w => w.CaseId == world.CaseId)).Should().Be(1);
        }

        [Fact]
        public async Task ARefusalOfAHeldPaymentIsHeldForReviewAndRecordedWhenApprovedAsync()
        {
            var world = await SeedAsync(bind: false);
            var entry = await SeedHoldAsync(world);

            await BindAsync(world, CaseDecisionKind.HoldRefuse, world.WorkflowGuid);

            var model = new CaseHoldDecisionDto
            {
                CaseId = world.CaseId,
                EntityAnalysisModelInstanceEntryGuid = entry,
                Reason = "Not a genuine payment"
            };

            var service = await CaseHoldService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Requester, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), TestDynamicEnvironment.Create(
                    new Dictionary<string, string> { ["ConnectionString"] = Fixture.ConnectionString }), TestLog.NoOp);

            (await Record.ExceptionAsync(() => service.RefuseAsync(model)))
                .Should().BeOfType<DecisionPendingException>().Which.Kind.Should()
                .Be((int)CaseDecisionKind.HoldRefuse);

            (await HoldStateAsync(entry)).Should().Be((int)ResponseHoldState.Held);

            var request = (await RequestsAsync(world)).Single();

            engine.Starts.Single().Variables["holdEntryGuid"].Raw.Should().Be(entry.ToString());

            await CompleteTaskAsync(world, request, world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed);
            (await HoldStateAsync(entry)).Should().Be((int)ResponseHoldState.Refused);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Applied);
        }

        [Fact]
        public async Task ARunOfABoundMacroIsHeldForReviewAndRunWhenApprovedAsync()
        {
            var world = await SeedAsync(bind: false);
            var (macroId, macroGuid) = await AddMacroAsync(world);

            var service = await CaseWorkflowMacroExecutionService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Requester, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ConnectionString"] = Fixture.ConnectionString
                }), jsonHelper);

            var model = new CaseWorkflowMacroExecutionDto { CaseId = world.CaseId, CaseWorkflowMacroId = macroId };

            (await service.ExecuteAsync(model)).CaseWorkflowMacroId.Should().Be(macroId, "unbound runs at once");

            await BindAsync(world, CaseDecisionKind.Macro, macroGuid);

            (await Record.ExceptionAsync(() => service.ExecuteAsync(model)))
                .Should().BeOfType<DecisionPendingException>().Which.Kind.Should().Be((int)CaseDecisionKind.Macro);

            var request = (await RequestsAsync(world)).Single();

            await CompleteTaskAsync(world, request, world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Applied);
        }

        [Fact]
        public async Task ASubmissionOfABoundFormIsHeldForReviewAndStoredOnlyWhenApprovedAsync()
        {
            var world = await SeedAsync(bind: false);
            var (formId, formGuid) = await AddFormAsync(world);

            await BindAsync(world, CaseDecisionKind.Form, formGuid);

            var service = await CaseWorkflowFormEntryService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Requester,
                TestLog.NoOp, localizers, new NullServiceChangeBus(),
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ConnectionString"] = Fixture.ConnectionString
                }), jsonHelper);

            CaseWorkflowFormEntryDto Entry() => new()
            {
                Payload = new Dictionary<string, object?> { ["field"] = "value" },
                CaseId = world.CaseId,
                CaseWorkflowFormId = formId,
                CaseKey = "AccountId",
                CaseKeyValue = "unused"
            };

            (await Record.ExceptionAsync(() => service.InsertAsync(Entry())))
                .Should().BeOfType<DecisionPendingException>().Which.Kind.Should().Be((int)CaseDecisionKind.Form);
            (await EntryCountAsync(world)).Should().Be(0, "nothing is stored until the process approves");

            engine.Starts.Single().Variables["formGuid"].Raw.Should().Be(formGuid.ToString());

            using (ProcessEventOrigin.Begin("running-instance"))
            {
                (await service.InsertAsync(Entry())).Should().NotBeNull(
                    "a form completed as a task of a running process is that process's own step, not a new request");
            }

            (await EntryCountAsync(world)).Should().Be(1);

            var request = (await RequestsAsync(world)).Single();

            await CompleteTaskAsync(world, request, world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed);
            (await EntryCountAsync(world)).Should().Be(2);
        }

        [Fact]
        public async Task ANoteFiledUnderABoundActionIsHeldForReviewAndAddedOnlyWhenApprovedAsync()
        {
            var world = await SeedAsync(bind: false);
            var (actionId, actionGuid) = await AddActionAsync(world);

            var service = await Jube.Service.Repository.CaseNote.CaseNoteService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Requester, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ConnectionString"] = Fixture.ConnectionString
                }), jsonHelper);

            Jube.Dto.Repository.CaseNote.CaseNoteDto Note() => new()
            {
                Note = "Called the customer",
                ActionId = actionId,
                PriorityId = 1,
                CaseId = world.CaseId,
                Payload = "{}",
                CaseKey = "AccountId",
                CaseKeyValue = "unused"
            };

            (await service.InsertAsync(Note())).Id.Should().BeGreaterThan(0, "unbound, it is added at once");

            await BindAsync(world, CaseDecisionKind.Note, actionGuid);

            (await Record.ExceptionAsync(() => service.InsertAsync(Note())))
                .Should().BeOfType<DecisionPendingException>().Which.Kind.Should().Be((int)CaseDecisionKind.Note);
            (await NoteCountAsync(world)).Should().Be(1, "the held note is not stored until the process approves");

            var start = engine.Starts.Should().ContainSingle().Subject;

            start.Variables["decision"].Raw.Should().Be("note");
            start.Variables["actionGuid"].Raw.Should().Be(actionGuid.ToString());

            var request = (await RequestsAsync(world)).Single();

            await CompleteTaskAsync(world, request, world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed);
            (await NoteCountAsync(world)).Should().Be(2);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Applied);
        }

        [Fact]
        public async Task AnActionCanStartAProcessWhenANoteIsFiledAndTheEventNamesTheActionAsync()
        {
            Jube.Data.Helpers.ProcessEventEmitter.Enable(true);

            try
            {
                var world = await SeedAsync(bind: false);
                var (actionId, actionGuid) = await AddActionAsync(world);

                var saved = await (await BindingServiceAsync(world.Administrator)).SaveAsync(new ProcessBindingDto
                {
                    EntityKind = (int)ProcessBindingEntityKind.Action,
                    EntityGuid = actionGuid,
                    DefinitionKey = ProcessKey,
                    DecisionKindId = 0,
                    Mode = 1,
                    Enabled = true
                });

                saved.EntityName.Should().Contain("Probe action");
                saved.VariableMapping.Keys.Should().Contain("actionGuid", "every variable the event declares is handed over");

                await using (var dbContext = Fixture.GetDbContext())
                {
                    var hook = await dbContext.ProcessHook.SingleAsync(w => w.BindingId == saved.Id);

                    hook.EventKindId.Should().Be((short)ProcessEventKind.CaseNoteAdded);
                }

                var service = await Jube.Service.Repository.CaseNote.CaseNoteService.CreateAsync(
                    Track(Fixture.GetApplicationDbContext()), world.Requester, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                    TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = Fixture.ConnectionString
                    }), jsonHelper);

                await service.InsertAsync(new Jube.Dto.Repository.CaseNote.CaseNoteDto
                {
                    Note = "Called the customer",
                    ActionId = actionId,
                    PriorityId = 1,
                    CaseId = world.CaseId,
                    Payload = "{}",
                    CaseKey = "AccountId",
                    CaseKeyValue = "unused"
                });

                await using var check = Fixture.GetDbContext();

                var outbox = await check.ProcessOutbox.Where(w => w.TenantRegistryId == world.Tenant).ToListAsync();

                outbox.Should().ContainSingle(o => o.EventKindId == (short)ProcessEventKind.CaseNoteAdded)
                    .Which.VariablesJson.Should().Contain(actionGuid.ToString());
            }
            finally
            {
                Jube.Data.Helpers.ProcessEventEmitter.Enable(false);
            }
        }

        [Fact]
        public async Task EachDecisionHasItsOwnBindingAndOnlyValidCombinationsAreAcceptedAsync()
        {
            var world = await SeedAsync(bind: false);
            var review = await AddStatusAsync(world);
            var service = await BindingServiceAsync(world.Administrator);

            ProcessBindingDto Dto(int kind, Guid guid, int decision) => new()
            {
                EntityKind = kind,
                EntityGuid = guid,
                DefinitionKey = ProcessKey,
                DecisionKindId = decision,
                Mode = decision == 0 ? 1 : 2,
                Enabled = true
            };

            var workflow = (int)ProcessBindingEntityKind.Workflow;
            var status = (int)ProcessBindingEntityKind.Status;

            foreach (var decision in new[] { 1, 3, 4, 5 })
            {
                (await service.SaveAsync(Dto(workflow, world.WorkflowGuid, decision))).DecisionKindId.Should().Be(decision);
            }

            (await service.ListAsync()).Should().HaveCount(4);
            (await service.GetAsync(workflow, world.WorkflowGuid, 3))!.DecisionKindId.Should().Be(3);

            (await service.DeleteAsync(workflow, world.WorkflowGuid, 3)).Should().BeTrue();
            (await service.GetAsync(workflow, world.WorkflowGuid, 3)).Should().BeNull();
            (await service.GetAsync(workflow, world.WorkflowGuid, 1)).Should().NotBeNull("the others remain");

            foreach (var (kind, decision) in new[] { (workflow, 0), (workflow, 2), (workflow, 6), (status, 1), (status, 5) })
            {
                (await Record.ExceptionAsync(() => service.SaveAsync(Dto(kind, review, decision))))
                    .Should().BeOfType<DtoValidationException>($"kind {kind} decision {decision}");
            }

            (await Record.ExceptionAsync(() => service.SaveAsync(new ProcessBindingDto
            {
                EntityKind = status,
                EntityGuid = review,
                DefinitionKey = ProcessKey,
                DecisionKindId = 2,
                Mode = 1
            }))).Should().BeOfType<DtoValidationException>("a decision is always mode 2");

            (await service.SaveAsync(Dto(status, review, 2))).DecisionKindId.Should().Be(2);

            var (_, action) = await AddActionAsync(world);
            var actionKind = (int)ProcessBindingEntityKind.Action;

            (await service.SaveAsync(Dto(actionKind, action, 0))).DecisionKindId.Should().Be(0);
            (await service.SaveAsync(Dto(actionKind, action, 8))).DecisionKindId.Should().Be(8);

            foreach (var decision in new[] { 1, 2, 6, 7 })
            {
                (await Record.ExceptionAsync(() => service.SaveAsync(Dto(actionKind, action, decision))))
                    .Should().BeOfType<DtoValidationException>($"action decision {decision}");
            }
        }

        [Fact]
        public void EveryUngatedApplyIsReachedOnlyFromTheDecisionStep()
        {
            var root = AppContext.BaseDirectory;

            while (root is not null && !Directory.Exists(Path.Combine(root, "Jube.Service")))
            {
                root = Path.GetDirectoryName(root);
            }

            root.Should().NotBeNull();

            var callers = Directory.EnumerateFiles(Path.Combine(root!, "Jube.Service"), "*.cs",
                    SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                            && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .Where(f => File.ReadAllText(f).Contains("ApplyDecidedAsync("))
                .Select(Path.GetFileName)
                .OrderBy(n => n)
                .ToList();

            callers.Should().Equal("CaseHoldService.cs", "CaseNoteService.cs", "CaseService.cs",
                "CaseWorkflowFormEntryService.cs", "CaseWorkflowMacroExecutionService.cs", "DecisionStepExecutor.cs");
        }

        private static readonly EngineJsonSerializationHelper jsonHelper = new();

        private static CaseDto MoveModel(GovernedDecisionWorld world, Guid status)
        {
            var model = CloseModel(world);

            model.ClosedStatusId = 0;
            model.CaseWorkflowStatusGuid = status;

            return model;
        }

        private async Task BindAsync(GovernedDecisionWorld world, CaseDecisionKind kind, Guid entity)
        {
            await (await BindingServiceAsync(world.Administrator)).SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)Jube.Service.Repository.CaseDecisionRequest.CaseDecisionGate.EntityKind(kind),
                EntityGuid = entity,
                DefinitionKey = ProcessKey,
                Mode = 2,
                DecisionKindId = (int)kind,
                Enabled = true
            });
        }

        private async Task<Guid> AddStatusAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.CaseWorkflowStatus
            {
                Guid = guid,
                CaseWorkflowId = world.WorkflowId,
                Name = "Review",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = 2,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));

            var roles = await dbContext.CaseWorkflowRole.Where(w => w.CaseWorkflowGuid == world.WorkflowGuid)
                .Select(s => s.RoleRegistryGuid).ToListAsync();

            foreach (var role in roles)
            {
                await dbContext.InsertAsync(new Jube.Data.Poco.CaseWorkflowStatusRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowStatusGuid = guid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return guid;
        }

        private async Task<(int Id, Guid Guid)> AddMacroAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.CaseWorkflowMacro
            {
                Guid = guid,
                CaseWorkflowId = world.WorkflowId,
                Name = "Probe",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            macroIds.Add(id);
            macroGuids.Add(guid);

            foreach (var role in await WorkflowRolesAsync(dbContext, world))
            {
                await dbContext.InsertAsync(new Jube.Data.Poco.CaseWorkflowMacroRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowMacroGuid = guid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return (id, guid);
        }

        private async Task<(int Id, Guid Guid)> AddFormAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.CaseWorkflowForm
            {
                Guid = guid,
                CaseWorkflowId = world.WorkflowId,
                Name = "Probe form",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Html = "<input name=\"field\">",
                EnableNotification = 0,
                NotificationTypeId = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            formIds.Add(id);
            formGuids.Add(guid);

            foreach (var role in await WorkflowRolesAsync(dbContext, world))
            {
                await dbContext.InsertAsync(new Jube.Data.Poco.CaseWorkflowFormRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowFormGuid = guid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return (id, guid);
        }

        private static Task<List<Guid>> WorkflowRolesAsync(Jube.Data.Context.DbContext dbContext, GovernedDecisionWorld world)
        {
            return dbContext.CaseWorkflowRole.Where(w => w.CaseWorkflowGuid == world.WorkflowGuid)
                .Select(s => s.RoleRegistryGuid).ToListAsync();
        }

        private async Task<(int Id, Guid Guid)> AddActionAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.CaseWorkflowAction
            {
                Guid = guid,
                CaseWorkflowId = world.WorkflowId,
                Name = "Probe action",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                EnableNotification = 0,
                EnableHttpEndpoint = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            actionIds.Add(id);
            actionGuids.Add(guid);

            foreach (var role in await WorkflowRolesAsync(dbContext, world))
            {
                await dbContext.InsertAsync(new Jube.Data.Poco.CaseWorkflowActionRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowActionGuid = guid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return (id, guid);
        }

        private async Task<int> NoteCountAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.CaseNote.CountAsync(w => w.CaseId == world.CaseId);
        }

        private async Task<int> EntryCountAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.CaseWorkflowFormEntry.CountAsync(w => w.CaseId == world.CaseId);
        }

        private async Task<Guid> SeedHoldAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var key = await dbContext.Case.Where(w => w.Id == world.CaseId).Select(s => s.CaseKeyValue).FirstAsync();
            var entry = Guid.NewGuid();

            entryGuids.Add(entry);

            var json = ResponseHoldJson.Write(new JObject
            {
                ["payload"] = new JObject
                { ["AccountId"] = key, ["PaymentId"] = "P-1", ["SourceSystem"] = "Faster" }
            }.ToString(Formatting.None), new ResponseHold
            {
                StateId = (int)ResponseHoldState.Held,
                RangeId = 3,
                RangeName = "Review hold",
                RangeMinimum = 10,
                RangeMaximum = 19,
                Elevation = 12,
                StampedDate = DateTime.UtcNow.AddMinutes(-5),
                Legs = []
            });

            await dbContext.InsertAsync(new Jube.Data.Poco.Archive
            {
                Json = json,
                EntityAnalysisModelInstanceEntryGuid = entry,
                EntryKeyValue = "P-1",
                EntityAnalysisModelId = world.ModelId,
                ResponseElevation = 12,
                ActivationRuleCount = 1,
                CreatedDate = DateTime.UtcNow,
                ReferenceDate = DateTime.UtcNow,
                Version = 1
            });

            await ArchiveKeySeed.KeysAsync(dbContext, world.ModelId, entry, json);

            await dbContext.Case.Where(w => w.Id == world.CaseId)
                .Set(s => s.EntityAnalysisModelInstanceEntryGuid, entry).Set(s => s.Json, json).UpdateAsync();

            return entry;
        }

        private async Task<int> HoldStateAsync(Guid entry)
        {
            await using var dbContext = Fixture.GetDbContext();

            var json = await dbContext.Archive.Where(w => w.EntityAnalysisModelInstanceEntryGuid == entry)
                .OrderByDescending(o => o.Id).Select(s => s.Json).FirstAsync();

            return ResponseHoldJson.Read(json)!.StateId;
        }
    }
}
