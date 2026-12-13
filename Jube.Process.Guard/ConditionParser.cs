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
    public static class ConditionParser
    {
        private static readonly Dictionary<string, ExpressionNodeKind> comparators = new(StringComparer.Ordinal)
        {
            ["eq"] = ExpressionNodeKind.Equal,
            ["ne"] = ExpressionNodeKind.NotEqual,
            ["lt"] = ExpressionNodeKind.Less,
            ["le"] = ExpressionNodeKind.LessOrEqual,
            ["gt"] = ExpressionNodeKind.Greater,
            ["ge"] = ExpressionNodeKind.GreaterOrEqual
        };

        public static ExpressionNode Parse(string text)
        {
            var tokens = ExpressionLexer.Tokenise(text.Trim(' ', '\t', '\r', '\n'));

            if (tokens.Count == 0)
            {
                throw Refused("it is empty");
            }

            var position = 0;
            var result = Or(tokens, ref position, 0);

            if (position != tokens.Count)
            {
                throw Refused("something follows a complete condition: join parts with and or or");
            }

            return result.Kind is ExpressionNodeKind.Text or ExpressionNodeKind.Number or ExpressionNodeKind.Null
                ? throw new ExpressionRefusedException("ConditionNotBoolean", "it does not come out as true or false")
                : result;
        }

        private static bool At(List<ExpressionToken> tokens, int position, string word)
        {
            return position < tokens.Count && tokens[position].Kind == ExpressionTokenKind.Word
                                           && tokens[position].Text == word;
        }

        private static ExpressionNode Or(List<ExpressionToken> tokens, ref int position, int depth)
        {
            var left = And(tokens, ref position, depth);

            while (At(tokens, position, "or"))
            {
                position++;
                left = new ExpressionNode(ExpressionNodeKind.Or, "or", left, And(tokens, ref position, depth));
            }

            return left;
        }

        private static ExpressionNode And(List<ExpressionToken> tokens, ref int position, int depth)
        {
            var left = Unary(tokens, ref position, depth);

            while (At(tokens, position, "and"))
            {
                position++;
                left = new ExpressionNode(ExpressionNodeKind.And, "and", left, Unary(tokens, ref position, depth));
            }

            return left;
        }

        private static ExpressionNode Unary(List<ExpressionToken> tokens, ref int position, int depth)
        {
            if (At(tokens, position, "not"))
            {
                position++;

                return new ExpressionNode(ExpressionNodeKind.Not, "not", Unary(tokens, ref position, depth));
            }

            if (!At(tokens, position, "empty"))
            {
                return Comparison(tokens, ref position, depth);
            }

            position++;

            if (position >= tokens.Count || tokens[position].Kind != ExpressionTokenKind.Word
                                         || ExpressionVocabulary.Keywords.Contains(tokens[position].Text))
            {
                throw Refused("empty must be followed by a variable name");
            }

            return new ExpressionNode(ExpressionNodeKind.Empty, "empty", Variable(tokens[position++].Text));
        }

        private static ExpressionNode Comparison(List<ExpressionToken> tokens, ref int position, int depth)
        {
            var left = Operand(tokens, ref position, depth);

            if (position >= tokens.Count || tokens[position].Kind != ExpressionTokenKind.Word
                                         || !comparators.TryGetValue(tokens[position].Text, out var kind))
            {
                return left;
            }

            var word = tokens[position++].Text;

            return new ExpressionNode(kind, word, left, Operand(tokens, ref position, depth));
        }

        private static ExpressionNode Operand(List<ExpressionToken> tokens, ref int position, int depth)
        {
            if (position >= tokens.Count)
            {
                throw Refused("it ends where a value was expected");
            }

            var token = tokens[position++];

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (token.Kind)
            {
                case ExpressionTokenKind.Text:
                    return new ExpressionNode(ExpressionNodeKind.Text, token.Text);
                case ExpressionTokenKind.Number:
                    return new ExpressionNode(ExpressionNodeKind.Number, token.Text);
                case ExpressionTokenKind.Open:
                    if (depth == ExpressionVocabulary.MaximumBracketDepth)
                    {
                        throw Refused($"brackets nest deeper than {ExpressionVocabulary.MaximumBracketDepth}");
                    }

                    var inner = Or(tokens, ref position, depth + 1);

                    if (position >= tokens.Count || tokens[position].Kind != ExpressionTokenKind.Close)
                    {
                        throw Refused("the brackets do not balance");
                    }

                    position++;

                    return inner;
                case ExpressionTokenKind.Close:
                    throw Refused("the brackets do not balance");
                default:
                    return token.Text switch
                    {
                        "true" => new ExpressionNode(ExpressionNodeKind.True, "true"),
                        "false" => new ExpressionNode(ExpressionNodeKind.False, "false"),
                        "null" => new ExpressionNode(ExpressionNodeKind.Null, "null"),
                        _ when ExpressionVocabulary.Keywords.Contains(token.Text) =>
                            throw Refused($"the word '{token.Text}' is not expected there"),
                        _ => Variable(token.Text)
                    };
            }
        }

        private static ExpressionNode Variable(string name)
        {
            return ExpressionVocabulary.IsReserved(name)
                ? throw new ExpressionRefusedException("VariableReserved",
                    $"'{name}' is a reserved name and cannot be used as a variable")
                : new ExpressionNode(ExpressionNodeKind.Variable, name);
        }

        private static ExpressionRefusedException Refused(string reason)
        {
            return new ExpressionRefusedException(ExpressionLexer.NotAllowed, reason);
        }
    }
}
