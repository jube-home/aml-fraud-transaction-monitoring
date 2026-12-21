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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Data.Query;
using Jube.Data.Query.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure.SeedStateDatabase;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "SeedState")]
    public sealed class UpgradeIsNonInvasiveAuditTests
    {
        private static readonly string[] kindTables =
        [
            "EntityAnalysisModel", "EntityAnalysisModelList", "EntityAnalysisModelListValue",
            "EntityAnalysisModelDictionary",
            "EntityAnalysisModelDictionaryKvp", "EntityAnalysisModelRequestXpath", "EntityAnalysisModelInlineScript",
            "EntityAnalysisModelInlineFunction", "EntityAnalysisModelGatewayRule", "EntityAnalysisModelSanction",
            "EntityAnalysisModelAbstractionRule", "EntityAnalysisModelAbstractionCalculation",
            "EntityAnalysisModelTtlCounter",
            "EntityAnalysisModelHttpAdaptation", "ExhaustiveSearchInstance", "EntityAnalysisModelActivationRule",
            "EntityAnalysisModelTag"
        ];

        public static IEnumerable<object[]> States()
        {
            return UpgradeState.All.Select(s => new object[] { s.Name });
        }

        [Theory]
        [MemberData(nameof(States))]
        public async Task EveryPreExistingRowIsUnchangedAndEveryAddedRowIsAccountedForAsync(string name)
        {
            var state = UpgradeState.Named(name);

            await using var database =
                await SeedStateDatabase.CreateAsync(state.AsSeedState(), state.Fixture, state.Dump);

            await database.PrepareUpgradeProofAsync();

            var before = await EffectiveClientVersionsAsync(database, true);

            await database.MigrateAsync();

            var violations = await database.UpgradeViolationsAsync();
            var after = await EffectiveClientVersionsAsync(database, false);
            var target = await database.TargetAsync();
            var reason = await database.ScalarAsync<string>("""
                                                            select coalesce("Reason", '') from "SeedProvenance"
                                                            where "SeedKey" = 'jube-seed:Target' and "TableName" = 'SeedUnit' and "Deleted" = 0
                                                            order by "Id" desc limit 1
                                                            """);
            var summary = string.Join("; ", violations
                .GroupBy(v => string.Join(" | ", v.Split(" | ").Where((_, i) => i is 0 or 1 or 3)))
                .Select(g => $"{g.Key} x{g.Count()}"));

            using var scope = new AssertionScope();

            violations.Should().BeEmpty(
                $"a pre-existing row changes only under the owner's whitelist, and every added row is a default or a carry-over ({summary})");

            after.Should().BeEquivalentTo(before,
                "every client entity the version 1 engine ran is the version the version 2 engine runs");

            target.Should().Be(state.ExpectedTarget,
                $"the bring-in decides the target once for the database ({reason})");
        }

        [Theory]
        [InlineData("client-example-untouched")]
        [InlineData("client-example-edited")]
        [InlineData("client-only-no-example")]
        public async Task AUsedDatabaseGainsNoUserCaseOrTransactionAsync(string name)
        {
            var state = UpgradeState.Named(name);

            await using var database =
                await SeedStateDatabase.CreateAsync(state.AsSeedState(), state.Fixture, state.Dump);

            var users = await database.ScalarAsync<int>("""select count(*)::int from "UserRegistry" """);
            var cases = await database.ScalarAsync<int>("""select count(*)::int from "Case" """);
            var archive = await database.ScalarAsync<long>("""select count(*) from "Archive" """);
            var models = await database.ScalarAsync<int>("""select count(*)::int from "EntityAnalysisModel" """);

            await database.MigrateAsync();

            using var scope = new AssertionScope();

            (await database.ScalarAsync<int>("""select count(*)::int from "UserRegistry" """)).Should().Be(users);
            (await database.ScalarAsync<int>("""select count(*)::int from "Case" """)).Should().Be(cases);
            (await database.ScalarAsync<long>("""select count(*) from "Archive" """)).Should().Be(archive);
            (await database.ScalarAsync<int>("""select count(*)::int from "EntityAnalysisModel" """)).Should().Be(
                models,
                "nothing is recreated and no demonstration copy is made on a database that has been used");
        }

        private static async Task<Dictionary<string, int>> EffectiveClientVersionsAsync(SeedStateDatabase database,
            bool master)
        {
            var effective = new Dictionary<string, int>();

            await using var connection = new NpgsqlConnection(database.ConnectionString);
            await TransientStep.OpenAsync(connection);

            for (var kind = 1; kind <= kindTables.Length; kind++)
            {
                var table = kindTables[kind - 1];

                var current = new Dictionary<int, int>();

                await using (var command = new NpgsqlCommand($"""
                                                              select t."Id", coalesce(t."Version", 1) from "{table}" t
                                                              join seedproof.owner o on o.table_name = '{table}' and o.id = t."Id" and o.owner = 'client'
                                                              where coalesce(t."Deleted", 0) = 0
                                                              """, connection))
                await using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        current[reader.GetInt32(0)] = reader.GetInt32(1);
                    }
                }

                if (current.Count == 0)
                {
                    continue;
                }

                var rows = new List<EntityApprovalRow>();

                await using (var command = new NpgsqlCommand($"""
                                                              select "EntityId", "EntityVersion", "StateId", coalesce("CreatedUser", ''),
                                                                     {(master ? "null::integer" : "\"RequiredApprovals\"")}
                                                              from "EntityApproval"
                                                              where "EntityApprovalKindId" = {kind} and coalesce({(master ? "0" : "\"Deleted\"")}, 0) = 0
                                                              """, connection))
                await using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        rows.Add(new EntityApprovalRow(reader.GetInt32(0), reader.GetInt32(1),
                            (EntityApprovalState)reader.GetInt32(2), reader.GetString(3), string.Empty, string.Empty,
                            await reader.IsDBNullAsync(4) ? null : reader.GetInt32(4)));
                    }
                }

                var versions = master
                    ? MasterEntityApprovalResolver.EffectiveVersionsByEntity(rows, current)
                    : EntityApprovalResolver.EffectiveVersionsByEntity(rows, current);

                foreach (var (entityId, version) in versions)
                {
                    effective[string.Create(CultureInfo.InvariantCulture, $"{table}/{entityId}")] = version;
                }
            }

            return effective;
        }
    }
}