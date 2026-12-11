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

using PgSqlParser;

namespace Jube.Schema.Fold.Describers
{
    internal static class ExpressionText
    {
        private const string Prefix = "SELECT ";

        public static string Render(Node expression)
        {
            var select = new SelectStmt();

            select.TargetList.Add(new Node { ResTarget = new ResTarget { Val = expression } });

            var tree = new ParseResult { Version = 170000 };

            tree.Stmts.Add(new RawStmt { Stmt = new Node { SelectStmt = select } });

            var deparsed = PgSqlParser.Parser.Deparse(tree);

            var text = deparsed.Value ?? string.Empty;

            return text.StartsWith(Prefix, StringComparison.Ordinal) ? text[Prefix.Length..] : text;
        }
    }
}
