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
    public static class ProcessExpressionEvaluator
    {
        public static bool ContainsExpression(string value)
        {
            return ExpressionGrammar.ContainsExpression(value);
        }

        public static ExpressionEvaluation Evaluate(string text, IReadOnlyDictionary<string, object?> variables)
        {
            if (!ExpressionGrammar.TryValidate(text, out var reason))
            {
                return ExpressionEvaluation.Failed(reason);
            }

            var trimmed = text.Trim();
            var body = trimmed[2..^1];
            var tokens = new List<ExpressionToken>();
            var position = 0;

            while (position < body.Length)
            {
                var match = ExpressionGrammar.NextToken(body, position);

                position += match.Length;

                if (match.Groups["ws"].Success)
                {
                    continue;
                }

                if (match.Groups["str"].Success)
                {
                    var literal = match.Groups["str"].Value;

                    tokens.Add(new ExpressionToken("str", literal[1..^1]));
                }
                else if (match.Groups["num"].Success)
                {
                    tokens.Add(new ExpressionToken("num", match.Groups["num"].Value));
                }
                else if (match.Groups["op"].Success)
                {
                    tokens.Add(new ExpressionToken("op", match.Groups["op"].Value));
                }
                else
                {
                    tokens.Add(new ExpressionToken("id", match.Groups["id"].Value));
                }
            }

            try
            {
                return ExpressionEvaluation.Of(new ExpressionParser(tokens, variables).Parse());
            }
            catch (ExpressionEvaluationException exception)
            {
                return ExpressionEvaluation.Failed(exception.Message);
            }
        }

        public static ExpressionEvaluation EvaluateCondition(string text, IReadOnlyDictionary<string, object?> variables)
        {
            var result = Evaluate(text, variables);

            if (!result.Succeeded)
            {
                return result;
            }

            return result.Value switch
            {
                bool => result,
                null => ExpressionEvaluation.Of(false),
                string s when bool.TryParse(s, out var parsed) => ExpressionEvaluation.Of(parsed),
                _ => ExpressionEvaluation.Failed("the condition does not come out as true or false")
            };
        }
    }
}
