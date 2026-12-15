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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query;
using Jube.Data.Query.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    [Collection(MasterUpgradeCollection.Name)]
    public sealed class UpgradeKeepsApprovalHistoryAuditTests(MasterUpgradeFixture fixture)
    {
        private async Task<List<EntityApprovalRow>> RowsAsync()
        {
            var rows = new List<EntityApprovalRow>();

            await using var connection = new NpgsqlConnection(fixture.Database.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand($"""
                                                         select "EntityId","EntityVersion","StateId","CreatedUser","Note","ReturnedNote","RequiredApprovals"
                                                         from "EntityApproval" where "EntityApprovalKindId" = 1 and "EntityId" = {fixture.ModelId}
                                                         and coalesce("Deleted", 0) = 0
                                                         """, connection);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows.Add(new EntityApprovalRow(reader.GetInt32(0), reader.GetInt32(1),
                    (EntityApprovalState)reader.GetInt32(2), reader.GetString(3),
                    await reader.IsDBNullAsync(4) ? null! : reader.GetString(4),
                    await reader.IsDBNullAsync(5) ? null! : reader.GetString(5),
                    await reader.IsDBNullAsync(6) ? null : reader.GetInt32(6)));
            }

            return rows;
        }

        [Fact]
        public async Task TheApprovedAndRejectedRowsKeepTheirStateUserAndNoteAsync()
        {
            var rows = await RowsAsync();

            rows.Single(r => r.EntityVersion == 1).Should().Match<EntityApprovalRow>(r =>
                r.State == EntityApprovalState.Approved && r.CreatedUser == "ZzTestA");

            rows.Single(r => r.EntityVersion == 2).Should().Match<EntityApprovalRow>(r =>
                r.State == EntityApprovalState.Rejected && r.CreatedUser == "ZzTestB" && r.Note == "no");
        }

        [Fact]
        public async Task TheResolverGivesTheSameAnswersMasterGaveWithOneApprovalRequiredAsync()
        {
            var rows = await RowsAsync();

            EntityApprovalResolver.EffectiveVersion(rows, 3).Should().Be(1);
            EntityApprovalResolver.IsRejected(rows, 2).Should().BeTrue();
            MasterEntityApprovalResolver.EffectiveVersion(rows, 3).Should().Be(1);
        }

        [Fact]
        public async Task TheApprovedRowCarriesTheRequirementOfOneAndTheRejectedRowCarriesNoneAsync()
        {
            var rows = await RowsAsync();

            rows.Single(r => r.EntityVersion == 1).RequiredApprovals.Should().Be(1);
            rows.Single(r => r.EntityVersion == 2).RequiredApprovals.Should().BeNull();
        }
    }
}