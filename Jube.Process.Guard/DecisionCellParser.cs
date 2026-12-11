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

using Jube.Process.Guard.Exceptions;

namespace Jube.Process.Guard
{
    public static class DecisionCellParser
    {
        public const string NotAllowed = "DecisionCellNotAllowed";

        private static readonly string[] comparisons = ["<=", ">=", "<", ">"];

        public static void InputExpression(string text)
        {
            var name = Trim(text);

            if (!ExpressionVocabulary.IsVariable(name))
            {
                throw Refused("an input expression is one variable name that is not reserved");
            }
        }

        public static void InputEntry(string text)
        {
            var body = Trim(text);

            if (body is "" or "-")
            {
                return;
            }

            if (body.StartsWith("not(", StringComparison.Ordinal))
            {
                if (!body.EndsWith(')'))
                {
                    throw Refused("not( is not closed");
                }

                body = body[4..^1];
            }

            Tests(body);
        }

        public static void AllowedValues(string text)
        {
            var body = Trim(text);

            if (body.Length > 0)
            {
                Tests(body);
            }
        }

        public static void Literal(string text, bool allowEmpty)
        {
            var body = Trim(text);

            if (allowEmpty && body.Length == 0)
            {
                return;
            }

            var position = 0;
            ReadLiteral(body, ref position);

            if (position != body.Length)
            {
                throw Refused("only one literal value can appear here");
            }
        }

        private static string Trim(string text)
        {
            return text.Length > ExpressionVocabulary.MaximumConditionCharacters
                ? throw Refused($"it is longer than {ExpressionVocabulary.MaximumConditionCharacters} characters")
                : text.Trim(' ', '\t', '\r', '\n');
        }

        private static void Tests(string body)
        {
            var position = 0;

            while (true)
            {
                Test(body, ref position);
                Spaces(body, ref position);

                if (position == body.Length)
                {
                    return;
                }

                if (body[position] != ',')
                {
                    throw Refused("tests are separated by commas");
                }

                position++;
            }
        }

        private static void Test(string body, ref int position)
        {
            Spaces(body, ref position);

            if (position < body.Length && body[position] is '[' or '(' or ']')
            {
                position++;
                Spaces(body, ref position);
                ReadNumber(body, ref position);
                Spaces(body, ref position);
                Expect(body, ref position, "..");
                Spaces(body, ref position);
                ReadNumber(body, ref position);
                Spaces(body, ref position);

                if (position >= body.Length || body[position] is not (']' or ')' or '['))
                {
                    throw Refused("a range is not closed");
                }

                position++;

                return;
            }

            var rest = body[position..];
            var comparison = comparisons.FirstOrDefault(c => rest.StartsWith(c, StringComparison.Ordinal));

            if (comparison is not null)
            {
                position += comparison.Length;
                Spaces(body, ref position);
            }

            ReadLiteral(body, ref position);
        }

        private static void ReadLiteral(string body, ref int position)
        {
            if (position >= body.Length)
            {
                throw Refused("a value is expected");
            }

            if (body[position] == '"')
            {
                var start = ++position;

                while (position < body.Length && body[position] != '"')
                {
                    if (!ExpressionVocabulary.IsTextCharacter(body[position]))
                    {
                        throw Refused("quoted text may hold only letters, digits, spaces and _ . : / @ + , -");
                    }

                    position++;
                }

                if (position == body.Length || position - start > ExpressionVocabulary.MaximumTextCharacters)
                {
                    throw Refused("quoted text is not closed or is too long");
                }

                position++;

                return;
            }

            foreach (var word in new[] { "true", "false", "null" })
            {
                if (!body.AsSpan(position).StartsWith(word, StringComparison.Ordinal))
                {
                    continue;
                }

                position += word.Length;

                return;
            }

            ReadNumber(body, ref position);
        }

        private static void ReadNumber(string body, ref int position)
        {
            var start = position;

            if (position < body.Length && body[position] == '-')
            {
                position++;
            }

            while (position < body.Length && (char.IsAsciiDigit(body[position])
                                              || (body[position] == '.' && position + 1 < body.Length
                                                                        && char.IsAsciiDigit(body[position + 1]))))
            {
                position++;
            }

            if (!ExpressionVocabulary.IsNumber(body[start..position]))
            {
                throw Refused("a value is a number, quoted text, true, false or null");
            }
        }

        private static void Spaces(string body, ref int position)
        {
            while (position < body.Length && body[position] == ' ')
            {
                position++;
            }
        }

        private static void Expect(string body, ref int position, string expected)
        {
            if (!body.AsSpan(position).StartsWith(expected, StringComparison.Ordinal))
            {
                throw Refused($"'{expected}' is expected in a range");
            }

            position += expected.Length;
        }

        private static ExpressionRefusedException Refused(string reason)
        {
            return new ExpressionRefusedException(NotAllowed, reason);
        }
    }
}
