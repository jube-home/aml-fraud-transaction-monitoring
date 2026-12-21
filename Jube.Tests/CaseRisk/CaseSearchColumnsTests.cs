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
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseSearch;
using Jube.Service.Exceptions.Query.CaseSearch;
using Jube.Service.Query.CaseSearch;
using Jube.Service.Reactivity;
using Jube.Test.CaseRisk.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using JubeDynamicEnvironment = Jube.DynamicEnvironment.DynamicEnvironment;

namespace Jube.Test.CaseRisk
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseSearchColumnsTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly string connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                                          ?? Environment.GetEnvironmentVariable("ConnectionString")
                                                          ?? string.Empty;

        private static readonly JubeDynamicEnvironment dynamicEnvironment = TestDynamicEnvironment.Create(
            new Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString,
                ["ReportConnectionString"] = connectionString
            });

        private static readonly string payloadName = "CaseColumns" + Guid.NewGuid().ToString("N")[..8];

        private readonly CaseRiskSeeder seeder = new(fx);

        private string Me => fx.Seed.UserWithPermission;
        private string Other => fx.Seed.UserWithPermissionNoApproval;

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            // ReSharper disable once AccessToDisposedClosure
            await dbContext.GetTable<CaseWorkflowFilterRole>().Where(w => dbContext.GetTable<CaseWorkflowFilter>()
                // ReSharper disable once AccessToDisposedClosure
                .Where(f => dbContext.CaseWorkflow.Where(c => seeder.WorkflowGuids.Contains(c.Guid))
                    .Select(c => c.Id).Contains(f.CaseWorkflowId ?? 0)).Select(f => f.Guid)
                .Contains(w.CaseWorkflowFilterGuid)).DeleteAsync();
            // ReSharper disable once AccessToDisposedClosure
            await dbContext.GetTable<CaseWorkflowFilter>().Where(w => dbContext.CaseWorkflow
                .Where(c => seeder.WorkflowGuids.Contains(c.Guid)).Select(c => c.Id)
                .Contains(w.CaseWorkflowId ?? 0)).DeleteAsync();
            await dbContext.GetTable<CaseSearchFilter>()
                .Where(w => seeder.WorkflowGuids.Contains(w.CaseWorkflow.Guid)).DeleteAsync();
            await dbContext.GetTable<EntityAnalysisModelRequestXpath>().Where(w => w.Name == payloadName)
                .DeleteAsync();
            await seeder.CleanAsync(dbContext);
        }

        private static Task<CaseSearchService> BuildAsync(DbContext dbContext, string? user) =>
            CaseSearchService.CreateAsync(dbContext, user, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                dynamicEnvironment, TestLog.NoOp);

        private async Task<CaseRiskSeeded> WorkflowAsync(DbContext dbContext, params string[] users)
        {
            var workflow = await seeder.SeedWorkflowAsync(dbContext);
            await seeder.GrantAsync(dbContext, workflow, users.Length == 0 ? [Me] : users);

            return workflow;
        }

        private static string Select(params (string Id, string Value)[] rules) => JsonSerializer.Serialize(new
        {
            condition = "AND",
            rules = rules.Select(r => new
            {
                id = r.Id,
                field = r.Id,
                type = "string",
                input = "radio",
                @operator = "order",
                value = r.Value
            })
        });

        private async Task<Guid> SavedAsync(DbContext dbContext, CaseRiskSeeded workflow, string selectJson,
            string name = "Columns")
        {
            var tenant = await dbContext.UserInTenant.Where(u => u.User == Me).Select(u => u.TenantRegistryId)
                .FirstAsync();
            var filters = new CaseSearchFilterRepository(dbContext, Me, tenant);

            return (await filters.InsertAsync(new CaseSearchFilter
            {
                CaseWorkflowId = (await filters.GetAccessibleCaseWorkflowIdAsync(workflow.WorkflowGuid))!.Value,
                Name = name,
                FilterJson = "{\"condition\":\"AND\",\"rules\":[]}",
                SelectJson = selectJson
            })).Guid;
        }

        private static CaseSearchRequestDto Request(CaseRiskSeeded workflow, Guid saved,
            CaseSearchSort sort = CaseSearchSort.Filter, int take = 50, int skip = 0) => new()
        {
            CaseWorkflowGuid = workflow.WorkflowGuid,
            CaseSearchFilterGuid = saved,
            Sort = sort,
            Take = take,
            Skip = skip
        };

        private static List<int> Ids(CaseSearchPageDto page) => [.. page.Rows.Select(r => r.CaseId)];

        [Fact]
        public async Task AFilterThatStoresColumnsReturnsThemInStoredOrderWithoutWhatEveryListAlreadyShowsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var created = new DateTime(2026, 10, 20, 9, 30, 0, DateTimeKind.Utc);
            var id = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "ONE",
                diary: 1, diaryDate: created.AddDays(2));
            await dbContext.Case.Where(w => w.Id == id).Set(s => s.CreatedDate, created).UpdateAsync();

            var saved = await SavedAsync(dbContext, workflow, Select(("CaseKey", "ASC"), ("CaseKeyValue", "DESC"),
                ("CreatedDate", "DESC"), ("Id", "ASC"), ("ClosedStatusId", "ASC"), ("Locked", "ASC"),
                ("LockedUser", "ASC"), ("CaseWorkflowStatus", "ASC"), ("Diary", "ASC"), ("Priority", "ASC"),
                ("Rating", "ASC")));

            var page = await service.RunAsync(Request(workflow, saved));

            page.FilterSorted.Should().BeTrue();
            page.Columns.Select(c => c.Field).Should().Equal("CreatedDate", "ClosedStatusId", "Diary", "Priority",
                "Rating");
            page.Columns.Select(c => c.KindId).Should().Equal((int)CaseSearchColumnKind.Date,
                (int)CaseSearchColumnKind.ClosedStatus, (int)CaseSearchColumnKind.YesNo,
                (int)CaseSearchColumnKind.Priority, (int)CaseSearchColumnKind.Number);

            var values = page.Rows.Single().ColumnValues;

            values.Should().Equal(created.ToString("o"), 0L, 1L, 3L, 0L);
        }

        [Fact]
        public async Task TheFilterSortAppliesRuleByRuleIncludingAColumnLeftOutAndPagesStablyAcrossTwoPagesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var ids = new Dictionary<string, List<int>> { ["A"] = [], ["B"] = [], ["C"] = [] };

            foreach (var key in new[] { "B", "C", "A", "C", "B" })
            {
                ids[key].Add(await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: key));
            }

            var saved = await SavedAsync(dbContext, workflow, Select(("CaseKeyValue", "DESC")));
            var expected = ids["C"].Order().Concat(ids["B"].Order()).Concat(ids["A"]).ToList();

            var first = await service.RunAsync(Request(workflow, saved, take: 2));
            var second = await service.RunAsync(Request(workflow, saved, take: 2, skip: 2));
            var third = await service.RunAsync(Request(workflow, saved, take: 2, skip: 4));

            first.Sort.Should().Be((int)CaseSearchSort.Filter);
            first.FilterSorted.Should().BeTrue();
            first.Columns.Should().BeEmpty();
            first.Total.Should().Be(5);
            Ids(first).Concat(Ids(second)).Concat(Ids(third)).Should().Equal(expected);
        }

        [Fact]
        public async Task TheFilterSortKeepsEachRuleInItsDirectionAndTheLaterRuleBreaksTheTiesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var now = DateTime.UtcNow;
            var oldB = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "B");
            var newB = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "B");
            var anA = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "A");
            await dbContext.Case.Where(w => w.Id == oldB).Set(s => s.CreatedDate, now.AddHours(-5)).UpdateAsync();
            await dbContext.Case.Where(w => w.Id == newB).Set(s => s.CreatedDate, now.AddHours(-1)).UpdateAsync();
            await dbContext.Case.Where(w => w.Id == anA).Set(s => s.CreatedDate, now.AddHours(-3)).UpdateAsync();

            var saved = await SavedAsync(dbContext, workflow, Select(("CaseKeyValue", "ASC"), ("CreatedDate", "DESC")));

            Ids(await service.RunAsync(Request(workflow, saved))).Should().Equal(anA, newB, oldB);
        }

        [Theory]
        [InlineData(CaseSearchSort.Age)]
        [InlineData(CaseSearchSort.Newest)]
        public async Task AnExplicitSortOverridesTheFilterSortAndTheColumnsStayAsync(CaseSearchSort sort)
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var now = DateTime.UtcNow;
            var first = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "Z");
            var second = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "M");
            var third = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "A");
            await dbContext.Case.Where(w => w.Id == first).Set(s => s.CreatedDate, now.AddHours(-3)).UpdateAsync();
            await dbContext.Case.Where(w => w.Id == second).Set(s => s.CreatedDate, now.AddHours(-2)).UpdateAsync();
            await dbContext.Case.Where(w => w.Id == third).Set(s => s.CreatedDate, now.AddHours(-1)).UpdateAsync();

            var saved = await SavedAsync(dbContext, workflow, Select(("CaseKeyValue", "ASC"), ("Rating", "ASC")));

            var asFilter = await service.RunAsync(Request(workflow, saved));
            var chosen = await service.RunAsync(Request(workflow, saved, sort));

            Ids(asFilter).Should().Equal(third, second, first);
            Ids(chosen).Should().Equal(sort == CaseSearchSort.Age
                ? new List<int> { first, second, third }
                : new List<int> { third, second, first });
            chosen.Sort.Should().Be((int)sort);
            chosen.FilterSorted.Should().BeTrue();
            chosen.Columns.Select(c => c.Field).Should().Equal("Rating");
            chosen.Rows.Should().OnlyContain(r => r.ColumnValues.Count == 1);
        }

        [Fact]
        public async Task AFilterWithoutColumnsListsAsBeforeAndAskingForTheFilterSortGivesTheTriageOrderAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var low = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "L");
            var high = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "H");
            await seeder.AssessAsync(dbContext, low, 4, 10);
            await seeder.AssessAsync(dbContext, high, 4, 90);

            var saved = await SavedAsync(dbContext, workflow, "{\"condition\":\"AND\",\"rules\":[]}");

            var asFilter = await service.RunAsync(Request(workflow, saved));
            var triage = await service.RunAsync(Request(workflow, saved, CaseSearchSort.Triage));
            var view = await service.RunAsync(new CaseSearchRequestDto
            {
                CaseWorkflowGuid = workflow.WorkflowGuid,
                View = CaseSearchView.All,
                Sort = CaseSearchSort.Filter
            });

            Ids(asFilter).Should().Equal(high, low).And.Equal(Ids(triage));
            asFilter.Sort.Should().Be((int)CaseSearchSort.Triage);
            asFilter.FilterSorted.Should().BeFalse();
            asFilter.Columns.Should().BeEmpty();
            asFilter.Rows.Should().OnlyContain(r => r.ColumnValues.Count == 0);
            view.Sort.Should().Be((int)CaseSearchSort.Triage);
            view.Columns.Should().BeEmpty();
        }

        [Fact]
        public async Task
            AnUnknownOrNoLongerAvailableFieldAnUnsortedRuleOrJsonOfTheWrongShapeIsSkippedNeverAnErrorAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "ANY");

            var saved = await SavedAsync(dbContext, workflow, Select(("NoSuchField", "ASC"),
                ("Payload.NoLongerOnTheModel", "DESC"), ("EntityAnalysisModelInstanceEntryGuid", "ASC"),
                ("DiaryDate", "SIDEWAYS"), ("Rating", "asc"), ("CreatedDate", "ASC")), "Skipped");
            var broken = await SavedAsync(dbContext, workflow, "\"just text\"", "Broken");
            var shapeless = await SavedAsync(dbContext, workflow, "[1,2,3]", "Shapeless");

            var page = await service.RunAsync(Request(workflow, saved));

            page.Columns.Select(c => c.Field).Should().Equal("CreatedDate");
            page.Total.Should().Be(1);

            foreach (var guid in new[] { broken, shapeless })
            {
                var plain = await service.RunAsync(Request(workflow, guid));

                plain.Columns.Should().BeEmpty();
                plain.FilterSorted.Should().BeFalse();
                plain.Total.Should().Be(1);
            }
        }

        [Fact]
        public async Task AHostileStoredColumnCannotInjectSqlAndOnlyEverReachesTheQueryThroughTheAllowListAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var id = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "SAFE");

            var saved = await SavedAsync(dbContext, workflow, Select(
                ("CaseKey\" asc; DROP TABLE \"Case\"; --", "ASC"),
                ("CreatedDate\" desc, (select 1/0) --", "DESC"),
                ("Payload.x') ; DROP TABLE \"Case\"; --", "ASC"),
                ("\"Case\".\"Id\"", "ASC"),
                ("Rating", "ASC; DROP TABLE \"Case\""),
                ("Rating", "DESC\" ; select pg_sleep(30); --"),
                ("1=1", "ASC"),
                ("Rating", "ASC")), "Hostile");

            var page = await service.RunAsync(Request(workflow, saved));

            page.Columns.Select(c => c.Field).Should().Equal("Rating");
            Ids(page).Should().Equal(id);
            (await dbContext.Case.CountAsync(w => w.Id == id)).Should().Be(1);

            var counts = await service.CountsAsync(workflow.WorkflowGuid);

            counts.Single(c => c.Name == "Hostile").Failed.Should().BeFalse();
        }

        [Fact]
        public async Task AHostileRuleTypeOnAStoredColumnIsIgnoredAndNeverFailsTheListAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "TYPED");

            var json = JsonSerializer.Serialize(new
            {
                condition = "AND",
                rules = new object[]
                {
                    new { id = "Rating", field = "x", type = "integer", @operator = "order", value = "ASC" },
                    new { id = "CreatedDate", field = "x", type = "datetime", @operator = "order", value = "DESC" },
                    new { id = "Diary", type = "string", @operator = "order", value = "ASC" },
                    new { id = "Locked", field = "x", type = "string", value = "ASC" }
                }
            });

            var page = await service.RunAsync(Request(workflow, await SavedAsync(dbContext, workflow, json)));

            page.Columns.Select(c => c.Field).Should().Equal("Rating", "CreatedDate");
        }

        [Fact]
        public async Task APayloadFieldTheModelOffersIsAColumnTypedByItsDataTypeAndOrdersByItsValueAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var modelId = await dbContext.CaseWorkflow.Where(w => w.Guid == workflow.WorkflowGuid)
                .Select(w => w.EntityAnalysisModelId!.Value).FirstAsync();

            await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModelRequestXpath
            {
                Guid = Guid.NewGuid(),
                EntityAnalysisModelId = modelId,
                Name = payloadName,
                XPath = "$." + payloadName,
                DataTypeId = 3,
                ReportTable = 0,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedUser = Me,
                CreatedDate = DateTime.UtcNow
            });

            var small = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "S",
                json: "{\"payload\":{\"" + payloadName + "\":2.5}}");
            var large = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "L",
                json: "{\"payload\":{\"" + payloadName + "\":1250.75}}");

            var saved = await SavedAsync(dbContext, workflow, Select(("Payload." + payloadName, "DESC")));

            var page = await service.RunAsync(Request(workflow, saved));

            Ids(page).Should().Equal(large, small);
            page.Columns.Should().ContainSingle().Which.Should().BeEquivalentTo(new CaseSearchColumnDto
            {
                Field = "Payload." + payloadName,
                Label = "Payload." + payloadName,
                KindId = (int)CaseSearchColumnKind.Number
            });
            page.Rows.Select(r => r.ColumnValues.Single()).Should().Equal(1250.75, 2.5);
        }

        [Fact]
        public async Task AWorkflowFilterAnAdministratorDefinedStoresColumnsAndSortsLikeASavedSearchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var tenant = await dbContext.UserInTenant.Where(u => u.User == Me).Select(u => u.TenantRegistryId)
                .FirstAsync();
            var workflowId = (await new CaseSearchFilterRepository(dbContext, Me, tenant)
                .GetAccessibleCaseWorkflowIdAsync(workflow.WorkflowGuid))!.Value;
            var role = await dbContext.UserRegistry.Where(u => u.Name == Me).Select(u => u.RoleRegistryGuid)
                .FirstAsync();
            var guid = Guid.NewGuid();

            await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowFilter
            {
                Guid = guid,
                CaseWorkflowId = workflowId,
                Name = "Administrator columns",
                FilterJson = "{\"condition\":\"AND\",\"rules\":[]}",
                SelectJson = Select(("Rating", "DESC"), ("ClosedStatusId", "ASC")),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedUser = Me,
                CreatedDate = DateTime.UtcNow
            });
            await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowFilterRole
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowFilterGuid = guid,
                RoleRegistryGuid = role,
                Deleted = 0,
                Version = 1,
                CreatedUser = Me,
                CreatedDate = DateTime.UtcNow
            });

            await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "W");

            var page = await service.RunAsync(new CaseSearchRequestDto
            {
                CaseWorkflowGuid = workflow.WorkflowGuid,
                CaseWorkflowFilterGuid = guid,
                Sort = CaseSearchSort.Filter
            });

            page.Sort.Should().Be((int)CaseSearchSort.Filter);
            page.Columns.Select(c => c.Field).Should().Equal("Rating", "ClosedStatusId");
            page.Rows.Single().ColumnValues.Should().Equal(0L, 0L);
        }

        [Fact]
        public async Task ColumnsNeverWidenWhatTheCallerMaySeeAndAnotherWorkflowOrUserIsStillRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await WorkflowAsync(dbContext, Me);
            var elsewhere = await WorkflowAsync(dbContext, Me);
            var service = await BuildAsync(dbContext, Me);
            var mine = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, caseKeyValue: "MINE");
            await seeder.SeedCaseAsync(dbContext, elsewhere, elsewhere.Neutral, caseKeyValue: "ELSEWHERE");

            var saved = await SavedAsync(dbContext, workflow, Select(("CaseKeyValue", "ASC"), ("Rating", "ASC")));

            Ids(await service.RunAsync(Request(workflow, saved))).Should().Equal(mine);

            await Assert.ThrowsAsync<NotFoundException>(() => service.RunAsync(Request(elsewhere, saved)));

            var stranger = await BuildAsync(dbContext, Other);

            await Assert.ThrowsAsync<NotFoundException>(() => stranger.RunAsync(Request(workflow, saved)));
            await Assert.ThrowsAsync<NotFoundException>(() => stranger.RunAsync(new CaseSearchRequestDto
            {
                CaseWorkflowGuid = workflow.WorkflowGuid,
                View = CaseSearchView.All,
                Sort = CaseSearchSort.Filter
            }));
        }
    }
}