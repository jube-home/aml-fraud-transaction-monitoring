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
using Jube.Schema.Fold.Models;

namespace Jube.Schema.Poco
{
    public static class PocoIndexKeyText
    {
        private static readonly Regex bareName = new(@"^[\p{L}\p{N}_$#@.-]+$", RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        public static string Format(IndexKeyDescription key)
        {
            var text = new StringBuilder(key.Column != null ? Name(key.Column) : "(" + key.Expression + ")");

            if (key.Collation != null)
            {
                text.Append(" COLLATE ").Append(Name(key.Collation));
            }

            if (key.OperatorClass != null)
            {
                text.Append(' ').Append(Name(key.OperatorClass));
            }

            if (key.Descending)
            {
                text.Append(" DESC");
            }

            if (key.Descending != key.NullsFirst)
            {
                text.Append(key.NullsFirst ? " NULLS FIRST" : " NULLS LAST");
            }

            return text.ToString();
        }

        public static IndexKeyDescription Parse(string text)
        {
            var position = 0;

            SkipWhitespace(text, ref position);

            string? column = null;
            string? expression = null;

            if (position < text.Length && text[position] == '(')
            {
                expression = Expression(text, ref position);
            }
            else
            {
                column = Name(text, ref position);
            }

            var descending = false;
            bool? nullsFirst = null;
            string? operatorClass = null;
            string? collation = null;

            while (true)
            {
                SkipWhitespace(text, ref position);

                if (position >= text.Length)
                {
                    break;
                }

                var word = Name(text, ref position);

                if (string.Equals(word, "COLLATE", StringComparison.OrdinalIgnoreCase))
                {
                    SkipWhitespace(text, ref position);

                    collation = Name(text, ref position);
                }
                else if (string.Equals(word, "DESC", StringComparison.OrdinalIgnoreCase))
                {
                    descending = true;
                }
                else if (string.Equals(word, "ASC", StringComparison.OrdinalIgnoreCase))
                {
                    descending = false;
                }
                else if (string.Equals(word, "NULLS", StringComparison.OrdinalIgnoreCase))
                {
                    SkipWhitespace(text, ref position);

                    var placement = Name(text, ref position);

                    nullsFirst = placement.ToUpperInvariant() switch
                    {
                        "FIRST" => true,
                        "LAST" => false,
                        _ => throw new FormatException(
                            $"NULLS must be followed by FIRST or LAST in the index key '{text}'.")
                    };
                }
                else
                {
                    operatorClass = word;
                }
            }

            return new IndexKeyDescription(column, expression, descending, nullsFirst ?? descending, operatorClass,
                collation);
        }

        private static string Name(string value)
        {
            return bareName.IsMatch(value)
                ? value
                : "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        private static void SkipWhitespace(string text, ref int position)
        {
            while (position < text.Length && char.IsWhiteSpace(text[position]))
            {
                position++;
            }
        }

        private static string Name(string text, ref int position)
        {
            if (position >= text.Length)
            {
                throw new FormatException($"An index key name is missing in '{text}'.");
            }

            if (text[position] == '"')
            {
                var builder = new StringBuilder();

                position++;

                while (position < text.Length)
                {
                    if (text[position] == '"')
                    {
                        if (position + 1 < text.Length && text[position + 1] == '"')
                        {
                            builder.Append('"');

                            position += 2;

                            continue;
                        }

                        position++;

                        return builder.ToString();
                    }

                    builder.Append(text[position]);

                    position++;
                }

                throw new FormatException($"A quoted name is not closed in the index key '{text}'.");
            }

            var start = position;

            while (position < text.Length && !char.IsWhiteSpace(text[position]))
            {
                position++;
            }

            return text[start..position];
        }

        private static string Expression(string text, ref int position)
        {
            var depth = 0;
            var start = position + 1;
            var quote = '\0';

            for (; position < text.Length; position++)
            {
                var character = text[position];

                if (quote != '\0')
                {
                    if (character == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                switch (character)
                {
                    case '\'':
                    case '"':
                        quote = character;

                        break;
                    case '(':
                        depth++;

                        break;
                    case ')':
                        depth--;

                        if (depth == 0)
                        {
                            var expression = text[start..position];

                            position++;

                            return expression;
                        }

                        break;
                }
            }

            throw new FormatException($"The parenthesised expression is not closed in the index key '{text}'.");
        }
    }
}