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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Helpers;
using Jube.Data.Query.Models;
using Jube.Migrations.Upgrade.Models;
using Jube.Parser;
using Npgsql;

namespace Jube.Migrations.Upgrade
{
    public sealed class UpgradeRuleScriptReader(NpgsqlConnection connection)
    {
        private const string Live = "coalesce((to_jsonb(t) ->> 'Deleted')::integer, 0) = 0";

        private const string Model = """
                                     coalesce((to_jsonb(t) ->> 'EntityAnalysisModelId')::integer,
                                              (select m."Id" from "EntityAnalysisModel" m
                                               where m."Guid"::text = to_jsonb(t) ->> 'EntityAnalysisModelGuid' order by m."Id" limit 1))
                                     """;

        private const string Coder = "coalesce((to_jsonb(t) ->> 'RuleScriptTypeId')::integer, 2) = 2";

        private static readonly (string Table, string Column, int ParseType, bool Reprocessing, bool Typed)[] sources =
        [
            ("EntityAnalysisModelGatewayRule", "CoderRuleScript", RuleParse.GatewayRule, false, true),
            ("EntityAnalysisModelReprocessingRule", "CoderRuleScript", RuleParse.GatewayRule, true, true),
            ("EntityAnalysisModelAbstractionRule", "CoderRuleScript", RuleParse.AbstractionRule, false, true),
            ("EntityAnalysisModelAbstractionCalculation", "FunctionScript", RuleParse.AbstractionCalculation, false,
                false),
            ("EntityAnalysisModelActivationRule", "CoderRuleScript", RuleParse.ActivationRule, false, true),
            ("EntityAnalysisModelInlineFunction", "FunctionScript", RuleParse.InlineFunction, false, false)
        ];

        private readonly Dictionary<int, RuleParseEnvironmentDto> environments = [];

        private async Task<bool> HasAsync(string table, CancellationToken token)
        {
            await using var command = new NpgsqlCommand(
                "select to_regclass(quote_ident(@table)) is not null", connection);
            command.Parameters.AddWithValue("table", table);

            return (bool)await command.ExecuteScalarAsync(token).ConfigureAwait(false);
        }

        private async Task<List<(int Model, string Name, string Value, string Extra, string Third)>> RowsAsync(
            string table, string sql, CancellationToken token)
        {
            var rows = new List<(int, string, string, string, string)>();

            if (!await HasAsync(table, token).ConfigureAwait(false))
            {
                return rows;
            }

            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);

            while (await reader.ReadAsync(token).ConfigureAwait(false))
            {
                rows.Add((reader.GetInt32(0), await TextAsync(reader, 1, token).ConfigureAwait(false),
                    await TextAsync(reader, 2, token).ConfigureAwait(false),
                    await TextAsync(reader, 3, token).ConfigureAwait(false),
                    await TextAsync(reader, 4, token).ConfigureAwait(false)));
            }

            return rows;
        }

        private static async Task<string> TextAsync(NpgsqlDataReader reader, int ordinal, CancellationToken token)
        {
            return await reader.IsDBNullAsync(ordinal, token).ConfigureAwait(false)
                ? null
                : reader.GetString(ordinal);
        }

        private static string NamesSql(string table)
        {
            return $"""
                    select {Model}, to_jsonb(t) ->> 'Name', null, null, null
                    from "{table}" t where {Live} and {Model} is not null
                    """;
        }

        private RuleParseEnvironmentDto Environment(int model, List<string> tokens)
        {
            if (environments.TryGetValue(model, out var environment))
            {
                return environment;
            }

            environment = new RuleParseEnvironmentDto
            {
                Tokens = [.. tokens],
                TtlCounters = [],
                AbstractionRules = [],
                Sanctions = [],
                AbstractionCalculations = [],
                HttpAdaptations = [],
                ExhaustiveAdaptations = [],
                AdvancedAnalyticsAdaptations = [],
                ThresholdBreaches = [],
                Graph = [],
                Svirfd = [],
                ActivationRules = []
            };

            environments[model] = environment;

            return environment;
        }

        private async Task AddNamesAsync(string table, List<string> tokens,
            Func<RuleParseEnvironmentDto, List<string>> list, CancellationToken token)
        {
            foreach (var row in await RowsAsync(table, NamesSql(table), token).ConfigureAwait(false))
            {
                if (row.Name != null)
                {
                    list(Environment(row.Model, tokens)).Add(row.Name);
                }
            }
        }

        private async Task<List<string>> TokensAsync(CancellationToken token)
        {
            var tokens = new List<string>();

            foreach (var row in await RowsAsync("RuleScriptToken",
                             "select 0, \"Token\", null, null, null from \"RuleScriptToken\" where \"Token\" is not null",
                             token)
                         .ConfigureAwait(false))
            {
                tokens.Add(row.Name);
            }

            return tokens;
        }

        private async Task ReadEnvironmentsAsync(CancellationToken token)
        {
            var tokens = await TokensAsync(token).ConfigureAwait(false);

            foreach (var row in await RowsAsync("EntityAnalysisModelRequestXpath", $"""
                          select {Model}, to_jsonb(t) ->> 'Name',
                                 to_jsonb(t) ->> 'DataTypeId', to_jsonb(t) ->> 'DefaultValue', to_jsonb(t) ->> 'Cache'
                          from "EntityAnalysisModelRequestXpath" t where {Live}
                          """, token).ConfigureAwait(false))
            {
                if (row.Name != null)
                {
                    Environment(row.Model, tokens).RequestXPaths.TryAdd(row.Name,
                        new RuleParseEnvironmentRequestXPathDto
                        {
                            DataTypeId = int.TryParse(row.Value, out var dataType) ? dataType : 1,
                            DefaultValue = row.Extra,
                            Cache = row.Third == "1"
                        });
                }
            }

            foreach (var row in await RowsAsync("EntityAnalysisModelInlineFunction", $"""
                          select {Model}, to_jsonb(t) ->> 'Name',
                                 to_jsonb(t) ->> 'ReturnDataTypeId', null, null
                          from "EntityAnalysisModelInlineFunction" t where {Live}
                          """, token).ConfigureAwait(false))
            {
                if (row.Name != null && int.TryParse(row.Value, out var returnType))
                {
                    Environment(row.Model, tokens).InlineFunctions.TryAdd(row.Name, returnType);
                }
            }

            if (await HasAsync("EntityAnalysisInlineScript", token).ConfigureAwait(false))
            {
                foreach (var row in await RowsAsync("EntityAnalysisModelInlineScript", $"""
                              select {Model}, null,
                                     to_jsonb(s) ->> 'Code', to_jsonb(s) ->> 'LanguageId', null
                              from "EntityAnalysisModelInlineScript" t
                              join "EntityAnalysisInlineScript" s on s."Id" = (to_jsonb(t) ->> 'EntityAnalysisInlineScriptId')::integer
                              where {Live}
                              """, token).ConfigureAwait(false))
                {
                    if (row.Value == null)
                    {
                        continue;
                    }

                    foreach (var property in SyntaxTreeHelpers.GetPublicProperties(row.Value, row.Extra == "2"))
                    {
                        Environment(row.Model, tokens).InlineScriptProperties.TryAdd(property.Key,
                            property.Value.DataTypeId);
                    }
                }
            }

            await AddNamesAsync("EntityAnalysisModelList", tokens, e => e.Lists, token).ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelDictionary", tokens, e => e.Dictionaries, token)
                .ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelTtlCounter", tokens, e => e.TtlCounters, token)
                .ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelAbstractionRule", tokens, e => e.AbstractionRules, token)
                .ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelSanction", tokens, e => e.Sanctions, token).ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelAbstractionCalculation", tokens, e => e.AbstractionCalculations,
                token).ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelHttpAdaptation", tokens, e => e.HttpAdaptations, token)
                .ConfigureAwait(false);
            await AddNamesAsync("ExhaustiveSearchInstance", tokens, e => e.ExhaustiveAdaptations, token)
                .ConfigureAwait(false);
            await AddNamesAsync("AdvancedAnalyticsTrainedModel", tokens, e => e.AdvancedAnalyticsAdaptations, token)
                .ConfigureAwait(false);
            await AddNamesAsync("AskJoobyAnalyticsTrainedModel", tokens, e => e.AdvancedAnalyticsAdaptations, token)
                .ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelActivationRule", tokens, e => e.ActivationRules, token)
                .ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelGraphRecall", tokens, e => e.Graph, token).ConfigureAwait(false);
            await AddNamesAsync("EntityAnalysisModelSvirfd", tokens, e => e.Svirfd, token).ConfigureAwait(false);
        }

        public async Task<(IReadOnlyList<UpgradeRuleScript> Scripts,
            IReadOnlyDictionary<int, RuleParseEnvironmentDto> Environments)> ReadAsync(CancellationToken token)
        {
            environments.Clear();
            await ReadEnvironmentsAsync(token).ConfigureAwait(false);

            var scripts = new List<UpgradeRuleScript>();

            foreach (var (table, column, parseType, reprocessing, typed) in sources)
            {
                var sql = $"""
                           select {Model}, to_jsonb(t) ->> 'Name',
                                  to_jsonb(t) ->> '{column}', null, null
                           from "{table}" t
                           where {Live} and {Model} is not null
                             and nullif(trim(to_jsonb(t) ->> '{column}'), '') is not null{(typed ? $" and {Coder}" : string.Empty)}
                           """;

                foreach (var row in await RowsAsync(table, sql, token).ConfigureAwait(false))
                {
                    scripts.Add(new UpgradeRuleScript(row.Model, table, row.Name, parseType, reprocessing, row.Value));
                }
            }

            return (scripts, environments);
        }
    }
}