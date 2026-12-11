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

namespace Jube.Schema.DoBlocks.Functions
{
    public static class PostgresLike
    {
        public static bool IsMatch(string text, string pattern)
        {
            var builder = new StringBuilder("\\A");

            for (var i = 0; i < pattern.Length; i++)
            {
                var character = pattern[i];

                switch (character)
                {
                    case '\\' when i + 1 < pattern.Length:
                        i++;
                        builder.Append(Regex.Escape(pattern[i].ToString()));

                        break;
                    case '\\':
                        throw new Exceptions.NotEvaluableException("LIKE pattern ends with an escape character");
                    case '%':
                        builder.Append(".*");

                        break;
                    case '_':
                        builder.Append('.');

                        break;
                    default:
                        builder.Append(Regex.Escape(character.ToString()));

                        break;
                }
            }

            builder.Append("\\z");

            return Regex.IsMatch(text, builder.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(5));
        }
    }
}
