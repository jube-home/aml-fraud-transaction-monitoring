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

using Jube.Schema.Recording.Models;
using Jube.Schema.Statements.Models;

namespace Jube.Schema.Statements
{
    public static class StatementParser
    {
        public static ParsedRecording Parse(IReadOnlyList<RecordedMigration> migrations,
            CancellationToken cancellationToken)
        {
            var statements = new List<ParsedStatement>();
            var failures = new List<StatementParseFailure>();

            foreach (var migration in migrations)
            {
                foreach (var recorded in migration.Statements)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var result = PgSqlParser.Parser.Parse(recorded.Text);

                    if (result.Error != null || result.Value == null)
                    {
                        failures.Add(new StatementParseFailure(migration.Version, migration.Name, recorded.Ordinal,
                            result.Error?.Message ?? "No parse tree.", Start(recorded.Text)));

                        continue;
                    }

                    var position = 0;

                    foreach (var raw in result.Value.Stmts)
                    {
                        position++;

                        var (kind, commands, detail) = StatementClassifier.Classify(raw.Stmt);

                        var analysis = kind == StatementKind.DoBlock
                            ? DoBlockAnalyser.Analyse(raw.Stmt.DoStmt.Args.First(a => a.DefElem.Defname == "as").DefElem
                                .Arg.String.Sval)
                            : null;

                        statements.Add(new ParsedStatement(migration.Version, migration.Name, recorded.Ordinal,
                            position, kind, commands, detail, recorded.IsVolatile, analysis));
                    }
                }
            }

            return new ParsedRecording(statements, failures);
        }

        private static string Start(string text)
        {
            var flattened = text.Replace('\n', ' ').Replace('\r', ' ');

            return flattened.Length <= 120 ? flattened : flattened[..120];
        }
    }
}