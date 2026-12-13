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

using System.Text.Json;
using System.Text.RegularExpressions;
using Jube.Schema.Statements.Models;

namespace Jube.Schema.Statements
{
    public static class DoBlockAnalyser
    {
        private static readonly Regex ddlPattern = new(
            @"\b(?<comment>COMMENT\s+ON)\b|\b(?<create>CREATE\s+(?:UNIQUE\s+)?(?:OR\s+REPLACE\s+)?(?:INDEX|TABLE|SEQUENCE|EXTENSION|FUNCTION|TRIGGER|VIEW|TYPE|SCHEMA))\b|\b(?<alter>ALTER\s+(?:TABLE|INDEX|SEQUENCE|VIEW|TYPE))\b|\b(?<drop>DROP\s+(?:TABLE|INDEX|CONSTRAINT|COLUMN|FUNCTION|TRIGGER|VIEW|SEQUENCE|TYPE))\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromSeconds(5));

        private static readonly Regex cataloguePattern = new(
            @"information_schema|pg_catalog|\bpg_(?:class|attribute|tables|index|indexes|namespace|constraint|description|stat_\w+|trigger|proc|type|extension|available_extensions|attrdef)\b|to_regclass",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromSeconds(5));

        private static readonly Regex dmlPattern = new(
            @"^\s*(?:INSERT|UPDATE|DELETE|SELECT|WITH|PERFORM)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromSeconds(5));

        private static readonly string[] loopStatements =
        [
            "PLpgSQL_stmt_fors", "PLpgSQL_stmt_fori", "PLpgSQL_stmt_forc", "PLpgSQL_stmt_dynfors",
            "PLpgSQL_stmt_foreach_a", "PLpgSQL_stmt_while", "PLpgSQL_stmt_loop"
        ];

        public static DoBlockAnalysis Analyse(string body)
        {
            var parsed = PgSqlParser.Parser.ParsePlpgsql(
                $"CREATE FUNCTION jube_do() RETURNS void AS $jube_do_body${body}$jube_do_body$ LANGUAGE plpgsql");

            if (parsed.Error != null || parsed.Value == null)
            {
                return new DoBlockAnalysis(DoBlockBodyKind.Unparseable, DoBlockFeatures.None, 0, 0, 0);
            }

            using var document = JsonDocument.Parse(parsed.Value);

            var state = new WalkState();

            Walk(document.RootElement, false, state);

            return state.ToAnalysis();
        }

        private static void Walk(JsonElement element, bool inLoop, WalkState state)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (element.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        Walk(item, inLoop, state);
                    }

                    break;
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        var childInLoop = inLoop;

                        if (property.Name.StartsWith("PLpgSQL_stmt_", StringComparison.Ordinal))
                        {
                            childInLoop = Handle(property.Name, property.Value, inLoop, state);
                        }

                        Walk(property.Value, childInLoop, state);
                    }

                    break;
            }
        }

        private static bool Handle(string statement, JsonElement value, bool inLoop, WalkState state)
        {
            switch (statement)
            {
                case "PLpgSQL_stmt_dynexecute":
                    state.AddDynamic(Query(value, "query"), inLoop);

                    return inLoop;
                case "PLpgSQL_stmt_execsql":
                    state.AddStatic(Query(value, "sqlstmt"), inLoop);

                    return inLoop;
                case "PLpgSQL_stmt_perform":
                    state.Features |= DoBlockFeatures.Dml;

                    return inLoop;
                case "PLpgSQL_stmt_raise":
                    state.Features |= DoBlockFeatures.Raise;

                    return inLoop;
                case "PLpgSQL_stmt_if":
                    if (cataloguePattern.IsMatch(Query(value, "cond")))
                    {
                        state.Features |= DoBlockFeatures.CatalogueGuard;
                    }

                    return inLoop;
            }

            if (!loopStatements.Contains(statement))
            {
                return inLoop;
            }

            state.Features |= DoBlockFeatures.Loop;

            if (cataloguePattern.IsMatch(Query(value, "query")))
            {
                state.Features |= DoBlockFeatures.CatalogueLoop;
            }

            return true;
        }

        private static string Query(JsonElement statement, string property)
        {
            if (statement.ValueKind != JsonValueKind.Object ||
                !statement.TryGetProperty(property, out var expression) ||
                !expression.TryGetProperty("PLpgSQL_expr", out var expr) ||
                !expr.TryGetProperty("query", out var query))
            {
                return string.Empty;
            }

            return query.GetString() ?? string.Empty;
        }

        private sealed class WalkState
        {
            private int dynamicCount;
            private int commentCount;
            private int commentsInLoops;
            private bool dynamicDdl;
            private bool staticDdl;
            private bool loopedDdl;

            public DoBlockFeatures Features { get; set; }

            public void AddDynamic(string query, bool inLoop)
            {
                dynamicCount++;
                Features |= DoBlockFeatures.DynamicExecute;

                var matched = Ddl(query, inLoop);

                if (matched)
                {
                    dynamicDdl = true;
                }
                else
                {
                    Features |= DoBlockFeatures.Dml;
                }
            }

            public void AddStatic(string query, bool inLoop)
            {
                if (Ddl(query, inLoop))
                {
                    staticDdl = true;
                }
                else if (dmlPattern.IsMatch(query))
                {
                    Features |= DoBlockFeatures.Dml;
                }
            }

            public DoBlockAnalysis ToAnalysis()
            {
                var kind = (dynamicDdl, staticDdl) switch
                {
                    (true, _) when loopedDdl => DoBlockBodyKind.LoopedDynamicDdl,
                    (true, _) => DoBlockBodyKind.DynamicDdl,
                    (false, true) => DoBlockBodyKind.LiteralDdl,
                    _ when (Features & DoBlockFeatures.Dml) != 0 => DoBlockBodyKind.DataWork,
                    _ => DoBlockBodyKind.Other
                };

                return new DoBlockAnalysis(kind, Features, dynamicCount, commentCount, commentsInLoops);
            }

            private bool Ddl(string query, bool inLoop)
            {
                var found = false;

                foreach (Match match in ddlPattern.Matches(query))
                {
                    found = true;

                    if (match.Groups["comment"].Success)
                    {
                        Features |= DoBlockFeatures.Comment;
                        commentCount++;

                        if (inLoop)
                        {
                            commentsInLoops++;
                        }
                    }

                    if (match.Groups["create"].Success)
                    {
                        Features |= DoBlockFeatures.Create;
                    }

                    if (match.Groups["alter"].Success)
                    {
                        Features |= DoBlockFeatures.Alter;
                    }

                    if (match.Groups["drop"].Success)
                    {
                        Features |= DoBlockFeatures.Drop;
                    }
                }

                if (found && inLoop)
                {
                    loopedDdl = true;
                }

                return found;
            }
        }
    }
}
