/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.Text;

namespace Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources
{
    public static class LegacyXPathSegments
    {
        private const string Filter = "?(@";

        public static IReadOnlyList<string> Of(string xPath)
        {
            var text = xPath?.Trim() ?? string.Empty;
            var segments = new List<string>();
            var position = text.StartsWith('$') ? 1 : 0;

            while (position < text.Length)
            {
                if (text[position] == '.')
                {
                    position++;
                    continue;
                }

                var segment = text[position] == '['
                    ? Bracketed(text, ref position)
                    : Bare(text, ref position);

                if (string.IsNullOrEmpty(segment))
                {
                    return [];
                }

                segments.Add(segment);
            }

            return segments;
        }

        private static string Bare(string text, ref int position)
        {
            var start = position;

            while (position < text.Length && text[position] != '.' && text[position] != '[')
            {
                position++;
            }

            return text[start..position].Trim();
        }

        private static string Bracketed(string text, ref int position)
        {
            var close = text.IndexOf(']', position);

            if (close < 0)
            {
                return null;
            }

            var inner = text[(position + 1)..close].Trim();

            if (inner.Length > 0 && int.TryParse(inner, out _))
            {
                position = close + 1;
                return $"[{inner}]";
            }

            var filter = inner.StartsWith(Filter, System.StringComparison.Ordinal);
            var quote = text.IndexOfAny(['\'', '"'], position);

            if (quote < 0 || (!filter && text[(position + 1)..quote].Trim().Length > 0))
            {
                return null;
            }

            var value = new StringBuilder();
            var cursor = quote + 1;

            while (cursor < text.Length && text[cursor] != text[quote])
            {
                if (text[cursor] == '\\' && cursor + 1 < text.Length)
                {
                    cursor++;
                }

                value.Append(text[cursor++]);
            }

            var end = cursor < text.Length ? text.IndexOf(']', cursor) : -1;

            if (end < 0)
            {
                return null;
            }

            position = end + 1;
            return value.ToString();
        }
    }
}
