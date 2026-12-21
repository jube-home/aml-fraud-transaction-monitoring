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
using Jube.Data.Poco;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Dto.Repository.ProcessSearch;
using Jube.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessInstance;
using Jube.Service.Repository.ProcessMap;
using Jube.Service.Repository.ProcessOffer;
using Jube.Service.Repository.ProcessSearch;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ConflictException = Jube.Service.Exceptions.Repository.Process.ConflictException;
using NotFoundException = Jube.Service.Exceptions.Repository.Process.NotFoundException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessCaseScopeAndCapTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private Task<ProcessInstanceService> InstanceServiceAsync(
            string user, string? perMinute = null, string? concurrent = null)
        {
            var settings = new Dictionary<string, string>
            {
                ["ConnectionString"] = Fixture.ConnectionString,
                [ProcessOfferService.AnyWhenNoneSetting] = "True"
            };

            if (perMinute is not null)
            {
                settings[ProcessInstanceService.ManualStartsPerMinuteSetting] = perMinute;
            }

            if (concurrent is not null)
            {
                settings[ProcessInstanceService.ManualConcurrentInstancesSetting] = concurrent;
            }

            return ProcessInstanceService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper(),
                TestDynamicEnvironment.Create(settings), CancellationToken.None);
        }

        private static Task<ProcessInstanceStartResultDto> StartAsync(
            ProcessInstanceService service, string businessKey, Guid? requestId = null)
        {
            return service.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = ProcessKey,
                BusinessKey = businessKey,
                RequestId = requestId ?? Guid.NewGuid()
            });
        }

        private async Task<long> InsertInstanceAsync(GovernedDecisionWorld world, string businessKey, short state = 1)
        {
            await using var dbContext = Fixture.GetDbContext();

            var version = await (from v in dbContext.ProcessDefinitionVersion
                join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                where d.TenantRegistryId == world.Tenant && d.DefinitionKey == ProcessKey
                select v.Id).FirstAsync();

            return await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = businessKey,
                DedupKey = $"scope:{Guid.NewGuid():N}",
                EngineInstanceId = $"scope-{Guid.NewGuid():N}",
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow.AddHours(-1),
                StateId = state,
                WaitingOnKindId = 5,
                MirroredDate = DateTime.UtcNow
            });
        }

        private async Task<string> OutsiderAsync(GovernedDecisionWorld world)
        {
            return (await SeedUserAsync(world.Tenant, null, 82)).User;
        }

        [Fact]
        public async Task AHolderOfTheStartPermissionWhoseRolesCannotSeeTheCaseCannotStartAProcessOnItAsync()
        {
            var world = await SeedAsync(bind: false);
            var outsider = await OutsiderAsync(world);

            var outsiderService = await InstanceServiceAsync(outsider);

            var refused = await Record.ExceptionAsync(() => StartAsync(outsiderService, world.CaseId.ToString()));

            refused.Should().BeOfType<NotFoundException>();
            engine.Starts.Should().BeEmpty();

            (await StartAsync(await InstanceServiceAsync(world.Administrator), world.CaseId.ToString()))
                .AlreadyStarted.Should().BeFalse("a role that can see the case may start the process");

            (await StartAsync(await InstanceServiceAsync(outsider), "not-a-case")).AlreadyStarted.Should().BeFalse(
                "a business key that is not a case behaves as before");
            (await StartAsync(await InstanceServiceAsync(outsider), "2147483000")).AlreadyStarted.Should().BeFalse();
        }

        [Fact]
        public async Task OffersForACaseAreHiddenFromARoleThatCannotSeeTheCaseAsync()
        {
            var world = await SeedAsync(bind: false);
            var outsider = await OutsiderAsync(world);

            var hidden = await ProcessOfferService.CreateAsync(Track(Fixture.GetApplicationDbContext()), outsider,
                TestLog.NoOp,
                localizers, new NullServiceChangeBus());

            (await Record.ExceptionAsync(() => hidden.ForCaseAsync(world.CaseId))).Should()
                .BeOfType<NotFoundException>();

            var seen = await ProcessOfferService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator, TestLog.NoOp,
                localizers, new NullServiceChangeBus());

            (await Record.ExceptionAsync(() => seen.ForCaseAsync(world.CaseId))).Should().BeNull();
        }

        [Fact]
        public async Task TheCaseStatesOfACaseThatTheRolesCannotSeeShowNoProcessInformationAsync()
        {
            var world = await SeedAsync(bind: false);
            var outsider = await OutsiderAsync(world);

            await InsertInstanceAsync(world, world.CaseId.ToString());

            var outsiderStates = await (await ProcessMapService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                    outsider,
                    TestLog.NoOp, localizers, new NullServiceChangeBus()))
                .CaseStatesAsync([world.CaseId], new HashSet<int> { world.CaseId });

            outsiderStates.Single().Running.Should().Be(0);
            outsiderStates.Single().WaitingOnMe.Should().BeFalse();

            var adminStates = await (await ProcessMapService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                    world.Administrator,
                    TestLog.NoOp, localizers, new NullServiceChangeBus()))
                .CaseStatesAsync([world.CaseId], new HashSet<int>());

            adminStates.Single().Running.Should().Be(1);
        }

        [Fact]
        public async Task SearchHidesInstancesOnCasesTheRolesCannotSeeAndDoesNotRevealTheirCaseKeyAsync()
        {
            var world = await SeedAsync(bind: false);
            var outsider = await OutsiderAsync(world);

            var onCase = await InsertInstanceAsync(world, world.CaseId.ToString());
            var plain = await InsertInstanceAsync(world, "not-a-case");

            var seeing = await (await ProcessSearchService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator,
                TestLog.NoOp, localizers, new NullServiceChangeBus())).SearchAsync(new ProcessSearchRequestDto());

            seeing.Rows.Select(r => r.InstanceId).Should().Contain([onCase, plain]);
            seeing.Rows.Single(r => r.InstanceId == onCase).CaseKeyValue.Should().NotBeNull();

            var blind = await (await ProcessSearchService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                outsider,
                TestLog.NoOp, localizers, new NullServiceChangeBus())).SearchAsync(new ProcessSearchRequestDto());

            blind.Rows.Select(r => r.InstanceId).Should().Equal(plain);
            blind.Rows.Should().OnlyContain(r => r.CaseKeyValue == null);

            var byKey = await (await ProcessSearchService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                    outsider, TestLog.NoOp,
                    localizers, new NullServiceChangeBus()))
                .SearchAsync(new ProcessSearchRequestDto
                {
                    CaseKeyValue = await CaseKeyValueAsync(world)
                });

            byKey.Rows.Should().BeEmpty();
        }

        [Fact]
        public async Task ManualStartsAreRefusedOncePerMinuteCapIsReachedButARepeatedRequestIsNotAsync()
        {
            var world = await SeedAsync(bind: false);
            var service = await InstanceServiceAsync(world.Administrator, perMinute: "2");
            var repeat = Guid.NewGuid();

            await StartAsync(service, "cap-1", repeat);
            await StartAsync(service, "cap-2");

            var refused = await Record.ExceptionAsync(() => StartAsync(service, "cap-3"));

            refused.Should().BeOfType<ConflictException>().Which.Message.Should().Contain("reached");
            refused!.Message.Should().NotContain("cap-3");

            (await StartAsync(service, "cap-1", repeat)).AlreadyStarted.Should().BeTrue(
                "repeating a request that already started something starts nothing new and is not capped");
            engine.Starts.Should().HaveCount(2);
        }

        [Fact]
        public async Task ManualStartsAreRefusedWhenTheRunningInstanceCeilingIsReachedAsync()
        {
            var world = await SeedAsync(bind: false);

            await InsertInstanceAsync(world, "running-1");
            await InsertInstanceAsync(world, "ended-1", state: 2);

            var service = await InstanceServiceAsync(world.Administrator, concurrent: "2");

            (await StartAsync(service, "ceiling-1")).AlreadyStarted.Should().BeFalse();

            (await Record.ExceptionAsync(() => StartAsync(service, "ceiling-2"))).Should()
                .BeOfType<ConflictException>();

            var roomy = await InstanceServiceAsync(world.Administrator, concurrent: "50");

            (await StartAsync(roomy, "ceiling-3")).AlreadyStarted.Should().BeFalse();
        }

        [Fact]
        public async Task TheDefaultCapsAreSensibleAndApplyWhenNoSettingIsGivenAsync()
        {
            ProcessInstanceService.DefaultManualStartsPerMinute.Should().Be(60);
            ProcessInstanceService.DefaultManualConcurrentInstances.Should().Be(200);

            var world = await SeedAsync(bind: false);
            var service = await InstanceServiceAsync(world.Administrator);

            (await StartAsync(service, "default-1")).AlreadyStarted.Should().BeFalse();
        }

        private async Task<string> CaseKeyValueAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.Case.Where(w => w.Id == world.CaseId).Select(s => s.CaseKeyValue).FirstAsync();
        }
    }
}