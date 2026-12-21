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
using Jube.Schema.DoBlocks.Exceptions;

namespace Jube.Schema.DoBlocks.Tree
{
    internal static class PlpgsqlTreeReader
    {
        private static readonly Regex assignment = new(@"^\s*[A-Za-z_][\w.]*\s*:=\s*", RegexOptions.Compiled,
            TimeSpan.FromSeconds(5));

        public static PlFunction Read(string body)
        {
            var parsed = PgSqlParser.Parser.ParsePlpgsql(
                $"CREATE FUNCTION jube_do() RETURNS void AS $jube_do_body${body}$jube_do_body$ LANGUAGE plpgsql");

            if (parsed.Error != null || parsed.Value == null)
            {
                throw new NotEvaluableException("The block does not parse as PL/pgSQL");
            }

            using var document = JsonDocument.Parse(parsed.Value);

            var function = document.RootElement[0].GetProperty("PLpgSQL_function");

            var names = new List<string?>();
            var variables = new List<PlVariable>();

            foreach (var datum in function.GetProperty("datums").EnumerateArray())
            {
                ReadDatum(datum, names, variables);
            }

            var reader = new Reader(names);

            var action = function.GetProperty("action").GetProperty("PLpgSQL_stmt_block");

            return new PlFunction(variables, (PlBlock)reader.Block(action));
        }

        private static void ReadDatum(JsonElement datum, List<string?> names, List<PlVariable> variables)
        {
            if (datum.TryGetProperty("PLpgSQL_var", out var variable))
            {
                var name = variable.GetProperty("refname").GetString()!;

                names.Add(name);

                string? initial = null;

                if (variable.TryGetProperty("default_val", out var value))
                {
                    initial = Query(value);
                }

                variables.Add(new PlVariable(name, initial));
            }
            else if (datum.TryGetProperty("PLpgSQL_rec", out var record))
            {
                var name = record.GetProperty("refname").GetString()!;

                names.Add(name);
                variables.Add(new PlVariable(name, null));
            }
            else
            {
                names.Add(null);
            }
        }

        private static string Query(JsonElement expression)
        {
            return expression.GetProperty("PLpgSQL_expr").GetProperty("query").GetString()!;
        }

        private sealed class Reader(List<string?> names)
        {
            public PlStatement Block(JsonElement block)
            {
                if (block.TryGetProperty("exceptions", out _))
                {
                    return new PlUnsupported("an exception handler");
                }

                return new PlBlock(Body(block, "body"));
            }

            private IReadOnlyList<PlStatement> Body(JsonElement parent, string property)
            {
                if (!parent.TryGetProperty(property, out var body))
                {
                    return [];
                }

                return [.. body.EnumerateArray().Select(Statement)];
            }

            private PlStatement Statement(JsonElement element)
            {
                var property = element.EnumerateObject().First();
                var value = property.Value;

                return property.Name switch
                {
                    "PLpgSQL_stmt_block" => Block(value),
                    "PLpgSQL_stmt_assign" => new PlAssign(names[value.GetProperty("varno").GetInt32()] ?? string.Empty,
                        assignment.Replace(Query(value.GetProperty("expr")), string.Empty, 1)),
                    "PLpgSQL_stmt_if" => If(value),
                    "PLpgSQL_stmt_fors" => ForQuery(value),
                    "PLpgSQL_stmt_foreach_a" => value.TryGetProperty("slice", out _)
                        ? new PlUnsupported("FOREACH with a slice")
                        : new PlForEach(names[value.GetProperty("varno").GetInt32()] ?? string.Empty,
                            Query(value.GetProperty("expr")), Body(value, "body")),
                    "PLpgSQL_stmt_fori" => new PlOpaqueLoop("FOR over an integer range", Body(value, "body")),
                    "PLpgSQL_stmt_while" => new PlWhile(Query(value.GetProperty("cond")), Body(value, "body")),
                    "PLpgSQL_stmt_dynexecute" => value.TryGetProperty("into", out _) ||
                                                 value.TryGetProperty("params", out _)
                        ? new PlUnsupported("EXECUTE with INTO or USING")
                        : new PlExecute(Query(value.GetProperty("query"))),
                    "PLpgSQL_stmt_execsql" => new PlSql(Query(value.GetProperty("sqlstmt")), Targets(value)),
                    "PLpgSQL_stmt_perform" => new PlPerform(Query(value.GetProperty("expr"))),
                    "PLpgSQL_stmt_raise" => new PlRaise(value.TryGetProperty("elog_level", out var level)
                        ? level.GetInt32()
                        : 21),
                    "PLpgSQL_stmt_getdiag" => new PlDiagnostics([
                        .. value.GetProperty("diag_items").EnumerateArray()
                            .Select(i => names[i.GetProperty("PLpgSQL_diag_item").GetProperty("target").GetInt32()] ??
                                         string.Empty)
                    ]),
                    "PLpgSQL_stmt_return" => new PlReturn(),
                    "PLpgSQL_stmt_exit" => value.TryGetProperty("label", out _)
                        ? new PlUnsupported("a labelled EXIT or CONTINUE")
                        : new PlExit(value.TryGetProperty("is_exit", out var exit) && exit.GetBoolean(),
                            value.TryGetProperty("cond", out var condition) ? Query(condition) : null),
                    _ => new PlUnsupported(property.Name)
                };
            }

            private PlIf If(JsonElement value)
            {
                List<PlElseIf> elseIfs = value.TryGetProperty("elsif_list", out var list)
                    ?
                    [
                        .. list.EnumerateArray()
                            .Select(item => item.GetProperty("PLpgSQL_if_elsif"))
                            .Select(body => new PlElseIf(Query(body.GetProperty("cond")), Body(body, "stmts")))
                    ]
                    : [];

                return new PlIf(Query(value.GetProperty("cond")), Body(value, "then_body"), elseIfs,
                    Body(value, "else_body"));
            }

            private PlStatement ForQuery(JsonElement value)
            {
                var target = value.GetProperty("var");

                string? name = null;

                if (target.TryGetProperty("PLpgSQL_rec", out var record))
                {
                    name = record.GetProperty("refname").GetString();
                }

                return name == null
                    ? new PlOpaqueLoop("FOR over anything but one record variable", Body(value, "body"))
                    : new PlForQuery(name, Query(value.GetProperty("query")), Body(value, "body"));
            }

            private static List<string> Targets(JsonElement value)
            {
                var found = new List<string>();

                if (value.TryGetProperty("target", out var target))
                {
                    Collect(target, found);
                }

                return found;
            }

            private static void Collect(JsonElement element, List<string> found)
            {
                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (element.ValueKind)
                {
                    case JsonValueKind.Array:
                        foreach (var item in element.EnumerateArray())
                        {
                            Collect(item, found);
                        }

                        break;
                    case JsonValueKind.Object:
                        foreach (var property in element.EnumerateObject())
                        {
                            if (property is { Name: "name", Value.ValueKind: JsonValueKind.String } ||
                                (property is { Name: "refname", Value.ValueKind: JsonValueKind.String } &&
                                 property.Value.GetString() != "(unnamed row)"))
                            {
                                found.Add(property.Value.GetString()!);
                            }
                            else
                            {
                                Collect(property.Value, found);
                            }
                        }

                        break;
                }
            }
        }
    }
}