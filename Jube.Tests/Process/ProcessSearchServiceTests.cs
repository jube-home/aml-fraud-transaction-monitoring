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
using Jube.Dto.Repository.ProcessSearch;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessSearch;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessSearchServiceTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private Task<ProcessSearchService> ServiceAsync(string user)
        {
            return ProcessSearchService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        private async Task<int> VersionOfAsync(GovernedDecisionWorld world, string key)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from v in dbContext.ProcessDefinitionVersion
                join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                where d.TenantRegistryId == world.Tenant && d.DefinitionKey == key
                select v.Id).FirstAsync();
        }

        private async Task<long> InsertAsync(
            GovernedDecisionWorld world, string businessKey, Action<ProcessInstance>? change = null,
            string key = ProcessKey)
        {
            await using var dbContext = Fixture.GetDbContext();

            var row = new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = key,
                DefinitionVersionId = await VersionOfAsync(world, key),
                BusinessKey = businessKey,
                DedupKey = $"search:{Guid.NewGuid():N}",
                EngineInstanceId = $"search-{Guid.NewGuid():N}",
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow.AddHours(-1),
                StateId = 1,
                WaitingOnKindId = 5,
                MirroredDate = DateTime.UtcNow
            };

            change?.Invoke(row);

            return await dbContext.InsertWithInt64IdentityAsync(row);
        }

        private async Task<string> RoleOfAsync(string user)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from u in dbContext.UserRegistry
                join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                where u.Name == user
                select r.Name).FirstAsync();
        }

        private static async Task<List<long>> PagesAsync(ProcessSearchService service, ProcessSearchRequestDto query,
            int pageSize)
        {
            var seen = new List<long>();

            query.Limit = pageSize;
            query.Cursor = null;

            for (var page = 0; page < 20; page++)
            {
                var result = await service.SearchAsync(query);

                seen.AddRange(result.Rows.Select(r => r.InstanceId));

                if (result.NextCursor is null)
                {
                    break;
                }

                query.Cursor = result.NextCursor;
            }

            return seen;
        }

        [Fact]
        public async Task StateDefinitionBusinessKeyAndStartedUserFiltersNarrowTheResultAndTheFacetsCountItAsync()
        {
            var world = await SeedAsync();

            await SeedProcessAsync(world.Tenant, "second-process", []);

            var running = await InsertAsync(world, "1001");
            var done = await InsertAsync(world, "1002", r =>
            {
                r.StateId = 2;
                r.EndedDate = DateTime.UtcNow;
                r.Outcome = "approved";
            });
            var cancelled = await InsertAsync(world, "1003", r =>
            {
                r.StateId = 4;
                r.EndedDate = DateTime.UtcNow;
            });
            var other = await InsertAsync(world, "1004", r => r.StartedUser = "someone-else", "second-process");
            var service = await ServiceAsync(world.Administrator);

            (await service.SearchAsync(new ProcessSearchRequestDto())).Total.Should().Be(4);

            var runningOnly = await service.SearchAsync(new ProcessSearchRequestDto { State = "running" });

            runningOnly.Rows.Select(r => r.InstanceId).Should().BeEquivalentTo([running, other]);
            runningOnly.ByState.Should().Contain(f => f.Name == "COMPLETED" && f.Count == 1)
                .And.Contain(f => f.Name == "CANCELLED" && f.Count == 1)
                .And.Contain(f => f.Name == "RUNNING" && f.Count == 2, "state facets ignore the state filter");

            var ended = await service.SearchAsync(new ProcessSearchRequestDto { State = "completed" });

            ended.Rows.Select(r => r.InstanceId).Should().BeEquivalentTo([done, cancelled]);
            ended.Rows.Single(r => r.InstanceId == done).Should().Match<ProcessSearchRowDto>(r =>
                r.StateId == (int)ProcessSearchRowState.Completed && r.Outcome == "approved" && r.EndedDate != null);
            ended.Rows.Single(r => r.InstanceId == cancelled).StateId.Should().Be((int)ProcessSearchRowState.Cancelled);

            (await service.SearchAsync(new ProcessSearchRequestDto { DefinitionKey = "second-process" })).Rows
                .Select(r => r.InstanceId).Should().Equal(other);
            (await service.SearchAsync(new ProcessSearchRequestDto { BusinessKey = "1003" })).Rows
                .Select(r => r.InstanceId).Should().Equal(cancelled);
            (await service.SearchAsync(new ProcessSearchRequestDto { StartedUser = "someone-else" })).Total.Should()
                .Be(1);

            var all = await service.SearchAsync(new ProcessSearchRequestDto());

            all.ByDefinition.Should().Contain(f => f.Name == ProcessKey && f.Count == 3)
                .And.Contain(f => f.Name == "second-process" && f.Count == 1);
            all.Rows.Single(r => r.InstanceId == other).DefinitionName.Should().Be("second-process");
        }

        [Fact]
        public async Task WaitingOnStepOverdueIncidentAndDateFiltersEachSelectTheirRowsAsync()
        {
            var world = await SeedAsync();
            var role = await RoleOfAsync(world.Administrator);
            var now = DateTime.UtcNow;

            var mineByRole = await InsertAsync(world, "2001", r =>
            {
                r.WaitingOnKindId = 1;
                r.WaitingOnName = role;
                r.CurrentStepKey = "review";
                r.CurrentStepName = "Review";
            });
            var mineByPerson = await InsertAsync(world, "2002", r =>
            {
                r.WaitingOnKindId = 2;
                r.WaitingOnName = world.Administrator;
                r.CurrentStepKey = "approve";
                r.CurrentStepName = "Approve";
                r.Overdue = true;
                r.DueDate = now.AddHours(-1);
            });
            var theirs = await InsertAsync(world, "2003", r =>
            {
                r.WaitingOnKindId = 2;
                r.WaitingOnName = world.Approver;
                r.HasIncident = true;
                r.CreatedDate = now.AddDays(-10);
            });
            var timer = await InsertAsync(world, "2004");
            var service = await ServiceAsync(world.Administrator);

            (await IdsAsync(new ProcessSearchRequestDto { WaitingOn = "me" })).Should()
                .BeEquivalentTo([mineByRole, mineByPerson]);
            (await IdsAsync(new ProcessSearchRequestDto { WaitingOn = "any" })).Should()
                .BeEquivalentTo([mineByRole, mineByPerson, theirs]);
            (await IdsAsync(new ProcessSearchRequestDto { WaitingOn = "none" })).Should().Equal(timer);
            (await IdsAsync(new ProcessSearchRequestDto { StepKey = "approve" })).Should().Equal(mineByPerson);
            (await IdsAsync(new ProcessSearchRequestDto { Overdue = true })).Should().Equal(mineByPerson);
            (await IdsAsync(new ProcessSearchRequestDto { HasIncident = true })).Should().Equal(theirs);
            (await IdsAsync(new ProcessSearchRequestDto { StartedFrom = now.AddDays(-2) })).Should().NotContain(theirs);
            (await IdsAsync(new ProcessSearchRequestDto { StartedTo = now.AddDays(-2) })).Should().Equal(theirs);

            (await Record.ExceptionAsync(async () =>
                    await service.SearchAsync(new ProcessSearchRequestDto { WaitingOn = "nobody" })))
                .Should().BeOfType<DtoValidationException>();

            return;

            async Task<List<long>> IdsAsync(ProcessSearchRequestDto query) =>
                [.. (await service.SearchAsync(query)).Rows.Select(r => r.InstanceId)];
        }

        [Fact]
        public async Task TheCaseKeyValueFindsInstancesOfThatCaseAndRowsCarryTheCaseAsync()
        {
            var world = await SeedAsync();
            var caseRow = await ReadCaseAsync(world);
            var onCase = await InsertAsync(world, world.CaseId.ToString());

            await InsertAsync(world, (world.CaseId + 7).ToString());

            var service = await ServiceAsync(world.Administrator);
            var found = await service.SearchAsync(new ProcessSearchRequestDto { CaseKeyValue = caseRow.CaseKeyValue });

            found.Rows.Should().ContainSingle().Which.Should().Match<ProcessSearchRowDto>(r =>
                r.InstanceId == onCase && r.CaseId == world.CaseId && r.CaseKeyValue == caseRow.CaseKeyValue);
            (await service.SearchAsync(new ProcessSearchRequestDto { CaseKeyValue = "no-such-case" })).Total.Should()
                .Be(0);
        }

        [Fact]
        public async Task KeysetPagingIsStableAcrossPagesForEverySortIncludingTiesAsync()
        {
            var world = await SeedAsync();
            var tied = DateTime.UtcNow.AddHours(-3);
            var ids = new List<long>();

            for (var i = 0; i < 7; i++)
            {
                var n = i;

                ids.Add(await InsertAsync(world, $"300{i}", r =>
                {
                    r.CreatedDate = n < 3 ? tied : DateTime.UtcNow.AddMinutes(-n * 7);
                    r.DueDate = n % 2 == 0 ? DateTime.UtcNow.AddHours(n) : null;
                    r.LastChangeDate = n % 3 == 0 ? null : DateTime.UtcNow.AddMinutes(-n);
                }));
            }

            var service = await ServiceAsync(world.Administrator);

            foreach (var sort in new[] { "started", "age", "due", "lastChange" })
            {
                foreach (var descending in new[] { true, false })
                {
                    var whole = await PagesAsync(service,
                        new ProcessSearchRequestDto { Sort = sort, Descending = descending }, 200);
                    var paged = await PagesAsync(service,
                        new ProcessSearchRequestDto { Sort = sort, Descending = descending }, 2);

                    whole.Should().BeEquivalentTo(ids);
                    paged.Should().Equal(whole, $"paging by {sort} descending={descending} must match one big page");
                    paged.Distinct().Should().HaveCount(7);
                }
            }

            var first = await service.SearchAsync(new ProcessSearchRequestDto { Limit = 3 });

            first.Total.Should().Be(7);
            first.Rows.Should().HaveCount(3);
            first.NextCursor.Should().NotBeNull();

            (await Record.ExceptionAsync(async () => await service.SearchAsync(new ProcessSearchRequestDto
                { Sort = "due", Cursor = first.NextCursor }))).Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(async () => await service.SearchAsync(new ProcessSearchRequestDto
                { Cursor = "not-a-cursor" }))).Should().BeOfType<DtoValidationException>();
        }

        [Fact]
        public async Task SomeoneWithoutTheViewPermissionIsRefusedAndAnotherTenantsInstancesAreNeverShownAsync()
        {
            var world = await SeedAsync();
            var strangers = await SeedAsync();

            await InsertAsync(world, "4001");
            await InsertAsync(strangers, "4002");

            (await Record.ExceptionAsync(async () =>
                    await (await ServiceAsync(world.Requester)).SearchAsync(new ProcessSearchRequestDto())))
                .Should().BeOfType<ForbiddenException>();
            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Requester)).StatisticsAsync()))
                .Should().BeOfType<ForbiddenException>();
            (await Record.ExceptionAsync(async () => await ProcessSearchService.CreateAsync(
                    Track(Fixture.GetApplicationDbContext()),
                    null, TestLog.NoOp, localizers, new NullServiceChangeBus()))).Should()
                .BeOfType<NotAuthenticatedException>();

            var mine = await (await ServiceAsync(world.Administrator)).SearchAsync(new ProcessSearchRequestDto());

            mine.Rows.Select(r => r.BusinessKey).Should().Equal("4001");
        }

        [Fact]
        public async Task AnInstanceOfAProcessThatNeedsAPermissionTheCallerLacksIsHiddenAsync()
        {
            var world = await SeedAsync();

            await SeedProcessAsync(world.Tenant, "restricted", []);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessDefinitionVersion
                    // ReSharper disable once AccessToDisposedClosure
                    .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                     && d.TenantRegistryId == world.Tenant
                                                                     && d.DefinitionKey == "restricted"))
                    .Set(s => s.RequiredPermissionsJson, "[999]").UpdateAsync();
            }

            await InsertAsync(world, "5001");
            await InsertAsync(world, "5002", null, "restricted");

            var service = await ServiceAsync(world.Administrator);

            (await service.SearchAsync(new ProcessSearchRequestDto())).Rows.Select(r => r.BusinessKey).Should()
                .Equal("5001");
            (await service.StatisticsAsync()).Should().NotContain(r => r.DefinitionKey == "restricted");
        }

        [Fact]
        public async Task StatisticsGiveRunningOverdueIncidentAndRecentlyCompletedPerProcessAndStepAsync()
        {
            var world = await SeedAsync();

            await InsertAsync(world, "6001", r =>
            {
                r.CurrentStepKey = "review";
                r.CurrentStepName = "Review";
                r.Overdue = true;
            });
            await InsertAsync(world, "6002", r =>
            {
                r.CurrentStepKey = "review";
                r.CurrentStepName = "Review";
                r.HasIncident = true;
            });
            await InsertAsync(world, "6003", r =>
            {
                r.CurrentStepKey = "notify";
                r.CurrentStepName = "Notify";
            });
            await InsertAsync(world, "6004", r =>
            {
                r.StateId = 2;
                r.EndedDate = DateTime.UtcNow.AddHours(-2);
            });
            await InsertAsync(world, "6005", r =>
            {
                r.StateId = 2;
                r.EndedDate = DateTime.UtcNow.AddDays(-3);
            });

            await using (var dbContext = Fixture.GetDbContext())
            {
                var started = DateTime.UtcNow.AddMinutes(-30);

                foreach (var minutes in new[] { 2, 4 })
                {
                    await dbContext.InsertAsync(new ProcessStepLedger
                    {
                        TenantRegistryId = world.Tenant,
                        ExternalTaskId = $"x-{Guid.NewGuid():N}",
                        Topic = "jube.notify",
                        ProcessInstanceId = "any",
                        DefinitionKey = ProcessKey,
                        ActivityId = "notify",
                        StatusId = 2,
                        Attempts = 1,
                        StartedDate = started,
                        FinishedDate = started.AddMinutes(minutes)
                    });
                }
            }

            var rows = await (await ServiceAsync(world.Administrator)).StatisticsAsync();
            var total = rows.Single(r => r is { DefinitionKey: ProcessKey, StepKey: null });

            total.Should().Match<ProcessStatisticsRowDto>(r => r.Running == 3 && r.Overdue == 1 && r.Incidents == 1
                                                               && r.CompletedLast24Hours == 1);

            var review = rows.Single(r => r.StepKey == "review");

            review.Should().Match<ProcessStatisticsRowDto>(r => r.Running == 2 && r.Overdue == 1 && r.Incidents == 1
                                                                && r.StepName == "Review");
            review.AverageMinutesInStep.Should().BeNull("a person's task is not in the step ledger");
            rows.Single(r => r.StepKey == "notify").AverageMinutesInStep.Should().BeApproximately(3, 0.05);
        }
    }
}