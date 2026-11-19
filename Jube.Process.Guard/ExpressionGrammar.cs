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

using System.Text.RegularExpressions;

namespace Jube.Process.Guard
{
    internal static class ExpressionGrammar
    {
        private static readonly HashSet<string> keywordLiterals = new(StringComparer.Ordinal)
        {
            "true", "false", "null"
        };

        private static readonly HashSet<string> wordOperators = new(StringComparer.Ordinal)
        {
            "and", "or", "not", "eq", "ne", "lt", "gt", "le", "ge", "empty"
        };

        private static readonly HashSet<string> reserved = new(StringComparer.OrdinalIgnoreCase)
        {
            "execution", "task", "authenticatedUserId", "processInstance", "processEngine", "runtimeService",
            "taskService", "repositoryService", "historyService", "managementService", "identityService",
            "formService", "caseService", "decisionService", "T", "new", "class", "instanceof", "java", "javax",
            "org", "com", "this", "script", "env", "System"
        };

        private static readonly Regex token = new(
            @"\G(?:(?<ws>\s+)|(?<str>'[^'\\]*'|""[^""\\]*"")|(?<num>\d+(?:\.\d+)?)|"
            + @"(?<op>==|!=|<=|>=|&&|\|\||<|>|!|\(|\))|(?<id>[A-Za-z_][A-Za-z0-9_]*))",
            RegexOptions.Compiled);

        public static Match NextToken(string body, int position)
        {
            return token.Match(body, position);
        }

        public static bool ContainsExpression(string value)
        {
            return value.Contains("${", StringComparison.Ordinal) || value.Contains("#{", StringComparison.Ordinal);
        }

        public static bool TryValidate(string text, out string reason)
        {
            var trimmed = text.Trim();

            if (trimmed.Length < 4
                || !(trimmed.StartsWith("${", StringComparison.Ordinal)
                     || trimmed.StartsWith("#{", StringComparison.Ordinal))
                || !trimmed.EndsWith('}'))
            {
                reason = "an expression must be a single ${...} with nothing around it";

                return false;
            }

            var body = trimmed[2..^1];

            if (body.Contains('{') || body.Contains('}') || body.Contains('$') || body.Contains('#'))
            {
                reason = "expressions cannot be nested";

                return false;
            }

            var position = 0;
            var depth = 0;
            var previousWasVariable = false;
            var tokens = 0;

            while (position < body.Length)
            {
                var match = token.Match(body, position);

                if (!match.Success)
                {
                    reason = $"the character '{body[position]}' is not permitted: only variable names, literals, " +
                             "comparison and boolean operators and brackets can appear";

                    return false;
                }

                position += match.Length;

                if (match.Groups["ws"].Success)
                {
                    continue;
                }

                tokens++;

                if (match.Groups["op"].Success)
                {
                    var op = match.Groups["op"].Value;

                    if (op == "(")
                    {
                        if (previousWasVariable)
                        {
                            reason = "a method call is not permitted";

                            return false;
                        }

                        depth++;
                    }
                    else if (op == ")")
                    {
                        depth--;

                        if (depth < 0)
                        {
                            reason = "the brackets do not balance";

                            return false;
                        }
                    }

                    previousWasVariable = false;

                    continue;
                }

                if (match.Groups["id"].Success)
                {
                    var id = match.Groups["id"].Value;

                    if (wordOperators.Contains(id) || keywordLiterals.Contains(id))
                    {
                        previousWasVariable = false;

                        continue;
                    }

                    if (reserved.Contains(id))
                    {
                        reason = $"'{id}' gives access to the engine and is not permitted";

                        return false;
                    }

                    previousWasVariable = true;

                    continue;
                }

                previousWasVariable = false;
            }

            if (depth != 0 || tokens == 0)
            {
                reason = tokens == 0 ? "the expression is empty" : "the brackets do not balance";

                return false;
            }

            reason = string.Empty;

            return true;
        }
    }
}
