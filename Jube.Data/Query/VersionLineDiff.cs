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

namespace Jube.Data.Query
{
    using System;
    using System.Collections.Generic;

    public static class VersionLineDiff
    {
        public const string Same = "Same";
        public const string Added = "Added";
        public const string Removed = "Removed";
        public const string Gap = "Gap";

        private const int ContextLines = 2;
        private const long CellLimit = 4_000_000;

        public static bool IsMultiLine(string text)
        {
            return text is not null && text.Contains('\n');
        }

        public static IReadOnlyList<VersionDiffLine> Compare(string before, string after)
        {
            var a = LinesOf(before);
            var b = LinesOf(after);
            var start = CommonPrefixLength(a, b);
            var endA = a.Length;
            var endB = b.Length;

            while (endA > start && endB > start && a[endA - 1] == b[endB - 1])
            {
                endA--;
                endB--;
            }

            var lines = new List<VersionDiffLine>();

            AddSame(lines, a, 0, start);

            lines.AddRange(Middle(a[start..endA], b[start..endB]));

            AddSame(lines, a, endA, a.Length);

            return WithContext(lines);
        }

        private static int CommonPrefixLength(string[] a, string[] b)
        {
            var start = 0;

            while (start < a.Length && start < b.Length && a[start] == b[start])
            {
                start++;
            }

            return start;
        }

        private static void AddSame(List<VersionDiffLine> lines, string[] source, int from, int to)
        {
            for (var i = from; i < to; i++)
            {
                lines.Add(new VersionDiffLine(Same, source[i]));
            }
        }

        private static string[] LinesOf(string text)
        {
            return string.IsNullOrEmpty(text) ? [] : text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        private static List<VersionDiffLine> Middle(string[] a, string[] b)
        {
            var result = new List<VersionDiffLine>();

            if ((long)a.Length * b.Length > CellLimit)
            {
                result.AddRange(Array.ConvertAll(a, line => new VersionDiffLine(Removed, line)));
                result.AddRange(Array.ConvertAll(b, line => new VersionDiffLine(Added, line)));

                return result;
            }

            var width = b.Length + 1;
            var table = BuildTable(a, b, width);

            WalkTable(a, b, table, width, result);

            return result;
        }

        private static void WalkTable(string[] a, string[] b, int[] table, int width, List<VersionDiffLine> result)
        {
            var x = 0;
            var y = 0;

            while (x < a.Length && y < b.Length)
            {
                if (a[x] == b[y])
                {
                    result.Add(new VersionDiffLine(Same, a[x]));
                    x++;
                    y++;
                }
                else if (table[(x + 1) * width + y] >= table[x * width + y + 1])
                {
                    result.Add(new VersionDiffLine(Removed, a[x++]));
                }
                else
                {
                    result.Add(new VersionDiffLine(Added, b[y++]));
                }
            }

            while (x < a.Length)
            {
                result.Add(new VersionDiffLine(Removed, a[x++]));
            }

            while (y < b.Length)
            {
                result.Add(new VersionDiffLine(Added, b[y++]));
            }
        }

        private static int[] BuildTable(string[] a, string[] b, int width)
        {
            var table = new int[(a.Length + 1) * width];

            for (var i = a.Length - 1; i >= 0; i--)
            {
                for (var j = b.Length - 1; j >= 0; j--)
                {
                    table[i * width + j] = a[i] == b[j]
                        ? table[(i + 1) * width + j + 1] + 1
                        : Math.Max(table[(i + 1) * width + j], table[i * width + j + 1]);
                }
            }

            return table;
        }

        private static List<VersionDiffLine> WithContext(List<VersionDiffLine> lines)
        {
            var kept = new List<VersionDiffLine>();

            for (var index = 0; index < lines.Count; index++)
            {
                var near = lines[index].Kind != Same;

                for (var step = 1; step <= ContextLines && !near; step++)
                {
                    near = (index - step >= 0 && lines[index - step].Kind != Same)
                           || (index + step < lines.Count && lines[index + step].Kind != Same);
                }

                if (near)
                {
                    kept.Add(lines[index]);
                }
                else if (kept.Count == 0 || kept[^1].Kind != Gap)
                {
                    kept.Add(new VersionDiffLine(Gap, string.Empty));
                }
            }

            return kept;
        }
    }
}