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

using System.Text.RegularExpressions;

namespace Jube.Schema.DoBlocks
{
    internal static class DoBlockStatementText
    {
        private static readonly Regex keyword = new(@"^\s*([A-Za-z]+)", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

        private static readonly HashSet<string> data =
            new(["INSERT", "UPDATE", "DELETE", "MERGE", "VALUES"], StringComparer.Ordinal);

        public static string FirstKeyword(string sql)
        {
            var match = keyword.Match(sql);

            return match.Success ? match.Groups[1].Value.ToUpperInvariant() : string.Empty;
        }

        public static bool IsDataManipulation(string sql)
        {
            return data.Contains(FirstKeyword(sql));
        }

        public static bool IsSelect(string sql)
        {
            return FirstKeyword(sql) is "SELECT" or "WITH";
        }
    }
}
