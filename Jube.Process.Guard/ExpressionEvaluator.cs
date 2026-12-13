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
    internal static class ExpressionEvaluator
    {
        public static object? Evaluate(ExpressionNode node, IReadOnlyDictionary<string, object?> variables)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (node.Kind)
            {
                case ExpressionNodeKind.Or:
                    return Truth(Evaluate(node.Children[0], variables))
                           || Truth(Evaluate(node.Children[1], variables));
                case ExpressionNodeKind.And:
                    return Truth(Evaluate(node.Children[0], variables))
                           && Truth(Evaluate(node.Children[1], variables));
                case ExpressionNodeKind.Not:
                    return !Truth(Evaluate(node.Children[0], variables));
                case ExpressionNodeKind.Empty:
                    return IsEmpty(variables.GetValueOrDefault(node.Children[0].Value));
                case ExpressionNodeKind.Variable:
                    return variables.TryGetValue(node.Value, out var value)
                        ? value
                        : throw new ExpressionEvaluationException(
                            $"the variable '{node.Value}' has no value at this point");
                case ExpressionNodeKind.Text:
                    return node.Value;
                case ExpressionNodeKind.Number:
                    return double.Parse(node.Value, CultureInfo.InvariantCulture);
                case ExpressionNodeKind.True:
                    return true;
                case ExpressionNodeKind.False:
                    return false;
                case ExpressionNodeKind.Null:
                    return null;
            }

            var order = Compare(Evaluate(node.Children[0], variables), Evaluate(node.Children[1], variables));

            return node.Kind switch
            {
                ExpressionNodeKind.Equal => order == 0,
                ExpressionNodeKind.NotEqual => order != 0,
                ExpressionNodeKind.Less => order < 0,
                ExpressionNodeKind.LessOrEqual => order <= 0,
                ExpressionNodeKind.Greater => order > 0,
                _ => order >= 0
            };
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
                IEnumerable enumerable => !enumerable.Cast<object?>().Any(),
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
