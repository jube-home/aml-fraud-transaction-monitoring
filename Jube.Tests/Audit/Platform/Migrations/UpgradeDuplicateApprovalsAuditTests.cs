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
using System.Threading.Tasks;
using FluentAssertions;
using Npgsql;
using Jube.Test.Infrastructure.SeedStateDatabase;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    public sealed class UpgradeDuplicateApprovalsAuditTests
    {
        [Fact]
        public async Task TheMasterSchemaRefusesADuplicateApprovalSoTheUpgradeNeverMeetsOneAsync()
        {
            await using var database = await SeedStateDatabase.CreateAsync(SeedState.Named("intact"));

            var tenantId = await database.ScalarAsync<int>("select min(\"Id\") from \"TenantRegistry\"");

            var modelId = await database.ScalarAsync<int>($"""
                                                           insert into "EntityAnalysisModel" ("Name","TenantRegistryId","Active","Deleted","Version","Guid","CreatedDate","CreatedUser")
                                                           values ('ZzTestDuplicateApprovals', {tenantId}, 1, 0, 2, '{Guid.NewGuid()}', now(), 'ZzTest') returning "Id"
                                                           """);

            // ReSharper disable once AccessToDisposedClosure
            var duplicate = async () => await database.ExecuteAsync($"""
                                                                     insert into "EntityApproval" ("TenantRegistryId","EntityApprovalKindId","EntityId","EntityVersion","StateId","CreatedDate","CreatedUser","Guid")
                                                                     values ({tenantId}, 1, {modelId}, 2, 1, now(), 'ZzTestDuplicate', '{Guid.NewGuid()}'),
                                                                            ({tenantId}, 1, {modelId}, 2, 1, now(), 'ZzTestDuplicate', '{Guid.NewGuid()}');
                                                                     """);

            (await duplicate.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("23505");

            await database.MigrateAsync();

            (await database.ScalarAsync<int>($"""
                                              select count(*) from "EntityApproval" where "EntityId" = {modelId} and "CreatedUser" = 'ZzTestDuplicate'
                                              """)).Should().Be(0);
        }
    }
}