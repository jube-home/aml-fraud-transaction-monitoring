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
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.DoBlocks.Tree;

namespace Jube.Schema.DoBlocks
{
    public static class DoBlockClassifier
    {
        public static DoBlockShape Classify(string body)
        {
            PlFunction function;

            try
            {
                function = PlpgsqlTreeReader.Read(body);
            }
            catch (NotEvaluableException)
            {
                return DoBlockShape.NeedsInterpretation;
            }

            var state = new State();

            return Walk(function.Body, state)
                ? state.Temporary ? DoBlockShape.TemporaryObjectsOnly : DoBlockShape.DataOnly
                : DoBlockShape.NeedsInterpretation;
        }

        public static string? Reason(string body)
        {
            var state = new State();

            return Walk(PlpgsqlTreeReader.Read(body).Body, state) ? null : state.FailureReason;
        }

        private static bool Walk(PlStatement statement, State state)
        {
            return statement switch
            {
                PlBlock block => block.Body.All(s => Walk(s, state)),
                PlAssign or PlPerform or PlReturn or PlExit or PlRaise or PlDiagnostics => true,
                PlIf conditional => conditional.Then.All(s => Walk(s, state)) &&
                                    conditional.Else.All(s => Walk(s, state)) &&
                                    conditional.ElseIfs.All(e => e.Body.All(s => Walk(s, state))),
                PlForQuery loop => loop.Body.All(s => Walk(s, state)),
                PlForEach each => each.Body.All(s => Walk(s, state)),
                PlWhile loop => loop.Body.All(s => Walk(s, state)),
                PlOpaqueLoop opaque => opaque.Body.All(s => Walk(s, state)),
                PlExecute execute => LiteralDataStatement(execute.Expression) ||
                                     state.Fail("EXECUTE of " + execute.Expression),
                PlSql sql => Sql(sql.Sql, state),
                _ => state.Fail("the statement " +
                                (statement is PlUnsupported unsupported ? unsupported.Kind : statement.GetType().Name))
            };
        }

        private static bool LiteralDataStatement(string expression)
        {
            var parsed = PgSqlParser.Parser.Parse("SELECT " + expression);

            if (parsed.Error != null || parsed.Value == null)
            {
                return false;
            }

            using var document = JsonDocument.Parse(parsed.Value.ToString());

            var value = document.RootElement.GetProperty("stmts")[0].GetProperty("stmt").GetProperty("SelectStmt")
                .GetProperty("targetList")[0].GetProperty("ResTarget").GetProperty("val");

            return value.TryGetProperty("A_Const", out var constant) && constant.TryGetProperty("sval", out var text) &&
                   text.TryGetProperty("sval", out var characters) &&
                   DoBlockStatementText.IsDataManipulation(characters.GetString()!);
        }

        private static bool Sql(string sql, State state)
        {
            if (DoBlockStatementText.IsDataManipulation(sql) || DoBlockStatementText.IsSelect(sql))
            {
                return true;
            }

            var parsed = PgSqlParser.Parser.Parse(sql);

            if (parsed.Error != null || parsed.Value == null || parsed.Value.Stmts.Count != 1)
            {
                return state.Fail("SQL that does not parse: " + sql);
            }

            using var document = JsonDocument.Parse(parsed.Value.ToString());

            var statement = document.RootElement.GetProperty("stmts")[0].GetProperty("stmt").EnumerateObject().First();

            switch (statement.Name)
            {
                case "CreateStmt" when Persistence(statement.Value.GetProperty("relation")) == "t":
                    state.Temporary = true;
                    state.Names.Add(statement.Value.GetProperty("relation").GetProperty("relname").GetString()!);

                    return true;
                case "CreateTableAsStmt"
                    when Persistence(statement.Value.GetProperty("into").GetProperty("rel")) == "t":
                    state.Temporary = true;
                    state.Names.Add(statement.Value.GetProperty("into").GetProperty("rel").GetProperty("relname")
                        .GetString()!);

                    return true;
                case "GrantStmt":
                    return true;
                case "AlterTableStmt" or "IndexStmt" when statement.Value.TryGetProperty("relation", out var relation):
                    return IsTemporary(relation, state) || state.Fail("the statement " + sql);
                case "DropStmt" when statement.Value.GetProperty("removeType").GetString() == "OBJECT_TABLE":
                    return statement.Value.GetProperty("objects").EnumerateArray().All(o =>
                               state.Names.Contains(o.GetProperty("List").GetProperty("items").EnumerateArray().Last()
                                   .GetProperty("String").GetProperty("sval").GetString()!)) ||
                           state.Fail("the statement " + sql);
                default:
                    return state.Fail("the statement " + sql);
            }
        }

        private static string? Persistence(JsonElement relation)
        {
            return relation.TryGetProperty("relpersistence", out var value) ? value.GetString() : null;
        }

        private static bool IsTemporary(JsonElement relation, State state)
        {
            return !relation.TryGetProperty("schemaname", out _) &&
                   state.Names.Contains(relation.GetProperty("relname").GetString()!);
        }

        private sealed class State
        {
            public bool Temporary { get; set; }

            public HashSet<string> Names { get; } = new(StringComparer.Ordinal);

            public string? FailureReason { get; private set; }

            public bool Fail(string reason)
            {
                FailureReason ??= reason.Length > 200 ? reason[..200] : reason;

                return false;
            }
        }
    }
}