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

using System.Linq;
using System.Text.RegularExpressions;

namespace Jube.Test.Infrastructure
{
    public static class MarkdownText
    {
#pragma warning disable SYSLIB1045
        private static readonly Regex separatorCell = new("^:?-+:?$", RegexOptions.Compiled);

        private static readonly Regex softBreak = new(@"(?<=\S)\n[ \t]*(?=[^\s|#>`<{\-*+0-9])",
            RegexOptions.Compiled);
#pragma warning restore SYSLIB1045

        public static string Unpadded(string text)
        {
            return string.Join('\n', text.Replace("\r\n", "\n").Split('\n').Select(UnpaddedLine));
        }

        public static string Unwrapped(string text)
        {
            return softBreak.Replace(text.Replace("\r\n", "\n"), " ");
        }

        private static string UnpaddedLine(string line)
        {
            var trimmed = line.Trim();

            if (trimmed.Length < 2 || trimmed[0] != '|' || trimmed[^1] != '|')
            {
                return line;
            }

            var cells = trimmed[1..^1].Split('|').Select(c => c.Trim())
                .Select(c => separatorCell.IsMatch(c) ? "---" : c);

            return "| " + string.Join(" | ", cells) + " |";
        }
    }
}