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
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process;
using Jube.Service.Agent;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessInstance;
using Jube.Service.Repository.ProcessOffer;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ConflictException = Jube.Service.Exceptions.Repository.Process.ConflictException;
using ForbiddenException = Jube.Service.Exceptions.Repository.Process.ForbiddenException;
using NotFoundException = Jube.Service.Exceptions.Repository.Process.NotFoundException;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessOfferTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string Other = "other-process";

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessOffer.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public async Task OffersAreSavedInTheOrderGivenAndListedBackWithTheirNamesAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedProcessAsync(world.Tenant, Other,
                [Jube.Process.Abstractions.ProcessTopicCatalogue.DecisionApply]);

            var service = await OfferServiceAsync(world.Administrator);

            var saved = await service.ReplaceAsync(3, world.StatusGuid, [Other, ProcessKey]);

            saved.Select(s => s.DefinitionKey).Should().Equal(Other, ProcessKey);
            saved.Select(s => s.SortOrder).Should().Equal(0, 1);
            saved.Select(s => s.DefinitionName).Should().Equal(Other, ProcessKey);

            (await service.ListAsync(3, world.StatusGuid)).Select(s => s.DefinitionKey).Should()
                .Equal(Other, ProcessKey);

            (await service.ReplaceAsync(3, world.StatusGuid, [ProcessKey])).Should().ContainSingle();
            (await service.ReplaceAsync(3, world.StatusGuid, [])).Should().BeEmpty();
        }

        [Fact]
        public async Task ReplaceRefusesDuplicatesUnknownKeysTooManyAndAnEntityThatIsNotThereAsync()
        {
            var world = await SeedAsync(bind: false);
            var service = await OfferServiceAsync(world.Administrator);

            (await Record.ExceptionAsync(() => service.ReplaceAsync(3, world.StatusGuid, [ProcessKey, ProcessKey])))
                .Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => service.ReplaceAsync(3, world.StatusGuid, ["nothing-here"])))
                .Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => service.ReplaceAsync(3, world.StatusGuid,
                    [.. Enumerable.Range(0, 21).Select(i => $"key{i}")])))
                .Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => service.ReplaceAsync(5, world.StatusGuid, [ProcessKey])))
                .Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => service.ReplaceAsync(3, Guid.NewGuid(), [ProcessKey])))
                .Should().BeOfType<NotFoundException>();
            (await Record.ExceptionAsync(() => service.ReplaceAsync(4, Guid.NewGuid(), [ProcessKey])))
                .Should().BeOfType<NotFoundException>();
        }

        [Fact]
        public async Task
            ChangingOffersNeedsThePermissionToAdministerAndSeeingTheCaseListNeedsThePermissionToStartAsync()
        {
            var world = await SeedAsync(bind: false);

            var plain = await OfferServiceAsync(world.Requester);

            (await Record.ExceptionAsync(() => plain.ReplaceAsync(3, world.StatusGuid, [ProcessKey])))
                .Should().BeOfType<ForbiddenException>();
            (await Record.ExceptionAsync(() => plain.ListAsync(3, world.StatusGuid))).Should()
                .BeOfType<ForbiddenException>();
            (await Record.ExceptionAsync(() => plain.ForCaseAsync(world.CaseId))).Should().BeOfType<ForbiddenException>(
                "the requester cannot start processes");

            var none = await OfferServiceAsync(world.NoPermission);

            (await Record.ExceptionAsync(() => none.ReplaceAsync(3, world.StatusGuid, [ProcessKey])))
                .Should().BeOfType<ForbiddenException>();
            (await none.ForCaseAsync(world.CaseId)).Should().BeEmpty();
        }

        [Fact]
        public async Task TheOffersOfACaseComeFromItsStatusThenItsWorkflowThenNothingAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedProcessAsync(world.Tenant, Other,
                [Jube.Process.Abstractions.ProcessTopicCatalogue.DecisionApply]);

            var service = await OfferServiceAsync(world.Administrator);

            (await service.ForCaseAsync(world.CaseId)).Should().BeEmpty();

            await service.ReplaceAsync(4, world.WorkflowGuid, [Other]);

            (await service.ForCaseAsync(world.CaseId)).Select(o => o.DefinitionKey).Should().Equal(Other);

            await service.ReplaceAsync(3, world.StatusGuid, [ProcessKey]);

            var offered = await service.ForCaseAsync(world.CaseId);

            offered.Select(o => o.DefinitionKey).Should().Equal(ProcessKey);
            offered.Single().DefinitionName.Should().Be(ProcessKey);

            await service.ReplaceAsync(3, world.StatusGuid, []);

            (await service.ForCaseAsync(world.CaseId)).Select(o => o.DefinitionKey).Should().Equal(Other);
        }

        [Fact]
        public async Task TheSettingOffersEveryApprovedProcessOnlyWhenNothingIsConfiguredAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedProcessAsync(world.Tenant, Other,
                [Jube.Process.Abstractions.ProcessTopicCatalogue.DecisionApply]);

            var any = await OfferServiceAsync(world.Administrator, true);

            (await any.ForCaseAsync(world.CaseId)).Select(o => o.DefinitionKey).Should()
                .BeEquivalentTo(ProcessKey, Other);

            await any.ReplaceAsync(3, world.StatusGuid, [Other]);

            (await any.ForCaseAsync(world.CaseId)).Select(o => o.DefinitionKey).Should().Equal(Other);
        }

        [Fact]
        public async Task OffersAndCasesOfAnotherTenantAreInvisibleAsync()
        {
            var world = await SeedAsync(bind: false);
            var stranger = await SeedAsync(bind: false);

            var service = await OfferServiceAsync(world.Administrator);

            (await Record.ExceptionAsync(() => service.ReplaceAsync(3, stranger.StatusGuid, [ProcessKey])))
                .Should().BeOfType<NotFoundException>();
            (await Record.ExceptionAsync(() => service.ForCaseAsync(stranger.CaseId))).Should()
                .BeOfType<NotFoundException>();

            await (await OfferServiceAsync(stranger.Administrator)).ReplaceAsync(3, stranger.StatusGuid, [ProcessKey]);

            (await service.ListAsync(3, stranger.StatusGuid)).Should().BeEmpty();
        }

        [Fact]
        public async Task AProcessOnACaseMustBeOfferedForItAndTheRefusalNamesWhatIsOfferedAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedProcessAsync(world.Tenant, Other,
                [Jube.Process.Abstractions.ProcessTopicCatalogue.DecisionApply]);

            var instances = await InstanceServiceAsync(world.Administrator);
            var offers = await OfferServiceAsync(world.Administrator);

            var none = await Record.ExceptionAsync(() => StartAsync(instances, ProcessKey, world.CaseId.ToString()));

            none.Should().BeOfType<ConflictException>().Which.Message.Should().Contain("No process is offered");

            await offers.ReplaceAsync(3, world.StatusGuid, [Other]);

            var refused = await Record.ExceptionAsync(() => StartAsync(instances, ProcessKey, world.CaseId.ToString()));

            refused.Should().BeOfType<ConflictException>().Which.Message.Should().Contain(Other);
            engine.Starts.Should().BeEmpty();

            (await StartAsync(instances, Other, world.CaseId.ToString())).AlreadyStarted.Should().BeFalse();
            engine.Starts.Should().ContainSingle();
        }

        [Fact]
        public async Task ABusinessKeyThatIsNotACaseIsNeverRestrictedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instances = await InstanceServiceAsync(world.Administrator);

            (await StartAsync(instances, ProcessKey, "not-a-case")).AlreadyStarted.Should().BeFalse();
            (await StartAsync(instances, ProcessKey, "2147483000")).AlreadyStarted.Should().BeFalse(
                "a number that is not a case of the tenant is not a case");

            engine.Starts.Should().HaveCount(2);
        }

        [Fact]
        public async Task TheSettingLetsAnyApprovedProcessStartOnACaseWithNoOffersAsync()
        {
            var world = await SeedAsync(bind: false);
            var instances = await InstanceServiceAsync(world.Administrator, true);

            (await StartAsync(instances, ProcessKey, world.CaseId.ToString())).AlreadyStarted.Should().BeFalse();
        }

        [Fact]
        public async Task AskJoobyWillNotStartAProcessOnAClosedCaseOrOneLockedToSomeoneElseAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedProcessAsync(world.Tenant, Other,
                [Jube.Process.Abstractions.ProcessTopicCatalogue.DecisionApply]);

            var instances = await InstanceServiceAsync(world.Administrator, true);

            await SetCaseAsync(world, closed: 3, lockedTo: null);

            using (AgentInvocationScope.Enter())
            {
                (await Record.ExceptionAsync(() => StartAsync(instances, ProcessKey, world.CaseId.ToString())))
                    .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("closed");
            }

            await SetCaseAsync(world, closed: 0, lockedTo: world.Approver);

            using (AgentInvocationScope.Enter())
            {
                (await Record.ExceptionAsync(() => StartAsync(instances, ProcessKey, world.CaseId.ToString())))
                    .Should().BeOfType<ConflictException>().Which.Message.Should().Contain(world.Approver);
            }

            engine.Starts.Should().BeEmpty();

            (await StartAsync(instances, ProcessKey, world.CaseId.ToString())).AlreadyStarted.Should().BeFalse(
                "the limits belong to Ask Jooby, not to a person using the page");

            await SetCaseAsync(world, closed: 0, lockedTo: world.Administrator);

            using (AgentInvocationScope.Enter())
            {
                (await StartAsync(instances, Other, world.CaseId.ToString())).Should().NotBeNull();
            }
        }

        [Fact]
        public async Task AskJoobyWillNotStartASecondRunningInstanceUnlessTheProcessIsReEntrantAsync()
        {
            var world = await SeedAsync(bind: false);
            var instances = await InstanceServiceAsync(world.Administrator, true);

            using (AgentInvocationScope.Enter())
            {
                await StartAsync(instances, ProcessKey, "key-1");

                (await Record.ExceptionAsync(() => StartAsync(instances, ProcessKey, "key-1")))
                    .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("already running");

                await StartAsync(instances, ProcessKey, "key-2");
            }

            (await StartAsync(instances, ProcessKey, "key-1")).AlreadyStarted.Should().BeFalse(
                "a person can still start another one");

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.InsertAsync(new Data.Poco.ProcessHook
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = world.Tenant,
                    Name = "re-entrant",
                    EventKindId = 1,
                    ModeId = 1,
                    DefinitionKey = ProcessKey,
                    ReEntrant = true,
                    Enabled = false,
                    MaxStartsPerMinute = 60,
                    MaxConcurrentInstances = 100
                });
            }

            using (AgentInvocationScope.Enter())
            {
                (await StartAsync(instances, ProcessKey, "key-1")).AlreadyStarted.Should().BeFalse();
            }
        }

        [Fact]
        public async Task HowAProcessWasStartedIsRecordedAndShownAsync()
        {
            var world = await SeedAsync(bind: false);
            var instances = await InstanceServiceAsync(world.Administrator, true);

            var api = await StartAsync(instances, ProcessKey, "via-api");
            var ui = await instances.StartFromAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = ProcessKey,
                BusinessKey = "via-ui",
                RequestId = Guid.NewGuid()
            }, ProcessInstanceService.UiStartedVia);

            ProcessInstanceStartResultDto agent;

            using (AgentInvocationScope.Enter())
            {
                agent = await instances.StartFromAsync(new ProcessInstanceStartRequestDto
                {
                    DefinitionKey = ProcessKey,
                    BusinessKey = "via-agent",
                    RequestId = Guid.NewGuid()
                }, ProcessInstanceService.UiStartedVia);
            }

            await using var dbContext = Fixture.GetDbContext();

            (await dbContext.ProcessInstance.FirstAsync(w => w.Id == api.InstanceId)).StartedVia.Should().Be("api");
            (await dbContext.ProcessInstance.FirstAsync(w => w.Id == ui.InstanceId)).StartedVia.Should().Be("ui");
            (await dbContext.ProcessInstance.FirstAsync(w => w.Id == agent.InstanceId)).StartedVia.Should()
                .Be("ask-jooby");

            (await instances.ListAsync("via-agent", null)).Single().StartedVia.Should().Be("ask-jooby");
        }

        private static Task<ProcessInstanceStartResultDto> StartAsync(ProcessInstanceService service, string key,
            string businessKey)
        {
            return service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = key,
                BusinessKey = businessKey,
                RequestId = Guid.NewGuid()
            });
        }

        private async Task SetCaseAsync(GovernedDecisionWorld world, byte closed, string? lockedTo)
        {
            await using var dbContext = Fixture.GetDbContext();

            await dbContext.Case.Where(w => w.Id == world.CaseId)
                .Set(s => s.ClosedStatusId, closed)
                .Set(s => s.Locked, (byte?)(lockedTo is null ? 0 : 1))
                .Set(s => s.LockedUser, lockedTo)
                .UpdateAsync();
        }

        private Task<ProcessOfferService> OfferServiceAsync(string user, bool anyWhenNone = false)
        {
            return ProcessOfferService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), Environment(anyWhenNone), CancellationToken.None);
        }

        private Task<ProcessInstanceService> InstanceServiceAsync(string user, bool anyWhenNone = false)
        {
            return ProcessInstanceService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper(),
                Environment(anyWhenNone), CancellationToken.None);
        }

        private Jube.DynamicEnvironment.DynamicEnvironment Environment(bool anyWhenNone)
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = Fixture.ConnectionString,
                [ProcessOfferService.AnyWhenNoneSetting] = anyWhenNone ? "True" : "False"
            });
        }
    }
}