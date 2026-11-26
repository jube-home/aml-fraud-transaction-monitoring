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
using Jube.Dto.Options;
using Jube.Dto.Repository.Case;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.Case;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessChangeAnnouncementTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private static readonly string[] processAreas = ["ProcessTask", "ProcessInstance", "ProcessSearch"];

        private static ProcessChangeAnnouncer Announcer(RecordingServiceChangeBus bus)
        {
            return new ProcessChangeAnnouncer(bus, TimeSpan.Zero);
        }

        private ProcessStepWorker Worker(
            FakeExternalTaskSource source, ScriptedStepExecutor executor, ProcessChangeAnnouncer announcer)
        {
            Func<DbContext> factory = () => Fixture.GetApplicationDbContext();

            return new ProcessStepWorker(factory, source, new ProcessTenantMapper(),
                new ProcessIdentityResolver(factory, TestLog.NoOp), [executor], new ProcessWorkerOptions(),
                TestLog.NoOp, announcer);
        }

        private static ExternalTask TaskOf(GovernedDecisionWorld world, string topic, string id, string businessKey)
        {
            return FakeExternalTaskSource.NewTask(id, topic, new ProcessTenantMapper().ToEngineTenantId(world.Tenant),
                "Activity_1", FakeExternalTaskSource.Identities(null, world.Requester)) with { BusinessKey = businessKey };
        }

        [FactIfRestrictedApplicationRole]
        public async Task ACompletedStepAnnouncesTheTaskInstanceAndSearchChangesOnItsCaseOnlyForItsTenantAsync()
        {
            var world = await SeedAsync(false);

            await SeedProcessAsync(world.Tenant, "scored", ["jube.step.score"]);

            var bus = new RecordingServiceChangeBus();
            var source = new FakeExternalTaskSource();

            source.Pending.Enqueue(TaskOf(world, "jube.step.score", "t1", world.CaseId.ToString()));

            await Worker(source, new ScriptedStepExecutor((_, _) => Task.FromResult(StepOutcome.Completed())),
                Announcer(bus)).RunOnceAsync();

            foreach (var area in processAreas)
            {
                var change = bus.Of(area).Should().ContainSingle().Which;

                change.TenantRegistryId.Should().Be(world.Tenant);
                change.EntityId.Should().Be(world.CaseId);
                change.Kind.Should().Be(ServiceChangeKind.Updated);
            }

            bus.Of("CaseDecisionRequest").Should().BeEmpty("a plain step changes no decision");
        }

        [FactIfRestrictedApplicationRole]
        public async Task AStepThatFailsAndAStepWhoseBusinessKeyIsNotACaseStillAnnounceTheProcessAreasAsync()
        {
            var world = await SeedAsync(false);

            await SeedProcessAsync(world.Tenant, "scored", ["jube.step.score"]);

            var bus = new RecordingServiceChangeBus();
            var source = new FakeExternalTaskSource();

            source.Pending.Enqueue(TaskOf(world, "jube.step.score", "t1", "approval:3:7"));

            await Worker(source, new ScriptedStepExecutor((_, _) => throw new InvalidOperationException("boom")),
                Announcer(bus)).RunOnceAsync();

            bus.Of("ProcessInstance").Should().ContainSingle().Which.EntityId.Should().BeNull();
        }

        [FactIfRestrictedApplicationRole]
        public async Task ADecisionStepAlsoAnnouncesTheCaseDecisionRequestAsync()
        {
            var world = await SeedAsync(false);

            await SeedProcessAsync(world.Tenant, "decided", ["jube.decision.apply"]);

            var bus = new RecordingServiceChangeBus();
            var source = new FakeExternalTaskSource();

            source.Pending.Enqueue(TaskOf(world, "jube.decision.apply", "t1", world.CaseId.ToString()));

            await Worker(source, new ScriptedStepExecutor((_, _) => Task.FromResult(StepOutcome.Completed()),
                prefix: "jube.decision."), Announcer(bus)).RunOnceAsync();

            bus.Of("CaseDecisionRequest").Should().ContainSingle().Which.EntityId.Should().Be(world.CaseId);
            bus.Of("ProcessTask").Should().ContainSingle();
        }

        [FactIfRestrictedApplicationRole]
        public async Task StartingAProcessAnnouncesTheInstanceAndTheTasksItWillCreateOnTheCaseAsync()
        {
            var world = await SeedAsync();
            var bus = new RecordingServiceChangeBus();

            await using var dbContext = Fixture.GetApplicationDbContext();

            await new ProcessStarter(dbContext, world.Tenant, engine, new ProcessTenantMapper(), Announcer(bus))
                .StartAsync(new StartProcessCommand(ProcessKey, world.CaseId.ToString(), $"live:{Guid.NewGuid():N}",
                    new Dictionary<string, object?>(), world.Requester, null));

            foreach (var area in processAreas)
            {
                bus.Of(area).Should().ContainSingle().Which.EntityId.Should().Be(world.CaseId);
            }

            await new ProcessStarter(dbContext, world.Tenant, engine, new ProcessTenantMapper(), Announcer(bus))
                .StartAsync(new StartProcessCommand(ProcessKey, world.CaseId.ToString(), "live:same", new Dictionary<string, object?>(),
                    world.Requester, null));

            var afterSecond = bus.Events.Count;

            await new ProcessStarter(dbContext, world.Tenant, engine, new ProcessTenantMapper(), Announcer(bus))
                .StartAsync(new StartProcessCommand(ProcessKey, world.CaseId.ToString(), "live:same", new Dictionary<string, object?>(),
                    world.Requester, null));

            bus.Events.Count.Should().Be(afterSecond, "starting the same request again changes nothing");
        }

        [FactIfRestrictedApplicationRole]
        public async Task ADecisionThatExpiresAnnouncesTheRequestAndTheProcessItEndedAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await using (var seeding = Fixture.GetDbContext())
            {
                await seeding.CaseDecisionRequest.Where(w => w.Id == request.Id)
                    .Set(s => s.ExpiresDate, DateTime.UtcNow.AddMinutes(-1)).UpdateAsync();
            }

            var bus = new RecordingServiceChangeBus();

            await using var dbContext = Fixture.GetApplicationDbContext();

            (await new CaseDecisionExpirySweeper(dbContext, engine, TestLog.NoOp, Announcer(bus)).SweepOnceAsync())
                .Should().Be(1);

            var change = bus.Of("CaseDecisionRequest").Should().ContainSingle().Which;

            change.EntityId.Should().Be(world.CaseId);
            change.TenantRegistryId.Should().Be(world.Tenant);
            bus.Of("ProcessInstance").Should().ContainSingle();

            (await new CaseDecisionExpirySweeper(dbContext, engine, TestLog.NoOp, Announcer(bus)).SweepOnceAsync())
                .Should().Be(0);

            bus.Of("CaseDecisionRequest").Should().ContainSingle("nothing more expired, so nothing more is announced");
        }

        [FactIfRestrictedApplicationRole]
        public async Task SendingACloseForReviewAnnouncesTheDecisionRequestAndTheProcessItStartedAsync()
        {
            var world = await SeedAsync();
            var bus = new RecordingServiceChangeBus();

            var cases = await CaseService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Requester,
                TestLog.NoOp, localizers, bus,
                TestDynamicEnvironment.Create(new Dictionary<string, string> { ["ConnectionString"] = Fixture.ConnectionString }),
                jsonSerializationHelper, TestLog.NoOp);

            (await Record.ExceptionAsync(() => cases.UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>();

            bus.Of("CaseDecisionRequest").Should().Contain(e => e.EntityId == world.CaseId
                                                                 && e.TenantRegistryId == world.Tenant);
            bus.Of("ProcessInstance").Should().Contain(e => e.EntityId == world.CaseId);
        }
    }
}
