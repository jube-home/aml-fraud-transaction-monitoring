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
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.ProcessInstance;
using Jube.Service.Repository.ProcessTask;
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
    public sealed class ProcessTaskTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<DbContext> opened = [];
        private readonly List<int> caseIds = [];
        private readonly List<int> formIds = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];
        private readonly List<int> workflowIds = [];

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
                await dbContext.UserNotification.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessTaskCompletion.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.ProcessInstance.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

                var definitionIds = await dbContext.ProcessDefinition
                    .Where(w => tenantIds.Contains(w.TenantRegistryId)).Select(s => s.Id).ToListAsync();

                await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                    .DeleteAsync();

                await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await dbContext.Case.Where(w => caseIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflowForm.Where(w => formIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id)).DeleteAsync();

            if (users.Count > 0)
            {
                await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
                await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            }

            if (roleIds.Count > 0)
            {
                var roleGuids = dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).Select(s => s.Guid);

                await dbContext.CaseWorkflowRole.Where(w => roleGuids.Contains(w.RoleRegistryGuid)).DeleteAsync();
                await dbContext.CaseWorkflowStatusRole.Where(w => roleGuids.Contains(w.RoleRegistryGuid)).DeleteAsync();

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
        public async Task OnlyTasksForTheCallersRoleAndProcessesTheyMayStartAreListedAndAFormTaskCarriesItsCaseAsync()
        {
            var world = await SeedAsync(required: [81]);
            var engine = new RecordingProcessEngine();
            var mine = await StartAsync(world, engine, world.CaseId.ToString());
            var other = await StartAsync(world, engine, "43");

            AddTask(engine, world, mine, "t-mine", world.Role, FormKey(world));
            AddTask(engine, world, other, "t-theirs", "some other group", null);
            AddTask(engine, world, mine, "t-plain", world.PlainRole, null);

            var service = await TaskServiceAsync(world.WorkerWithAuthority, engine);
            var listed = await service.ListAsync();

            var task = listed.Should().ContainSingle().Which;

            task.TaskId.Should().Be("t-mine");
            task.CaseId.Should().Be(world.CaseId);
            task.CaseWorkflowFormId.Should().Be(world.FormId);
            task.FormName.Should().Be("Review form");
            task.CaseKeyValue.Should().Be(world.CaseKeyValue);

            (await (await TaskServiceAsync(world.WorkerWithoutAuthority, engine)).ListAsync())
                .Should().BeEmpty("the process requires a permission this worker lacks, even for its own group");

            var outsider = await TaskServiceAsync(world.Outsider, engine);

            (await Record.ExceptionAsync(() => outsider.ListAsync())).Should().BeOfType<ForbiddenException>();
        }

        [Fact]
        public async Task ACaseFormTaskCompletesThroughTheFormEntryServiceOnceAndRecordsTheEntryAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var service = await TaskServiceAsync(world.Worker, engine);
            var submissions = new List<CaseWorkflowFormEntryDto>();

            var result = await service.CompleteAsync("t1", Entry(world), SubmitAsync);

            result.AlreadyCompleted.Should().BeFalse();
            result.FormEntryId.Should().Be(777);
            submissions.Should().ContainSingle();

            var completed = engine.CompletedTasks.Should().ContainSingle().Which;

            completed.Variables!["Task_review_formEntryId"].Should().Be(ProcessVariable.Integer(777));
            completed.Variables["Task_review_completedBy"].Raw.Should().Be(world.Worker);

            var again = await service.CompleteAsync("t1", Entry(world), SubmitAsync);

            again.AlreadyCompleted.Should().BeTrue();
            again.FormEntryId.Should().Be(777);
            submissions.Should().ContainSingle("a retry never saves the entry twice");
            engine.CompletedTasks.Should().ContainSingle();

            return;

            Task<CaseWorkflowFormEntryDto> SubmitAsync(CaseWorkflowFormEntryDto entry)
            {
                submissions.Add(entry);

                return Task.FromResult(new CaseWorkflowFormEntryDto { Id = 777 });
            }
        }

        [Fact]
        public async Task TheDeclaredFieldsOfASubmittedFormBecomeTypedProcessVariablesSentWithTheOutcomeAsync()
        {
            const string diagram = "<bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" " +
                                   "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\"><bpmn:process id=\"review\">" +
                                   "<bpmn:userTask id=\"Task_review\"><bpmn:extensionElements><camunda:properties>" +
                                   "<camunda:property name=\"jube.formVariables\" value=\"risk=RiskScore|reviewed=Reviewed|note=Note|missing=NoSuchField|jubeBad=Note|bad name=Note\"/>" +
                                   "</camunda:properties></bpmn:extensionElements></bpmn:userTask></bpmn:process></bpmn:definitions>";

            var world = await SeedAsync(content: diagram);
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var entry = Entry(world);

            entry.Payload = new Dictionary<string, object?>
            {
                ["RiskScore"] = 42L,
                ["Reviewed"] = true,
                ["Note"] = "looks fine"
            };

            await (await TaskServiceAsync(world.Worker, engine)).CompleteAsync("t1", entry,
                _ => Task.FromResult(new CaseWorkflowFormEntryDto { Id = 5 }));

            var variables = engine.CompletedTasks.Should().ContainSingle().Which.Variables!;

            variables["risk"].Should().Be(ProcessVariable.Integer(42));
            variables["reviewed"].Should().Be(ProcessVariable.Boolean(true));
            variables["note"].Should().Be(ProcessVariable.Text("looks fine"));
            variables.Should().NotContainKeys("missing", "jubeBad", "bad name");
            variables["Task_review_formEntryId"].Should().Be(ProcessVariable.Integer(5));
        }

        [Fact]
        public async Task ARetryAfterTheEngineWasDownCompletesTheTaskWithoutSavingTheEntryAgainAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine { CompleteTaskFailures = 1 };
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var service = await TaskServiceAsync(world.Worker, engine);
            var submissions = 0;

            (await Record.ExceptionAsync(() => service.CompleteAsync("t1", Entry(world), SubmitAsync)))
                .Should().BeOfType<ProcessEngineUnavailableException>();

            (await service.CompleteAsync("t1", Entry(world), SubmitAsync)).FormEntryId.Should().Be(5);

            submissions.Should().Be(1);
            engine.CompletedTasks.Should().ContainSingle();

            return;

            Task<CaseWorkflowFormEntryDto> SubmitAsync(CaseWorkflowFormEntryDto entry)
            {
                submissions++;

                return Task.FromResult(new CaseWorkflowFormEntryDto { Id = 5 });
            }
        }

        [Fact]
        public async Task ACompletionLeftByOneUserIsRecordedAgainstTheColleagueWhoCompletesTheReleasedTaskAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine { CompleteTaskFailures = 1 };
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, null);

            var colleague = await SeedColleagueAsync(world);
            var first = await TaskServiceAsync(world.Worker, engine);

            (await Record.ExceptionAsync(() =>
                    first.CompleteAsync("t1", null, _ => throw new InvalidOperationException())))
                .Should().BeOfType<ProcessEngineUnavailableException>();

            await first.ReleaseAsync("t1", null);

            await (await TaskServiceAsync(colleague, engine)).CompleteAsync("t1", null,
                _ => throw new InvalidOperationException());

            await using var dbContext = fx.GetDbContext();

            var completedUsers = await dbContext.ProcessTaskCompletion
                .Where(w => w.TenantRegistryId == world.TenantId && w.EngineTaskId == "t1" && w.Deleted == 0)
                .Select(s => s.CompletedUser).ToListAsync();

            completedUsers.Should().Equal(colleague);
        }

        [Fact]
        public async Task AFormTheValidatorsRefuseLeavesNothingBehindSoTheTaskCanBeSubmittedAgainAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var service = await TaskServiceAsync(world.Worker, engine);

            (await Record.ExceptionAsync(() => service.CompleteAsync("t1", Entry(world),
                    _ => throw new InvalidOperationException("validators said no"))))
                .Should().BeOfType<InvalidOperationException>();

            engine.CompletedTasks.Should().BeEmpty();

            (await service.CompleteAsync("t1", Entry(world),
                    _ => Task.FromResult(new CaseWorkflowFormEntryDto { Id = 9 })))
                .FormEntryId.Should().Be(9);
        }

        [Fact]
        public async Task ASubmissionForAnotherCaseOrFormOrNoneAtAllIsRefusedBeforeAnythingIsSavedAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var service = await TaskServiceAsync(world.Worker, engine);
            var saved = false;

            var wrongCase = Entry(world);

            wrongCase.CaseId = int.MaxValue;

            var wrongForm = Entry(world);

            wrongForm.CaseWorkflowFormId = world.FormId + 1;

            foreach (var entry in new[] { wrongCase, wrongForm, null })
            {
                (await Record.ExceptionAsync(() => service.CompleteAsync("t1", entry, SubmitAsync)))
                    .Should().BeOfType<DtoValidationException>();
            }

            saved.Should().BeFalse();
            engine.CompletedTasks.Should().BeEmpty();

            return;

            Task<CaseWorkflowFormEntryDto> SubmitAsync(CaseWorkflowFormEntryDto entry)
            {
                saved = true;

                return Task.FromResult(new CaseWorkflowFormEntryDto { Id = 1 });
            }
        }

        [Fact]
        public async Task ATaskWithNoFormCompletesWithoutASubmissionAndAnUnseenTaskIsNotFoundAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "plain", world.Role, null);
            AddTask(engine, world, instance, "hidden", "another group", null);

            var service = await TaskServiceAsync(world.Worker, engine);

            (await service.CompleteAsync("plain", null, _ => throw new InvalidOperationException("no form")))
                .FormEntryId.Should().BeNull();

            engine.CompletedTasks.Should().ContainSingle().Which.TaskId.Should().Be("plain");

            (await Record.ExceptionAsync(() =>
                    service.CompleteAsync("hidden", null, _ => throw new InvalidOperationException())))
                .Should().BeOfType<NotFoundException>();
        }

        [Fact]
        public async Task TheDiagramForATaskNamesItsWaitingActivityAndIsHiddenFromThoseWhoCannotSeeTheTaskAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, null);

            var diagram = await (await TaskServiceAsync(world.Worker, engine)).GetDiagramAsync("t1");

            diagram.DiagramXml.Should().Be("<x/>");
            diagram.VersionNumber.Should().Be(1);
            diagram.ActivityId.Should().Be("Task_review");

            (await Record.ExceptionAsync(async () =>
                    await (await TaskServiceAsync(world.WorkerWithoutAuthority, engine)).GetDiagramAsync("t1")))
                .Should().BeOfType<NotFoundException>("another role's task is not theirs to see");

            var outsider = await TaskServiceAsync(world.Outsider, engine);

            (await Record.ExceptionAsync(() => outsider.GetDiagramAsync("t1"))).Should().BeOfType<ForbiddenException>();
        }

        private static string FormKey(ProcessTaskWorld world)
        {
            return ProcessTaskService.FormKeyPrefix + world.FormGuid;
        }

        private async Task<string> SeedColleagueAsync(ProcessTaskWorld world, bool administrator = false)
        {
            await using var dbContext = fx.GetDbContext();

            var roleGuid = await dbContext.RoleRegistry.Where(w => w.Name == world.Role).Select(r => r.Guid)
                .FirstAsync();

            if (administrator)
            {
                var roleId = await dbContext.RoleRegistry.Where(w => w.Name == world.Role).Select(r => r.Id)
                    .FirstAsync();

                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = 84,
                    RoleRegistryId = roleId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}Colleague{Guid.NewGuid():N}"[..40];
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

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = world.TenantId });

            return userName;
        }

        private static (List<(int CaseId, string? LockTo)> Calls, Func<int, string?, Task> Delegate) LockRecorder()
        {
            var calls = new List<(int, string?)>();

            return (calls, (caseId, lockTo) =>
                    {
                        calls.Add((caseId, lockTo));

                        return Task.CompletedTask;
                    }
                );
        }

        [FactIfRestrictedApplicationRole]
        public async Task ClaimingAndReleasingATaskAnnounceTheChangeOnTheCaseSoOtherOpenPagesRefreshAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var bus = new RecordingServiceChangeBus();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var (_, setLock) = LockRecorder();
            var service = await TaskServiceAsync(world.Worker, engine, bus);

            await service.ClaimAsync("t1", setLock);

            var claimed = bus.Of("ProcessTask").Should().ContainSingle().Which;

            claimed.EntityId.Should().Be(world.CaseId);
            claimed.Kind.Should().Be(ServiceChangeKind.Updated);
            claimed.TenantRegistryId.Should().Be(world.TenantId);

            await service.ReleaseAsync("t1", setLock);

            bus.Of("ProcessTask").Should().HaveCount(2);
            bus.Of("ProcessTask").Should().OnlyContain(e => e.EntityId == world.CaseId);
        }

        [Fact]
        public async Task ClaimingATaskLocksTheCaseToTheClaimerAndTheListSaysWhoHasItAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var colleague = await SeedColleagueAsync(world);
            var (calls, setLock) = LockRecorder();
            var mine = await TaskServiceAsync(world.Worker, engine);

            var claimed = await mine.ClaimAsync("t1", setLock);

            claimed.Assignee.Should().Be(world.Worker);
            claimed.ClaimedByMe.Should().BeTrue();
            calls.Should().Equal((world.CaseId, world.Worker));
            engine.Claims.Should().Equal(("t1", world.Worker));

            (await mine.ClaimAsync("t1", setLock)).ClaimedByMe.Should().BeTrue("claiming twice is harmless");
            engine.Claims.Should().HaveCount(1);

            var theirs = await TaskServiceAsync(colleague, engine);
            var seen = (await theirs.ListAsync()).Should().ContainSingle().Which;

            seen.Assignee.Should().Be(world.Worker);
            seen.ClaimedByMe.Should().BeFalse();

            (await Record.ExceptionAsync(() => theirs.ClaimAsync("t1", setLock)))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain(world.Worker);
        }

        [Fact]
        public async Task AClaimThatTheEngineRefusesGivesTheCaseLockBackAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine { ClaimFailure = new ProcessEngineUnavailableException("down") };
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var (calls, setLock) = LockRecorder();

            (await Record.ExceptionAsync(async () =>
                    await (await TaskServiceAsync(world.Worker, engine)).ClaimAsync("t1", setLock)))
                .Should().BeOfType<ProcessEngineUnavailableException>();

            calls.Should().Equal((world.CaseId, world.Worker), (world.CaseId, null));
        }

        [Fact]
        public async Task OnlyTheClaimerCanCompleteAClaimedTaskAndCompletingAnUnclaimedOneClaimsItFirstAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var colleague = await SeedColleagueAsync(world);
            var (_, setLock) = LockRecorder();
            var submissions = 0;

            await (await TaskServiceAsync(world.Worker, engine)).ClaimAsync("t1", setLock);

            (await Record.ExceptionAsync(async () => await (await TaskServiceAsync(colleague, engine)
                    ).CompleteAsync("t1", Entry(world), SubmitAsync, setLock)))
                .Should().BeOfType<ConflictException>();

            submissions.Should().Be(0, "nothing may be saved for a task someone else holds");
            engine.CompletedTasks.Should().BeEmpty();

            var done = await (await TaskServiceAsync(world.Worker, engine)).CompleteAsync("t1", Entry(world),
                SubmitAsync, setLock);

            done.FormEntryId.Should().Be(5);
            engine.CompletedTasks.Should().ContainSingle();

            var other = await SeedAsync();
            var otherEngine = new RecordingProcessEngine();
            var otherInstance = await StartAsync(other, otherEngine, other.CaseId.ToString());

            AddTask(otherEngine, other, otherInstance, "t2", other.Role, FormKey(other));

            var (otherCalls, otherLock) = LockRecorder();

            await (await TaskServiceAsync(other.Worker, otherEngine)).CompleteAsync("t2", Entry(other),
                _ => Task.FromResult(new CaseWorkflowFormEntryDto { Id = 6 }), otherLock);

            otherCalls.Should().Equal((other.CaseId, other.Worker), (other.CaseId, null));
            otherEngine.Claims.Should().Equal(("t2", other.Worker));

            return;

            Task<CaseWorkflowFormEntryDto> SubmitAsync(CaseWorkflowFormEntryDto entry)
            {
                submissions++;

                return Task.FromResult(new CaseWorkflowFormEntryDto { Id = 5 });
            }
        }

        [Fact]
        public async Task OnlyTheClaimerOrAnAdministratorCanReleaseATaskAndReleaseGivesTheCaseBackAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var colleague = await SeedColleagueAsync(world);
            var (calls, setLock) = LockRecorder();

            await (await TaskServiceAsync(world.Worker, engine)).ClaimAsync("t1", setLock);

            (await Record.ExceptionAsync(async () =>
                    await (await TaskServiceAsync(colleague, engine)).ReleaseAsync("t1", setLock)))
                .Should().BeOfType<ForbiddenException>();

            var released = await (await TaskServiceAsync(world.Worker, engine)).ReleaseAsync("t1", setLock);

            released.Assignee.Should().BeNull();
            calls.Last().Should().Be((world.CaseId, null));
            engine.Claims.Last().Should().Be(("t1", null));

            (await (await TaskServiceAsync(colleague, engine)).ClaimAsync("t1", setLock)).ClaimedByMe.Should().BeTrue();

            var admin = await SeedColleagueAsync(world, administrator: true);

            var forced = await (await TaskServiceAsync(admin, engine)).ReleaseAsync("t1",
                (_, _) => throw new InvalidOperationException("the holder's lock cannot be broken by this caller"));

            forced.Assignee.Should()
                .BeNull("an administrator's release still frees the task when the case lock cannot be broken");
        }

        private async Task<List<UserNotification>> NotificationsAsync(ProcessTaskWorld world)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.UserNotification.Where(w => w.TenantRegistryId == world.TenantId
                                                               && w.KindId ==
                                                               (short)NotificationKind.ProcessTaskWaiting)
                .ToListAsync();
        }

        private async Task SweepAsync(RecordingProcessEngine engine)
        {
            await using var dbContext = fx.GetDbContext();

            await new ProcessTaskNotifier(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp).SweepOnceAsync();
        }

        [Fact]
        public async Task EveryoneInTheRoleIsToldOnceWhenATaskAppearsAndOnlyTheClaimerKeepsTheNoticeAsync()
        {
            var world = await SeedAsync();
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t1", world.Role, FormKey(world));

            var colleague = await SeedColleagueAsync(world);

            await SweepAsync(engine);
            await SweepAsync(engine);

            var told = await NotificationsAsync(world);

            told.Select(n => n.RecipientUser).Should().BeEquivalentTo(world.Worker, colleague);
            told.Should().OnlyContain(n => n.ResolvedDate == null && n.DedupeKey == "ptask:t1"
                                                                  && n.ArgumentsJson!.Contains("Review"),
                "the second sweep must not repeat it");

            await (await TaskServiceAsync(world.Worker, engine)).ClaimAsync("t1", null);
            await SweepAsync(engine);

            var afterClaim = await NotificationsAsync(world);

            afterClaim.Single(n => n.RecipientUser == world.Worker).ResolvedDate.Should().BeNull();
            afterClaim.Single(n => n.RecipientUser == colleague).ResolvedDate.Should().NotBeNull(
                "once someone has the task the others no longer need the notice");

            engine.CompletedTasks.Add(("t1", null));
            await SweepAsync(engine);

            (await NotificationsAsync(world)).Should().OnlyContain(n => n.ResolvedDate != null,
                "a finished task leaves nobody's bell");
        }

        [Fact]
        public async Task ARoleThatCannotStartTheProcessIsNotToldAboutItsTasksAsync()
        {
            var world = await SeedAsync(required: [81]);
            var engine = new RecordingProcessEngine();
            var instance = await StartAsync(world, engine, world.CaseId.ToString());

            AddTask(engine, world, instance, "t-plain", world.PlainRole, null);

            await SweepAsync(engine);

            (await NotificationsAsync(world)).Should().BeEmpty();
        }

        private static CaseWorkflowFormEntryDto Entry(ProcessTaskWorld world)
        {
            return new CaseWorkflowFormEntryDto
            {
                CaseId = world.CaseId,
                CaseWorkflowFormId = world.FormId,
                CaseKey = "AccountId",
                CaseKeyValue = world.CaseKeyValue,
                Payload = new Dictionary<string, object?> { ["note"] = "ok" }
            };
        }

        private static void AddTask(RecordingProcessEngine engine, ProcessTaskWorld world,
            ProcessInstanceStartResultDto instance,
            string id, string group, string? formKey)
        {
            engine.Tasks.Add((new ProcessTask(id, "Review", null, "Task_review",
                engine.Instances.Single(i => i.BusinessKey == instance.BusinessKey).Id,
                new ProcessTenantMapper().ToEngineTenantId(world.TenantId), formKey, DateTimeOffset.UtcNow), group));
        }

        private async Task<ProcessInstanceStartResultDto> StartAsync(ProcessTaskWorld world,
            RecordingProcessEngine engine,
            string businessKey)
        {
            var service = await ProcessInstanceService.CreateAsync(Track(fx.GetApplicationDbContext()),
                world.WorkerWithAuthority,
                TestLog.NoOp, localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper(),
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ConnectionString"] = fx.ConnectionString,
                    ["ProcessOfferAnyWhenNoneConfigured"] = "True"
                }), System.Threading.CancellationToken.None);

            return await service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = "review",
                BusinessKey = businessKey
            });
        }

        private Task<ProcessTaskService> TaskServiceAsync(
            string user, RecordingProcessEngine engine, IServiceChangeBus? bus = null)
        {
            return ProcessTaskService.CreateAsync(Track(fx.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, bus ?? new NullServiceChangeBus(), engine, new ProcessTenantMapper());
        }

        private async Task<ProcessTaskWorld> SeedAsync(int[]? required = null, string content = "<x/>")
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcTask{Guid.NewGuid():N}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenantId);

            var definition = await new ProcessDefinitionRepository(dbContext, tenantId, DatabaseFixture.Prefix)
                .InsertAsync(new ProcessDefinition
                {
                    DefinitionKey = "review",
                    KindId = (byte)ProcessDefinitionKind.Bpmn,
                    Name = "review"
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
                    RunAsUser = "svc",
                    RequiredPermissionsJson = Newtonsoft.Json.JsonConvert.SerializeObject(required ?? [])
                });

            var workflowGuid = Guid.NewGuid();

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = workflowGuid,
                Name = DatabaseFixture.Prefix + "Workflow",
                TenantRegistryId = tenantId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            workflowIds.Add(workflowId);

            var formGuid = Guid.NewGuid();

            var formId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowForm
            {
                Guid = formGuid,
                CaseWorkflowId = workflowId,
                Name = "Review form",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            formIds.Add(formId);

            var caseKeyValue = $"{DatabaseFixture.Prefix}Tr{Guid.NewGuid():N}";
            var statusGuid = Guid.NewGuid();

            var caseId = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.Case
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                CaseWorkflowGuid = workflowGuid,
                CaseWorkflowStatusGuid = statusGuid,
                CreatedDate = DateTime.UtcNow,
                Locked = 0,
                ClosedStatusId = 0,
                CaseKey = "AccountId",
                CaseKeyValue = caseKeyValue,
                Diary = 0,
                Rating = 0,
                LastClosedStatus = 0,
                Json = "{}"
            });

            caseIds.Add(caseId);

            var (worker, role) = await SeedUserAsync(tenantId, 83, 82, 81);
            var (plain, plainRole) = await SeedUserAsync(tenantId, 83, 82);
            var (outsider, _) = await SeedUserAsync(tenantId, 1);

            await GrantCaseVisibilityAsync(workflowGuid, statusGuid, role, plainRole);

            return new ProcessTaskWorld(tenantId, formGuid, formId, caseKeyValue, role, plainRole, worker, worker,
                plain, outsider, caseId);
        }

        private async Task GrantCaseVisibilityAsync(Guid workflowGuid, Guid statusGuid, params string[] roleNames)
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var roleName in roleNames)
            {
                var roleGuid = await dbContext.RoleRegistry.Where(w => w.Name == roleName).Select(s => s.Guid)
                    .SingleAsync();

                await dbContext.InsertAsync(new CaseWorkflowRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowGuid = workflowGuid,
                    RoleRegistryGuid = roleGuid,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });

                await dbContext.InsertAsync(new CaseWorkflowStatusRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowStatusGuid = statusGuid,
                    RoleRegistryGuid = roleGuid,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }
        }

        private async Task<(string User, string Role)> SeedUserAsync(int tenantId, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var roleGuid = Guid.NewGuid();
            var roleName = $"{DatabaseFixture.Prefix}TaskRole{suffix}";

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid,
                Name = roleName,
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

            var userName = $"{DatabaseFixture.Prefix}TaskUser{suffix}";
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

            return (userName, roleName);
        }
    }
}