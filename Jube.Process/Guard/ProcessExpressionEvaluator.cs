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
    public static class ProcessExpressionEvaluator
    {
        public static ExpressionEvaluation EvaluateCondition(string text,
            IReadOnlyDictionary<string, object?> variables)
        {
            try
            {
                var value = ExpressionEvaluator.Evaluate(ConditionParser.Parse(text), variables);

                return value switch
                {
                    bool => ExpressionEvaluation.Of(value),
                    null => ExpressionEvaluation.Of(false),
                    string s when bool.TryParse(s, out var parsed) => ExpressionEvaluation.Of(parsed),
                    _ => ExpressionEvaluation.Failed("the condition does not come out as true or false")
                };
            }
            catch (ExpressionRefusedException exception)
            {
                return ExpressionEvaluation.Failed(exception.Message);
            }
            catch (ExpressionEvaluationException exception)
            {
                return ExpressionEvaluation.Failed(exception.Message);
            }
        }

        public static ExpressionEvaluation EvaluateVariable(string name,
            IReadOnlyDictionary<string, object?> variables)
        {
            return variables.TryGetValue(name, out var value)
                ? ExpressionEvaluation.Of(value)
                : ExpressionEvaluation.Failed($"the variable '{name}' has no value at this point");
        }
    }
}