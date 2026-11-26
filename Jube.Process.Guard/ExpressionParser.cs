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

using System.Collections;
using System.Globalization;
using Jube.Process.Guard.Exceptions;
using Jube.Process.Guard.Models;

namespace Jube.Process.Guard
{
    internal sealed class ExpressionParser(IReadOnlyList<ExpressionToken> tokens, IReadOnlyDictionary<string, object?> variables)
    {
        private int position;

        public object? Parse()
        {
            var value = Or(true);

            if (position != tokens.Count)
            {
                throw new ExpressionEvaluationException($"'{tokens[position].Text}' was not expected here");
            }

            return value;
        }

        private bool At(string text)
        {
            return position < tokens.Count && tokens[position].Kind is "op" or "id" && tokens[position].Text == text;
        }

        private bool AtAny(params string[] texts)
        {
            return texts.Any(At);
        }

        private object? Or(bool live)
        {
            var left = And(live);

            while (AtAny("||", "or"))
            {
                position++;

                var decided = live && Truth(left);
                var right = And(live && !decided);

                left = decided || (live && Truth(right));
            }

            return left;
        }

        private object? And(bool live)
        {
            var left = Equality(live);

            while (AtAny("&&", "and"))
            {
                position++;

                var decided = live && !Truth(left);
                var right = Equality(live && !decided);

                left = !decided && live && Truth(left) && Truth(right);
            }

            return left;
        }

        private object? Equality(bool live)
        {
            var left = Relational(live);

            while (AtAny("==", "eq", "!=", "ne"))
            {
                var negate = AtAny("!=", "ne");

                position++;

                var right = Relational(live);

                if (live)
                {
                    left = Compare(left, right) is 0 != negate;
                }
            }

            return left;
        }

        private object? Relational(bool live)
        {
            var left = Unary(live);

            while (AtAny("<", ">", "<=", ">=", "lt", "gt", "le", "ge"))
            {
                var op = tokens[position].Text;

                position++;

                var right = Unary(live);

                if (live)
                {
                    var order = Compare(left, right);

                    left = op switch
                    {
                        "<" or "lt" => order < 0,
                        ">" or "gt" => order > 0,
                        "<=" or "le" => order <= 0,
                        _ => order >= 0
                    };
                }
            }

            return left;
        }

        private object? Unary(bool live)
        {
            if (AtAny("!", "not"))
            {
                position++;

                var operand = Unary(live);

                return live ? !Truth(operand) : null;
            }

            if (At("empty"))
            {
                position++;

                var operand = UnaryTolerant(live);

                return live ? IsEmpty(operand) : null;
            }

            return Primary(live);
        }

        private object? UnaryTolerant(bool live)
        {
            if (position < tokens.Count && tokens[position] is { Kind: "id" } token
                                        && !AtAny("empty", "not", "true", "false", "null"))
            {
                position++;

                return live && variables.TryGetValue(token.Text, out var value) ? value : null;
            }

            return Unary(live);
        }

        private object? Primary(bool live)
        {
            if (position >= tokens.Count)
            {
                throw new ExpressionEvaluationException("the expression ends where a value was expected");
            }

            var token = tokens[position];

            position++;

            switch (token.Kind)
            {
                case "str":
                    return token.Text;
                case "num":
                    return double.Parse(token.Text, CultureInfo.InvariantCulture);
                case "op" when token.Text == "(":
                    var inner = Or(live);

                    if (!At(")"))
                    {
                        throw new ExpressionEvaluationException("a closing bracket is missing");
                    }

                    position++;

                    return inner;
                case "id":
                    switch (token.Text)
                    {
                        case "true":
                            return true;
                        case "false":
                            return false;
                        case "null":
                            return null;
                    }

                    if (!live)
                    {
                        return null;
                    }

                    return variables.TryGetValue(token.Text, out var value)
                        ? value
                        : throw new ExpressionEvaluationException($"the variable '{token.Text}' has no value at this point");
                default:
                    throw new ExpressionEvaluationException($"'{token.Text}' was not expected here");
            }
        }

        private static bool Truth(object? value)
        {
            return value switch
            {
                null => false,
                bool b => b,
                string s when bool.TryParse(s, out var parsed) => parsed,
                _ => throw new ExpressionEvaluationException("a true or false value was needed")
            };
        }

        private static bool IsEmpty(object? value)
        {
            return value switch
            {
                null => true,
                string s => s.Length == 0,
                IEnumerable enumerable => !enumerable.GetEnumerator().MoveNext(),
                _ => false
            };
        }

        private static bool IsNumber(object? value)
        {
            return value is double or long or int or decimal or float or short or byte;
        }

        private static int Compare(object? left, object? right)
        {
            if (left is null || right is null)
            {
                return left is null && right is null ? 0 : left is null ? -1 : 1;
            }

            if (IsNumber(left) || IsNumber(right))
            {
                return Number(left).CompareTo(Number(right));
            }

            if (left is bool || right is bool)
            {
                return Truth(left).CompareTo(Truth(right));
            }

            return string.CompareOrdinal(Convert.ToString(left, CultureInfo.InvariantCulture),
                Convert.ToString(right, CultureInfo.InvariantCulture));
        }

        private static double Number(object? value)
        {
            if (value is string text)
            {
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : throw new ExpressionEvaluationException($"'{text}' is not a number");
            }

            return value is bool
                ? throw new ExpressionEvaluationException("a number was needed")
                : Convert.ToDouble(value, CultureInfo.InvariantCulture);
        }
    }
}
