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
using Jube.Data.Poco;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessInstanceMirrorTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string Due =
            "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"p\">"
            + "<bpmn:userTask id=\"review\"><bpmn:extensionElements><camunda:properties>"
            + "<camunda:property name=\"jube.due\" value=\"PT2H\"/></camunda:properties>"
            + "</bpmn:extensionElements></bpmn:userTask></bpmn:process>";

        private async Task<long> InsertAsync(GovernedDecisionWorld world, string engineInstance = "engine-1")
        {
            await using var dbContext = Fixture.GetDbContext();

            var version = await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Select(s => s.Id).FirstAsync();

            return await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"mirror:{Guid.NewGuid():N}",
                EngineInstanceId = engineInstance,
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow.AddHours(-5),
                StateId = 1
            });
        }

        private async Task WriteDueAsync(GovernedDecisionWorld world, string content)
        {
            await using var dbContext = Fixture.GetDbContext();

            await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Set(s => s.Content, content).UpdateAsync();
        }

        private async Task WriteDueAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Set(s => s.Content, Due).UpdateAsync();
        }

        private async Task<string> RoleOfAsync(string user)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from u in dbContext.UserRegistry
                join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                where u.Name == user
                select r.Name).FirstAsync();
        }

        private void AddTask(GovernedDecisionWorld world, string role, string? assignee, DateTimeOffset created)
        {
            engine.Tasks.Add((new ProcessTask("t1", "Review the request", assignee, "review", "engine-1",
                new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, created), role));
        }

        private async Task SweepAsync()
        {
            await using var dbContext = Fixture.GetDbContext();

            await new ProcessTaskNotifier(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp).SweepOnceAsync();
        }

        private async Task SweepAnnouncingAsync(ProcessChangeAnnouncer announcer)
        {
            await using var dbContext = Fixture.GetApplicationDbContext();

            await new ProcessTaskNotifier(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp,
                announcer: announcer).SweepOnceAsync();
        }

        [FactIfRestrictedApplicationRole]
        public async Task ASweepThatFindsANewTaskAnnouncesItOnTheCaseAndAQuietSweepAnnouncesNothingAsync()
        {
            var world = await SeedAsync();

            await InsertAsync(world);

            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.Zero, settle: TimeSpan.Zero);

            var created = DateTime.UtcNow.AddMinutes(-10);

            AddTask(world, await RoleOfAsync(world.Approver), null,
                new DateTimeOffset(created.Ticks - created.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero));
            await SweepAnnouncingAsync(announcer);

            foreach (var area in new[] { "ProcessTask", "ProcessInstance", "ProcessSearch" })
            {
                bus.Of(area).Should().Contain(e => e.TenantRegistryId == world.Tenant && e.EntityId == world.CaseId
                        && e.Kind == ServiceChangeKind.Updated,
                    $"a task the engine created on case {world.CaseId} must reach open pages through {area}");
            }

            bus.Events.Should().OnlyContain(e => e.TenantRegistryId == world.Tenant);

            var announced = bus.Events.Count;

            await SweepAnnouncingAsync(announcer);

            bus.Events.Count.Should().Be(announced, "nothing changed, so nothing is announced");
        }

        [FactIfRestrictedApplicationRole]
        public async Task ATimerThatMovesAnInstanceAndAnInstanceThatEndsAreAnnouncedByTheMirrorAsync()
        {
            var world = await SeedAsync();

            await InsertAsync(world);

            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.Zero, settle: TimeSpan.Zero);

            engine.Activities.Add(new ActivityHistoryItem("wait", "Wait a day", "intermediateTimer", false,
                DateTimeOffset.UtcNow.AddHours(-1), null, null, null));
            await SweepAnnouncingAsync(announcer);

            bus.Of("ProcessInstance").Should().ContainSingle().Which.EntityId.Should().Be(world.CaseId);

            engine.Activities.Clear();
            engine.Activities.Add(new ActivityHistoryItem("end", "Done", "noneEndEvent", false,
                DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddMinutes(-1), null, null));
            await SweepAnnouncingAsync(announcer);

            bus.Of("ProcessInstance").Should().HaveCount(2, "the end of the instance is a change too");
            bus.Of("ProcessSearch").Should().HaveCount(2);
        }

        private async Task<ProcessInstance> ReadAsync(long id)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.ProcessInstance.FirstAsync(w => w.Id == id);
        }

        [Fact]
        public async Task AnUnclaimedTaskIsMirroredAsWaitingOnItsRoleWithItsDueDateAndOverdueFlagAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);
            var role = await RoleOfAsync(world.Approver);
            var created = DateTimeOffset.UtcNow.AddHours(-3);

            await WriteDueAsync(world);
            AddTask(world, role, null, created);
            await SweepAsync();

            var row = await ReadAsync(id);

            row.CurrentStepKey.Should().Be("review");
            row.CurrentStepName.Should().Be("Review the request");
            row.WaitingOnKindId.Should().Be(1);
            row.WaitingOnName.Should().Be(role);
            row.WaitingSince.Should().BeCloseTo(created.UtcDateTime, TimeSpan.FromSeconds(1));
            row.DueDate.Should().BeCloseTo(created.UtcDateTime.AddHours(2), TimeSpan.FromSeconds(1));
            row.Overdue.Should().BeTrue();
            row.MirroredDate.Should().NotBeNull();
            row.LastChangeDate.Should().BeCloseTo(created.UtcDateTime, TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task AStepDueInWorkingHoursIsMirroredWithTheDueTimeWalkedThroughTheTenantCalendarAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);

            await WriteDueAsync(world, Due.Replace("jube.due\" value=\"PT2H", "jube.dueBusiness\" value=\"PT2H"));

            var created = new DateTimeOffset(2026, 11, 13, 16, 0, 0, TimeSpan.Zero);

            AddTask(world, await RoleOfAsync(world.Approver), null, created);
            await SweepAsync();

            var row = await ReadAsync(id);

            row.DueDate.Should().Be(new DateTime(2026, 11, 16, 10, 0, 0),
                "an hour on Friday and an hour on Monday morning");
            row.Overdue.Should().BeTrue();
        }

        [Fact]
        public async Task ATaskNotYetDueIsNotOverdueAndAClaimedTaskWaitsOnThePersonAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);
            var role = await RoleOfAsync(world.Approver);

            await WriteDueAsync(world);
            AddTask(world, role, world.Approver, DateTimeOffset.UtcNow.AddMinutes(-10));
            await SweepAsync();

            var row = await ReadAsync(id);

            row.WaitingOnKindId.Should().Be(2);
            row.WaitingOnName.Should().Be(world.Approver);
            row.Overdue.Should().BeFalse();
            row.DueDate.Should().NotBeNull();
        }

        [Fact]
        public async Task ASecondSweepWithNothingNewKeepsTheLastChangeAndMovesTheMirroredTimeAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);

            AddTask(world, await RoleOfAsync(world.Approver), null, DateTimeOffset.UtcNow.AddMinutes(-10));
            await SweepAsync();

            var first = await ReadAsync(id);

            await Task.Delay(50);
            await SweepAsync();

            var second = await ReadAsync(id);

            second.LastChangeDate.Should().Be(first.LastChangeDate);
            second.MirroredDate.Should().BeAfter(first.MirroredDate!.Value);

            engine.Tasks[0] = (engine.Tasks[0].Task with { Assignee = world.Approver }, engine.Tasks[0].Group);
            await SweepAsync();

            var third = await ReadAsync(id);

            third.WaitingOnKindId.Should().Be(2);
            third.LastChangeDate.Should().BeOnOrAfter(first.LastChangeDate!.Value);
        }

        [Fact]
        public async Task AnInstanceWithNoTaskIsMirroredFromItsOpenActivityAsATimerOrAMessageWaitAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);

            engine.Activities.Add(new ActivityHistoryItem("start", "Start", "startEvent", false,
                DateTimeOffset.UtcNow.AddHours(-2), DateTimeOffset.UtcNow.AddHours(-2), null, null));
            engine.Activities.Add(new ActivityHistoryItem("wait", "Wait a day", "intermediateTimer", false,
                DateTimeOffset.UtcNow.AddHours(-1), null, null, null));
            await SweepAsync();

            var row = await ReadAsync(id);

            row.CurrentStepKey.Should().Be("wait");
            row.CurrentStepName.Should().Be("Wait a day");
            row.WaitingOnKindId.Should().Be(3);
            row.WaitingOnName.Should().BeNull();

            engine.Activities.Clear();
            engine.Activities.Add(new ActivityHistoryItem("reply", null, "intermediateMessageCatch", false,
                DateTimeOffset.UtcNow.AddMinutes(-5), null, null, null));
            await SweepAsync();

            row = await ReadAsync(id);

            row.CurrentStepName.Should().Be("reply", "an unnamed step falls back to its element id");
            row.WaitingOnKindId.Should().Be(4);
        }

        [Fact]
        public async Task AnInstanceWhoseEveryActivityHasEndedIsMarkedEndedWithItsOutcomeAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);
            var ended = DateTimeOffset.UtcNow.AddMinutes(-3);

            engine.Activities.Add(new ActivityHistoryItem("start", "Start", "startEvent", false,
                ended.AddMinutes(-10), ended.AddMinutes(-10), null, null));
            engine.Activities.Add(
                new ActivityHistoryItem("end", "End", "noneEndEvent", false, ended, ended, null, null));
            engine.Variables["outcome"] = ProcessVariable.Text("approved");
            await SweepAsync();

            var row = await ReadAsync(id);

            row.StateId.Should().Be(2);
            row.Outcome.Should().Be("approved");
            row.EndedDate.Should().BeCloseTo(ended.UtcDateTime, TimeSpan.FromSeconds(1));
            row.WaitingOnKindId.Should().Be(5);
            row.Overdue.Should().BeFalse();

            await SweepAsync();

            (await ReadAsync(id)).EndedDate.Should().Be(row.EndedDate, "an ended instance is not swept again");
        }

        [Fact]
        public async Task AnInstanceEndedWithNoOutcomeVariableTakesTheNameOfItsEndEventAsItsOutcomeAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);
            var ended = DateTimeOffset.UtcNow.AddMinutes(-3);

            engine.Activities.Add(new ActivityHistoryItem("start", "Start", "startEvent", false,
                ended.AddMinutes(-10), ended.AddMinutes(-10), null, null));
            engine.Activities.Add(new ActivityHistoryItem("end", "Reviewed", "noneEndEvent", false, ended, ended, null,
                null));
            engine.Activities.Add(new ActivityHistoryItem("gateway", "Answered?", "exclusiveGateway", false, ended,
                ended, null, null));
            await SweepAsync();

            var row = await ReadAsync(id);

            row.StateId.Should().Be(2);
            row.Outcome.Should().Be("Reviewed");
        }

        [Fact]
        public async Task
            AnInstanceWhoseLastActivityWasCancelledEndsTerminatedWithNoOutcomeWhenTheVariableIsAbsentAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);
            var ended = DateTimeOffset.UtcNow.AddMinutes(-3);

            engine.Activities.Add(new ActivityHistoryItem("review", "Review", "userTask", true, ended.AddMinutes(-9),
                ended, null, null));
            await SweepAsync();

            var row = await ReadAsync(id);

            row.StateId.Should().Be(3);
            row.Outcome.Should().BeNull();
        }

        [Fact]
        public async Task AFailedStepInTheLedgerMarksTheInstanceAsHavingAnIncidentAsync()
        {
            var world = await SeedAsync();
            var id = await InsertAsync(world);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.InsertAsync(new ProcessStepLedger
                {
                    TenantRegistryId = world.Tenant,
                    ExternalTaskId = $"x-{Guid.NewGuid():N}",
                    Topic = "jube.notify",
                    ProcessInstanceId = "engine-1",
                    DefinitionKey = ProcessKey,
                    ActivityId = "notify",
                    StatusId = 4,
                    Attempts = 3,
                    StartedDate = DateTime.UtcNow.AddMinutes(-5)
                });
            }

            engine.Activities.Add(new ActivityHistoryItem("notify", "Notify", "serviceTask", false,
                DateTimeOffset.UtcNow.AddMinutes(-5), null, null, null));
            await SweepAsync();

            (await ReadAsync(id)).HasIncident.Should().BeTrue();
        }

        [Fact]
        public async Task AnInstanceJustStartedIsSearchableAtOnceWaitingOnNothingAsync()
        {
            var world = await SeedAsync();

            await using var dbContext = Fixture.GetDbContext();

            var started = await new ProcessStarter(dbContext, world.Tenant, engine, new ProcessTenantMapper())
                .StartAsync(new StartProcessCommand(ProcessKey, world.CaseId.ToString(), $"mirror:{Guid.NewGuid():N}",
                    new Dictionary<string, object?>(), world.Administrator, null));

            var row = await ReadAsync(started.InstanceId);

            row.WaitingOnKindId.Should().Be(5);
            row.MirroredDate.Should().NotBeNull();
            row.LastChangeDate.Should().Be(row.CreatedDate);
        }
    }
}