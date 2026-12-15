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
using System.Text.RegularExpressions;
using Jube.Schema.DoBlocks.Exceptions;

namespace Jube.Schema.DoBlocks.Functions
{
    public static class PostgresRegex
    {
        private static readonly string[] unsupported =
        [
            "[:", "\\m", "\\M", "\\y", "\\Y", "\\A", "\\Z", "\\<", "\\>", "(?e", "(?x", "(?q", "(?s", "(?n", "(?i",
            "(?c", "(?b"
        ];

        public static bool IsMatch(string text, string pattern)
        {
            return Compile(pattern, false).IsMatch(text);
        }

        public static string Replace(string text, string pattern, string replacement, string? flags)
        {
            var global = false;
            var insensitive = false;

            foreach (var flag in flags ?? string.Empty)
            {
                switch (flag)
                {
                    case 'g':
                        global = true;

                        break;
                    case 'i':
                        insensitive = true;

                        break;
                    default:
                        throw new NotEvaluableException("regexp_replace flag " + flag + " is not supported");
                }
            }

            var regex = Compile(pattern, insensitive);

            return regex.Replace(text, match => Expand(match, replacement), global ? -1 : 1);
        }

        private static Regex Compile(string pattern, bool insensitive)
        {
            foreach (var token in unsupported)
            {
                if (pattern.Contains(token, StringComparison.Ordinal))
                {
                    throw new NotEvaluableException("The regular expression " + pattern + " uses " + token +
                                                    ", which differs between PostgreSQL and the model");
                }
            }

            if (HasUnescapedDollar(pattern))
            {
                throw new NotEvaluableException("The regular expression " + pattern +
                                                " is anchored at the end, which differs between PostgreSQL and the model");
            }

            var options = RegexOptions.CultureInvariant | RegexOptions.Singleline;

            if (insensitive)
            {
                options |= RegexOptions.IgnoreCase;
            }

            return new Regex(pattern, options, TimeSpan.FromSeconds(5));
        }

        private static bool HasUnescapedDollar(string pattern)
        {
            for (var i = 0; i < pattern.Length; i++)
            {
                switch (pattern[i])
                {
                    case '\\':
                        i++;
                        break;
                    case '$':
                        return true;
                }
            }

            return false;
        }

        private static string Expand(Match match, string replacement)
        {
            var builder = new StringBuilder();

            for (var i = 0; i < replacement.Length; i++)
            {
                var character = replacement[i];

                if (character != '\\' || i + 1 >= replacement.Length)
                {
                    builder.Append(character);

                    continue;
                }

                i++;

                var escaped = replacement[i];

                switch (escaped)
                {
                    case >= '1' and <= '9':
                    {
                        var group = escaped - '0';

                        if (group < match.Groups.Count)
                        {
                            builder.Append(match.Groups[group].Value);
                        }

                        break;
                    }
                    case '&':
                        builder.Append(match.Value);
                        break;
                    default:
                        builder.Append(escaped);
                        break;
                }
            }

            return builder.ToString();
        }
    }
}