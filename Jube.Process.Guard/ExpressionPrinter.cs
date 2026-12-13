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

using System.Text;
using Jube.Process.Guard.Models;

namespace Jube.Process.Guard
{
    public static class ExpressionPrinter
    {
        public static string ToEngine(ExpressionNode node)
        {
            var text = new StringBuilder("${");
            Print(node, text, 0, true);

            return text.Append('}').ToString();
        }

        public static string ToEngineVariable(string name)
        {
            return ExpressionVocabulary.IsVariable(name)
                ? "${" + name + "}"
                : throw new ArgumentException("Not a variable name.", nameof(name));
        }

        public static string ToNeutral(ExpressionNode node)
        {
            var text = new StringBuilder();
            Print(node, text, 0, false);

            return text.ToString();
        }

        private static int Precedence(ExpressionNodeKind kind)
        {
            return kind switch
            {
                ExpressionNodeKind.Or => 1,
                ExpressionNodeKind.And => 2,
                ExpressionNodeKind.Not or ExpressionNodeKind.Empty => 3,
                >= ExpressionNodeKind.Equal and <= ExpressionNodeKind.GreaterOrEqual => 4,
                _ => 5
            };
        }

        private static void Print(ExpressionNode node, StringBuilder text, int least, bool full)
        {
            var precedence = Precedence(node.Kind);
            var bracket = precedence < 5 && (full || precedence < least);

            if (bracket)
            {
                text.Append('(');
            }

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (node.Kind)
            {
                case ExpressionNodeKind.Not:
                case ExpressionNodeKind.Empty:
                    text.Append(node.Value).Append(' ');
                    Print(node.Children[0], text, precedence, full);

                    break;
                case ExpressionNodeKind.Text:
                    text.Append('\'').Append(node.Value).Append('\'');

                    break;
                case ExpressionNodeKind.Variable:
                case ExpressionNodeKind.Number:
                case ExpressionNodeKind.True:
                case ExpressionNodeKind.False:
                case ExpressionNodeKind.Null:
                    text.Append(node.Value);

                    break;
                default:
                    var comparison = precedence == 4;

                    Print(node.Children[0], text, comparison ? 5 : precedence, full);
                    text.Append(' ').Append(node.Value).Append(' ');
                    Print(node.Children[1], text, comparison ? 5 : precedence + 1, full);

                    break;
            }

            if (bracket)
            {
                text.Append(')');
            }
        }
    }
}
