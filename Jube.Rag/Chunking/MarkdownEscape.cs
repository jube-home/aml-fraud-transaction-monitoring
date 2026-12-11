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

using System.Text;

namespace Jube.Rag.Chunking
{
    internal static class MarkdownEscape
    {
        public static void AppendCodeBlock(StringBuilder sb, string content, string? language)
        {
            var fence = new string('`', Math.Max(3, LongestBacktickRun(content) + 1));
            sb.AppendLine(string.IsNullOrEmpty(language) ? fence : $"{fence}{language}");
            sb.AppendLine(content);
            sb.AppendLine(fence);
        }

        public static string InlineCode(string content)
        {
            var fence = new string('`', Math.Max(1, LongestBacktickRun(content) + 1));
            var pad = content.Length == 0 || content[0] == '`' || content[^1] == '`' ? " " : "";
            return $"{fence}{pad}{content}{pad}{fence}";
        }

        private static int LongestBacktickRun(string content)
        {
            var max = 0;
            var run = 0;
            foreach (var ch in content)
            {
                run = ch == '`' ? run + 1 : 0;
                if (run > max)
                {
                    max = run;
                }
            }

            return max;
        }
    }
}