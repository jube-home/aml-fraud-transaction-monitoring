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

namespace Jube.Schema.Diagrams
{
    public static class MermaidTypes
    {
        private static readonly Regex arguments = new(@"\(([^)]*)\)", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        private static readonly Dictionary<string, string> known = new(StringComparer.Ordinal)
        {
            ["integer"] = "int",
            ["character varying"] = "varchar",
            ["character"] = "char",
            ["timestamp without time zone"] = "timestamp",
            ["timestamp with time zone"] = "timestamptz",
            ["time without time zone"] = "time",
            ["time with time zone"] = "timetz",
            ["double precision"] = "double",
            ["boolean"] = "bool"
        };

        public static string Map(string type)
        {
            var text = type.Trim().ToLowerInvariant();
            var dimensions = 0;

            while (text.EndsWith("[]", StringComparison.Ordinal))
            {
                text = text[..^2].TrimEnd();
                dimensions++;
            }

            var parts = arguments.Match(text);
            var args = parts.Success
                ? parts.Groups[1].Value
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                : [];

            var words = string.Join(" ", arguments.Replace(text, " ")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));

            var name = known.TryGetValue(words, out var mapped) ? mapped : Clean(words);

            if (name.Length == 0)
            {
                name = "unknown";
            }

            var builder = new StringBuilder(char.IsAsciiLetter(name[0]) || name[0] == '_' ? name : "t_" + name);

            if (args.Length == 1 && args[0].All(char.IsAsciiDigit))
            {
                builder.Append('(').Append(args[0]).Append(')');
            }
            else
            {
                foreach (var argument in args)
                {
                    builder.Append('_').Append(Clean(argument));
                }
            }

            for (var i = 0; i < dimensions; i++)
            {
                builder.Append("_array");
            }

            return builder.ToString();
        }

        private static string Clean(string text)
        {
            var builder = new StringBuilder(text.Length);

            foreach (var character in text)
            {
                builder.Append(char.IsAsciiLetterOrDigit(character) ? character : '_');
            }

            return builder.ToString().Trim('_');
        }
    }
}