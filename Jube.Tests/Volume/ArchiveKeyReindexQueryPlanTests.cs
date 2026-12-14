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
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetArchiveKeyReindexBoundaryQuery;
using Jube.Data.Query.UpsertArchiveKeyReindexBatchQuery;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Migrations;
using Npgsql;
using Xunit;

namespace Jube.Test.Volume
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyReindexQueryPlanTests(DatabaseFixture fx)
    {
        private static void Walk(JsonElement plan, List<(string Node, string? Relation, string? Index)> nodes)
        {
            nodes.Add((plan.GetProperty("Node Type").GetString()!,
                plan.TryGetProperty("Relation Name", out var relation) ? relation.GetString() : null,
                plan.TryGetProperty("Index Name", out var index) ? index.GetString() : null));

            if (!plan.TryGetProperty("Plans", out var children))
            {
                return;
            }

            foreach (var child in children.EnumerateArray())
            {
                Walk(child, nodes);
            }
        }

        private async Task<(List<(string Node, string? Relation, string? Index)> Nodes, string Json)> ExplainAsync(
            string sql, bool withoutSort, params NpgsqlParameter[] parameters)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            if (withoutSort)
            {
                await using var setting = new NpgsqlCommand("set enable_sort = off", connection);
                await setting.ExecuteNonQueryAsync();
            }

            await using var command = new NpgsqlCommand("EXPLAIN (FORMAT JSON) " + sql, connection);
            command.Parameters.AddRange(parameters);

            var json = (string)(await command.ExecuteScalarAsync())!;
            using var document = JsonDocument.Parse(json);
            var nodes = new List<(string, string?, string?)>();

            Walk(document.RootElement[0].GetProperty("Plan"), nodes);

            return (nodes, json);
        }

        [Fact]
        public async Task
            TheBatchStatementReachesArchiveByPrimaryKeyRangeAndProbesArchiveKeyByTheUniqueIndexWithoutScanningItAsync()
        {
            await using var seed = await ArchiveKeyUpgradeSeedScope.CreateAsync(fx);

            await new Jube.Migrations.ArchiveKeyUpgrade.ArchiveKeyUpgradeRunner(fx.ConnectionString, _ => { }, 5)
                .RunAsync();

            await seed.Value.ExecuteAsync(
                "update \"ArchiveKeyReindex\" set \"StatusId\" = 3, \"LastArchiveId\" = 0, \"CompletedDate\" = null where \"EntityAnalysisModelId\" = any(@models)",
                ("models", seed.Value.Models.ToArray()));

            await seed.Value.ExecuteAsync("analyze \"Archive\"");
            await seed.Value.ExecuteAsync("analyze \"ArchiveKey\"");
            await seed.Value.ExecuteAsync("analyze \"ArchiveKeyReindex\"");

            var lo = seed.Value.ArchiveIds.Min() - 1;
            var hi = seed.Value.ArchiveIds.Max();

            var (nodes, json) = await ExplainAsync(UpsertArchiveKeyReindexBatchQuery.Statement, false,
                new NpgsqlParameter("lo", lo), new NpgsqlParameter("hi", hi),
                new NpgsqlParameter("now", NpgsqlTypes.NpgsqlDbType.Timestamp) { Value = System.DateTime.UtcNow });

            nodes.Where(n => n is { Node: "Seq Scan", Relation: "Archive" }).Should().BeEmpty();
            nodes.Where(n => n is { Node: "Seq Scan", Relation: "ArchiveKey" }).Should().BeEmpty();
            nodes.Should().Contain(n => n.Relation == "Archive" && n.Index == "PK_Archive");
            json.Should().Contain("\"Conflict Arbiter Indexes\": [\"IX_ArchiveKey_Entry_Kind_Key\"]");
        }

        [Fact]
        public async Task TheBoundaryStatementWalksArchiveByPrimaryKeyRangeAsync()
        {
            await using var seed = await ArchiveKeyUpgradeSeedScope.CreateAsync(fx);

            await seed.Value.ExecuteAsync("analyze \"Archive\"");

            var (nodes, _) = await ExplainAsync(GetArchiveKeyReindexBoundaryQuery.Statement, true,
                new NpgsqlParameter("lo", seed.Value.ArchiveIds.Min() - 1),
                new NpgsqlParameter("hwm", seed.Value.ArchiveIds.Max()),
                new NpgsqlParameter("models", seed.Value.Models.ToArray()),
                new NpgsqlParameter("batch", 10_000));

            nodes.Where(n => n is { Node: "Seq Scan", Relation: "Archive" }).Should().BeEmpty();
            nodes.Should().Contain(n => n.Relation == "Archive" && n.Index == "PK_Archive");
        }
    }
}