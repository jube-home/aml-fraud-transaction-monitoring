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
using Jube.Process.Guard.Models;

namespace Jube.Process.Guard
{
    internal static class ExpressionLexer
    {
        public const string NotAllowed = "ConditionNotAllowed";

        private const string Alphabet =
            "only variable names, quoted text, numbers, true, false, null, the words and, or, not, empty, eq, ne, "
            + "lt, le, gt and ge, brackets and single spaces can appear";

        public static List<ExpressionToken> Tokenise(string text)
        {
            if (text.Length > ExpressionVocabulary.MaximumConditionCharacters)
            {
                throw Refused($"it is longer than {ExpressionVocabulary.MaximumConditionCharacters} characters");
            }

            var tokens = new List<ExpressionToken>();
            var position = 0;

            while (position < text.Length)
            {
                var current = text[position];

                if (current == ' ')
                {
                    position++;

                    continue;
                }

                if (tokens.Count == ExpressionVocabulary.MaximumTokens)
                {
                    throw Refused($"it has more than {ExpressionVocabulary.MaximumTokens} words and symbols");
                }

                switch (current)
                {
                    case '(':
                        tokens.Add(new ExpressionToken(ExpressionTokenKind.Open, "("));
                        position++;

                        break;
                    case ')':
                        tokens.Add(new ExpressionToken(ExpressionTokenKind.Close, ")"));
                        position++;

                        break;
                    case '\'':
                        position = Quoted(text, position, tokens);
                        Delimited(text, position);

                        break;
                    default:
                        position = Bare(text, position, tokens);
                        Delimited(text, position);

                        break;
                }
            }

            return tokens;
        }

        private static int Quoted(string text, int position, List<ExpressionToken> tokens)
        {
            var start = position + 1;
            var end = start;

            while (end < text.Length && text[end] != '\'')
            {
                if (!ExpressionVocabulary.IsTextCharacter(text[end]))
                {
                    throw Refused("quoted text may hold only letters, digits, spaces and _ . : / @ + , -");
                }

                end++;
            }

            if (end == text.Length)
            {
                throw Refused("a quotation mark is not closed");
            }

            if (end - start > ExpressionVocabulary.MaximumTextCharacters)
            {
                throw Refused($"quoted text is longer than {ExpressionVocabulary.MaximumTextCharacters} characters");
            }

            tokens.Add(new ExpressionToken(ExpressionTokenKind.Text, text[start..end]));

            return end + 1;
        }

        private static int Bare(string text, int position, List<ExpressionToken> tokens)
        {
            var end = position;
            var number = text[position] == '-' || char.IsAsciiDigit(text[position]);

            if (number)
            {
                end++;

                while (end < text.Length && (char.IsAsciiDigit(text[end]) || text[end] == '.'))
                {
                    end++;
                }
            }
            else
            {
                while (end < text.Length && (char.IsAsciiLetterOrDigit(text[end]) || text[end] == '_'))
                {
                    end++;
                }
            }

            if (end == position)
            {
                throw Refused(Alphabet);
            }

            var word = text[position..end];

            if (number)
            {
                if (!ExpressionVocabulary.IsNumber(word))
                {
                    throw Refused("a number is digits with an optional leading minus sign and decimal part");
                }

                tokens.Add(new ExpressionToken(ExpressionTokenKind.Number, word));
            }
            else
            {
                if (!ExpressionVocabulary.IsName(word))
                {
                    throw Refused($"a name is longer than {ExpressionVocabulary.MaximumNameCharacters} characters");
                }

                tokens.Add(new ExpressionToken(ExpressionTokenKind.Word, word));
            }

            return end;
        }

        private static void Delimited(string text, int position)
        {
            if (position < text.Length && text[position] is not (' ' or '(' or ')'))
            {
                throw Refused(Alphabet);
            }
        }

        private static ExpressionRefusedException Refused(string reason)
        {
            return new ExpressionRefusedException(NotAllowed, reason);
        }
    }
}
