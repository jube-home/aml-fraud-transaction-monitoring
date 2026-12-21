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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetRuleParseEnvironmentQuery;
using Jube.Data.Query.GetSeedAnchorsQuery;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Newtonsoft.Json.Linq;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RuleLanguageSeedTests(DatabaseFixture fx)
    {
        private static readonly (string Kind, string Unit, string Table, int ApprovalKind, int ParseType)[] units =
        [
            ("activation", "SeedDemonstrationRuleLanguageActivationRules", "EntityAnalysisModelActivationRule", 16,
                RuleParse.ActivationRule),
            ("gateway", "SeedDemonstrationRuleLanguageGatewayRules", "EntityAnalysisModelGatewayRule", 9,
                RuleParse.GatewayRule),
            ("abstraction", "SeedDemonstrationRuleLanguageAbstractionRules", "EntityAnalysisModelAbstractionRule", 11,
                RuleParse.AbstractionRule),
            ("calculation", "SeedDemonstrationRuleLanguageAbstractionCalculations",
                "EntityAnalysisModelAbstractionCalculation", 12, RuleParse.AbstractionCalculation),
            ("inline", "SeedDemonstrationRuleLanguageInlineFunctions", "EntityAnalysisModelInlineFunction", 8,
                RuleParse.InlineFunction)
        ];

        private static readonly Lazy<JObject> fixture = new(() => JObject.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "RuleParser", "Fixtures", "rule-language-examples.json"))));

        private static string[] Names(string kind)
        {
            return
            [
                .. ((JArray)fixture.Value["entries"]!)
                .Where(e => e.Value<string>("kind") == kind && e.Value<bool>("seed"))
                .Select(e => e.Value<string>("name")!)
            ];
        }

        private static string ScriptColumn(string table)
        {
            return table is "EntityAnalysisModelAbstractionCalculation" or "EntityAnalysisModelInlineFunction"
                ? "t.\"FunctionScript\""
                : "case t.\"RuleScriptTypeId\"::text when '1' then t.\"BuilderRuleScript\" else t.\"CoderRuleScript\" end";
        }

        private static string Script(string unit)
        {
            return SeedScript.Compose(SeedScript.Read(unit));
        }

        private static string Rows(string table)
        {
            return $"""
                    select coalesce(string_agg(md5(t::text), ',' order by t."Id"), '') from "{table}" t
                    where t."Name" like 'Example%'
                    """;
        }

        private static async Task<string> TextAsync(NpgsqlConnection connection, string sql,
            params (string Name, object Value)[] parameters)
        {
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static async Task RunAsync(NpgsqlConnection connection, string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.CommandTimeout = 600;

            await command.ExecuteNonQueryAsync();
        }

        private async Task InRolledBackTransactionAsync(Func<NpgsqlConnection, Task> act)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var transaction = await connection.BeginTransactionAsync();

            await act(connection);

            await transaction.RollbackAsync();
        }

        private async Task<List<(int Id, string Name, int Model, int Tenant, int Active, int Approvals, string Script)>>
            SeededAsync(string table, int approvalKind, string[] names)
        {
            await using var anchorContext = fx.GetDbContext();
            var anchors = await new GetSeedAnchorsQuery(anchorContext).ExecuteAsync();

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand($"""
                                                         select t."Id", t."Name", t."EntityAnalysisModelId", m."TenantRegistryId", coalesce(t."Active", 0),
                                                             (select count(*) from "EntityApproval" a where a."EntityApprovalKindId" = @kind and a."EntityId" = t."Id"
                                                                 and a."StateId" = 1)::int,
                                                             {ScriptColumn(table)}
                                                         from "{table}" t
                                                         join "EntityAnalysisModel" m on m."Id" = t."EntityAnalysisModelId"
                                                         where t."Name" = any(@names) and coalesce(t."Deleted", 0) = 0 and t."EntityAnalysisModelId" = @model
                                                         """, connection);

            command.Parameters.AddWithValue("kind", approvalKind);
            command.Parameters.AddWithValue("names", names);
            command.Parameters.AddWithValue("model", anchors.EntityAnalysisModelId!.Value);

            var rows = new List<(int, string, int, int, int, int, string)>();

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows.Add((reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3),
                    Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture), reader.GetInt32(5),
                    reader.GetString(6)));
            }

            return rows;
        }

        public static TheoryData<string> Kinds()
        {
            var data = new TheoryData<string>();

            foreach (var unit in units)
            {
                data.Add(unit.Kind);
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task EverySeededRuleExistsOnceApprovedInactiveAndCompilesAsync(string kind)
        {
            var unit = units.Single(u => u.Kind == kind);
            var names = Names(kind);

            names.Should().NotBeEmpty();

            var rows = await SeededAsync(unit.Table, unit.ApprovalKind, names);

            rows.Select(r => r.Name).Should().BeEquivalentTo(names,
                "every {0} seed is on the example model exactly once",
                kind);
            rows.Select(r => r.Model).Distinct().Should().ContainSingle("the seeds sit on the example model only");
            rows.Should().AllSatisfy(r => r.Active.Should().Be(0, r.Name));
            rows.Should().AllSatisfy(r => r.Approvals.Should().Be(1, r.Name));

            await using var dbContext = fx.GetDbContext();
            var environment = await new GetRuleParseEnvironmentQuery(dbContext, rows[0].Tenant)
                .ExecuteAsync(rows[0].Model, unit.ParseType);

            foreach (var row in rows)
            {
                var parsed = RuleParse.Execute(row.Script, unit.ParseType, environment, TestLog.NoOp,
                    RuleParse.DefaultReferences());

                parsed.Message.Should().Be("Compiled",
                    row.Name + ": " + string.Join(" | ", parsed.ErrorSpans.Select(s => s.Message)));
            }
        }

        [Fact]
        public Task RunningTheSeedsAgainAddsNothingAndChangesNoRowAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                var before = new Dictionary<string, string>();

                foreach (var unit in units)
                {
                    before[unit.Table] = await TextAsync(connection, Rows(unit.Table));
                    before[unit.Table].Should().NotBeEmpty(unit.Table);
                }

                var approvals = await TextAsync(connection, "select count(*) from \"EntityApproval\"");

                foreach (var unit in units)
                {
                    await RunAsync(connection, Script(unit.Unit));
                }

                foreach (var unit in units)
                {
                    (await TextAsync(connection, Rows(unit.Table))).Should().Be(before[unit.Table], unit.Table);
                }

                (await TextAsync(connection, "select count(*) from \"EntityApproval\"")).Should().Be(approvals);
            });
        }

        [Fact]
        public Task ARenamedAndALogicallyDeletedSeedAreLeftAsThePersonLeftThemAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                var names = Names("activation");
                var renamed = names[0];
                var deleted = names[1];

                await RunAsync(connection, $"""
                                            update "EntityAnalysisModelActivationRule" set "Name" = 'RenamedByThePerson' where "Name" = '{renamed}';
                                            update "EntityAnalysisModelActivationRule" set "Deleted" = 1, "DeletedDate" = now() at time zone 'utc',
                                                "DeletedUser" = 'Administrator' where "Name" = '{deleted}';
                                            """);

                var before = await TextAsync(connection, """
                                                         select coalesce(string_agg(md5(t::text), ',' order by t."Id"), '') from "EntityAnalysisModelActivationRule" t
                                                         """);

                await RunAsync(connection, Script(units[0].Unit));

                (await TextAsync(connection, """
                                             select coalesce(string_agg(md5(t::text), ',' order by t."Id"), '') from "EntityAnalysisModelActivationRule" t
                                             """)).Should().Be(before);

                (await TextAsync(connection,
                        "select count(*) from \"EntityAnalysisModelActivationRule\" where \"Name\" = @name and coalesce(\"Deleted\", 0) = 0",
                        ("name", renamed)))
                    .Should().Be("0");
            });
        }
    }
}