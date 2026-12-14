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
using Jube.Dto.Options;
using Jube.Data.Poco;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessMap;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessMapServiceTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private Task<ProcessMapService> ServiceAsync(string user)
        {
            return ProcessMapService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        private async Task<Guid> ModelGuidAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.EntityAnalysisModel.Where(w => w.Id == world.ModelId).Select(s => s.Guid)
                .FirstAsync();
        }

        private async Task InsertRunningInstanceAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var version = await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Select(s => s.Id).FirstAsync();

            await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"map:{Guid.NewGuid():N}",
                EngineInstanceId = $"map-{Guid.NewGuid():N}",
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow,
                StateId = 1
            });
        }

        [Fact]
        public async Task TheMapShowsTheModelItsWorkflowTheBoundProcessAndWhoStartsOrDecidesAsync()
        {
            var world = await SeedAsync();
            var map = await (await ServiceAsync(world.Administrator)).GetAsync(await ModelGuidAsync(world));

            map.Nodes.Select(n => n.KindId).Should()
                .Contain([(int)ProcessMapKind.Model, (int)ProcessMapKind.Workflow, (int)ProcessMapKind.Process]);
            map.Nodes.Should().Contain(n => n.KindId == (int)ProcessMapKind.Process && n.Name == ProcessKey);
            map.Hosts.Should().Contain(h => h.HostKindId == (int)ProcessMapKind.Workflow && h.ProcessKey == ProcessKey
                && h.Starts == "Decides closing the case" && h.Enabled);
            map.Edges.Should().Contain(e => e.To == $"process:{ProcessKey}");
            map.Nodes.Should().Contain(n => n.KindId == (int)ProcessMapKind.Status,
                "every status is shown whether or not it has a process");
        }

        [Fact]
        public async Task AMapForAModelWithNothingAttachedIsEmptyAndAnotherTenantsModelIsNeverShownAsync()
        {
            var world = await SeedAsync(bind: false);
            var service = await ServiceAsync(world.Administrator);

            (await service.GetAsync(await ModelGuidAsync(world))).Hosts.Should().BeEmpty();
            (await service.GetAsync(Guid.NewGuid())).Nodes.Should().BeEmpty();
        }

        [Fact]
        public async Task TheCaseStatesCountRunningInstancesAndMarkWhatWaitsOnTheCallerAsync()
        {
            var world = await SeedAsync();

            await InsertRunningInstanceAsync(world);

            var service = await ServiceAsync(world.Administrator);
            var states = await service.CaseStatesAsync([world.CaseId, world.CaseId + 1000],
                new HashSet<int> { world.CaseId + 1000 });

            states.Single(s => s.CaseId == world.CaseId).Should()
                .Match<Jube.Dto.Repository.ProcessMap.ProcessMapCaseStateDto>(s => s.Running == 1 && !s.WaitingOnMe);
            states.Single(s => s.CaseId == world.CaseId + 1000).Should()
                .Match<Jube.Dto.Repository.ProcessMap.ProcessMapCaseStateDto>(s => s.Running == 0 && s.WaitingOnMe);
        }

        [Fact]
        public async Task
            TheAgentReadOfTheCaseStatesCountsRunningInstancesAndNeverMarksATaskWaitingWithoutAnEngineAsync()
        {
            var world = await SeedAsync();

            await InsertRunningInstanceAsync(world);

            var states = await (await ServiceAsync(world.Administrator)).ListCaseStatesAsync(
                [world.CaseId, world.CaseId, world.CaseId + 1000]);

            states.Should().HaveCount(2);
            states.Single(s => s.CaseId == world.CaseId).Should()
                .Match<Jube.Dto.Repository.ProcessMap.ProcessMapCaseStateDto>(s => s.Running == 1 && !s.WaitingOnMe);
            states.Single(s => s.CaseId == world.CaseId + 1000).Running.Should().Be(0);

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Requester))
                    .ListCaseStatesAsync([world.CaseId])))
                .Should().BeOfType<ForbiddenException>();
        }

        [Fact]
        public async Task AskingAboutTooManyCasesOrWithoutThePermissionIsRefusedAsync()
        {
            var world = await SeedAsync();

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Administrator)).CaseStatesAsync(
                [.. Enumerable.Range(1, 201)], new HashSet<int>()))).Should().BeOfType<DtoValidationException>();

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Requester)).GetAsync()))
                .Should().BeOfType<ForbiddenException>();
        }
    }
}