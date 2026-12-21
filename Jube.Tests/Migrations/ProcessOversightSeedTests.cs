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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ProcessOversightSeedTests(DatabaseFixture fx)
    {
        private const string Summary = """
                                       select concat_ws(',',
                                           (select count(distinct "ProcessTypeId") from "ProcessDefinition" where "Deleted" = 0 and "ProcessTypeId" is not null),
                                           (select count(*) from "ProcessHook" where "Name" = 'Summarise new cases' and not "Enabled" and "VariableMappingJson" like '%caseId%'),
                                           (select count(*) > 0 from "ProcessHook" where "Description" is not null and "Deleted" = 0),
                                           (select count(*) from "ProcessBinding" where "EntityKindId" = 7 and not "Enabled" and "Deleted" = 0),
                                           (select count(*) from "ProcessBinding" where "EntityKindId" = 4 and "DecisionKindId" = 1 and "ExpireAfterValue" = 2
                                            and "ExpireAfterInterval" = 'd' and "ExpireAfterHours" = 48 and "Deleted" = 0),
                                           (select count(*) from "ProcessBinding"),
                                           (select count(*) from "ProcessHook"),
                                           (select count(*) from "ProcessDefinition"),
                                           (select count(*) from "ProcessDefinitionVersion"))
                                       """;

        private static async Task SeedAsync(DbContext db, int tenant)
        {
            await new ProcessLibraryInstaller(db, new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                    TestLog.NoOp)
                .InstallTenantAsync(tenant);

            await new ProcessDemonstrationSeeder(db).SeedAsync();
        }

        [Fact]
        public async Task TheProcessDemonstrationShowsEveryTypeADisabledEventAndHoldBindingAndSeedsOnceAsync()
        {
            await using var db = fx.GetDbContext();

            var tenant = await db.ExecuteAsync<int>("""
                                                    select m."TenantRegistryId" from "EntityAnalysisModel" m
                                                    where m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid and coalesce(m."Deleted", 0) = 0
                                                    """);

            await SeedAsync(db, tenant);

            var first = await db.ExecuteAsync<string>(Summary);

            first.Should().StartWith("4,1,t,1,1,");

            await SeedAsync(db, tenant);

            (await db.ExecuteAsync<string>(Summary)).Should().Be(first);
        }
    }
}