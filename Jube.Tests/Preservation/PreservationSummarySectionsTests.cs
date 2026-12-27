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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Preservation.Diff;
using Jube.Service.Repository.Preservation;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PreservationSummarySectionsTests(DatabaseFixture fx)
    {
        private static readonly string[] largeSectionKeys =
            ["exhaustiveTrainingDetail", "exhaustiveDatasetRows", "datasetUploadContent"];

        private readonly PreservationHarness harness = new(fx);

        private async Task SeedAsync(PreservationTenant tenant, string label)
        {
            var first = await harness.CreateModelAsync(tenant, label + "1");
            await harness.CreateModelAsync(tenant, label + "2");
            await harness.CreateModelAsync(tenant, label + "3");
            var deleted = await harness.CreateModelAsync(tenant, label + "4");

            await using var db = fx.GetDbContext();

            await db.GetTable<EntityAnalysisModel>().Where(w => w.Id == deleted)
                .Set(s => s.Deleted, (byte?)1).UpdateAsync();

            var modelGuid = await db.GetTable<EntityAnalysisModel>().Where(w => w.Id == first)
                .Select(s => s.Guid).SingleAsync();

            await InsertTagAsync(db, tenant, first, "live");
            await InsertTagAsync(db, tenant, deleted, "beneathADeletedModel");

            var listId = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelList
            {
                EntityAnalysisModelGuid = modelGuid,
                Name = $"{DatabaseFixture.Prefix}{label}List",
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            await InsertListValueAsync(db, tenant, listId, "a", null);
            await InsertListValueAsync(db, tenant, listId, "b", DateTime.UtcNow.AddDays(30));
            await InsertListValueAsync(db, tenant, listId, "expired", DateTime.UtcNow.AddDays(-30));

            var dictionaryId = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelDictionary
            {
                EntityAnalysisModelGuid = modelGuid,
                Name = $"{DatabaseFixture.Prefix}{label}Dictionary",
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            await InsertKvpAsync(db, tenant, dictionaryId, "k", 0);
            await InsertKvpAsync(db, tenant, dictionaryId, "removed", 1);

            await AdvancedAnalyticsSeed.SeedAsync(db, tenant.Id, first, label);
        }

        private static Task<int> InsertTagAsync(DbContext db, PreservationTenant tenant, int modelId, string name)
        {
            return db.InsertAsync(new EntityAnalysisModelTag
            {
                EntityAnalysisModelId = modelId,
                Name = name,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });
        }

        private static Task<int> InsertListValueAsync(DbContext db, PreservationTenant tenant, int listId, string value,
            DateTime? expiry)
        {
            return db.InsertAsync(new EntityAnalysisModelListValue
            {
                EntityAnalysisModelListId = listId,
                ListValue = value,
                Guid = Guid.NewGuid(),
                DeleteExpiryDate = expiry,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });
        }

        private static Task<int> InsertKvpAsync(DbContext db, PreservationTenant tenant, int dictionaryId, string key,
            byte deleted)
        {
            return db.InsertAsync(new EntityAnalysisModelDictionaryKvp
            {
                EntityAnalysisModelDictionaryId = dictionaryId,
                KvpKey = key,
                KvpValue = 1,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = deleted,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });
        }

        private async Task<Jube.Dto.Repository.Preservation.PreservationSummaryDto> SummaryAsync(
            PreservationTenant tenant)
        {
            await using var db = fx.GetDbContext();
            var service = await PreservationHarness.BuildServiceAsync(db, tenant.UserName);

            return await service.SummaryAsync();
        }

        [Fact]
        public async Task EverySectionCountAndRowEqualsTheFullExportAndItsSizeIsPresentExactlyWhenTheExportsIsAsync()
        {
            var tenant = await harness.CreateTenantAsync("SsA");
            await SeedAsync(tenant, "SsA");

            await using var db = fx.GetDbContext();

            var oracle = PreservationSummariser.Summarise(JObject.Parse(await PreservationHarness.LiveJsonAsync(db,
                tenant.UserName, roles: true, advancedAnalytics: true)));

            var summary = await SummaryAsync(tenant);

            oracle.Should().HaveCount(10);

            foreach (var expected in oracle)
            {
                var actual = summary.Sections.Single(s => s.Key == expected.Key);

                actual.Count.Should().Be(expected.Count, expected.Key);
                actual.Rows.Should().Be(expected.Rows, expected.Key);

                if (expected.Key == "processes")
                {
                    actual.Bytes.Should().Be(0);
                    continue;
                }

                (actual.Bytes > 0).Should().Be(expected.Bytes > 0, expected.Key);
            }

            summary.Sections.Single(s => s.Key == "models").Count.Should().Be(3);
            summary.Sections.Single(s => s.Key == "lists").Rows.Should().Be(2);
            summary.Sections.Single(s => s.Key == "dictionaries").Rows.Should().Be(1);
            summary.Sections.Single(s => s.Key == "roles").Count.Should().Be(1);
            summary.Sections.Single(s => s.Key == "advancedAnalytics").Rows.Should().BeGreaterThan(0);

            summary.TotalBytes.Should().Be(summary.Sections.Where(w => !largeSectionKeys.Contains(w.Key))
                .Sum(s => s.Bytes));
        }

        [Fact]
        public async Task ASummaryWithNoTimeLeftAnswersWithEverySectionAndNothingMeasuredAsync()
        {
            var tenant = await harness.CreateTenantAsync("SsD");
            await SeedAsync(tenant, "SsD");

            await using var db = fx.GetDbContext();
            var service = (await PreservationHarness.BuildServiceAsync(db, tenant.UserName))
                .WithLimits(PreservationLimits.Default with { SummaryBudgetSeconds = 0 });

            var summary = await service.SummaryAsync();

            summary.Sections.Should().HaveCount(13);
            summary.Sections.Where(w => w.Key != "advancedAnalytics").Should()
                .OnlyContain(o => o.Count == 0 && o.Rows == 0 && o.Bytes == 0);
            summary.TotalBytes.Should().Be(0);
            summary.Warnings.Should().BeEmpty();
            summary.MaximumExportBytes.Should().Be(PreservationLimits.Default.MaximumExportBytes);
        }

        [Fact]
        public async Task AnotherTenantsRowsAreNeverCountedAsync()
        {
            var seeded = await harness.CreateTenantAsync("SsB");
            await SeedAsync(seeded, "SsB");

            var other = await harness.CreateTenantAsync("SsC");
            await harness.CreateModelAsync(other, "SsC");

            var summary = await SummaryAsync(other);

            summary.Sections.Single(s => s.Key == "models").Count.Should().Be(1);
            summary.Sections.Single(s => s.Key == "models").Rows.Should().Be(0);
            summary.Sections.Single(s => s.Key == "lists").Count.Should().Be(0);
            summary.Sections.Single(s => s.Key == "lists").Rows.Should().Be(0);
            summary.Sections.Single(s => s.Key == "dictionaries").Count.Should().Be(0);
            summary.Sections.Single(s => s.Key == "advancedAnalytics").Rows.Should().Be(0);
            summary.Sections.Single(s => s.Key == "advancedAnalytics").Bytes.Should().Be(0);
            summary.Sections.Single(s => s.Key == "roles").Count.Should().Be(1);
        }
    }
}