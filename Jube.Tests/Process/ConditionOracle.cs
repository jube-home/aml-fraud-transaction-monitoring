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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jube.Test.Process
{
    public static class ConditionOracle
    {
        private static readonly Regex token = new(
            @"\G(?: |(?<open>\()|(?<close>\))|(?<text>'[\p{L}\p{Nd} _.:/@+,\-]{0,200}')(?![^ ()])"
            + @"|(?<number>-?[0-9]{1,15}(\.[0-9]{1,6})?)(?![^ ()])|(?<word>[A-Za-z_][A-Za-z0-9_]{0,63})(?![^ ()]))",
            RegexOptions.Compiled, TimeSpan.FromSeconds(2));

        private static readonly string[] comparators = ["eq", "ne", "lt", "le", "gt", "ge"];
        private static readonly string[] never = ["and", "or", "not", "empty", "div", "mod", "instanceof"];

        private static readonly string[] reserved =
        [
            "execution", "task", "authenticatedUserId", "processInstance", "processEngine", "runtimeService",
            "taskService", "repositoryService", "historyService", "managementService", "identityService",
            "formService", "caseService", "decisionService", "T", "new", "class", "instanceof", "java", "javax",
            "org", "com", "this", "script", "env", "System"
        ];

        private static readonly string[] platform =
            ["jubeInitiator", "jubeRunAs", "jubeDefinitionVersion", "jubeProcessInstance"];

        public static bool Accepts(string input)
        {
            var text = input.Trim(' ', '\t', '\r', '\n');

            if (text.Length is 0 or > 500)
            {
                return false;
            }

            var tokens = new List<(string Kind, string Value)>();

            for (var at = 0; at < text.Length;)
            {
                var match = token.Match(text, at);

                if (!match.Success)
                {
                    return false;
                }

                at += match.Length;

                tokens.AddRange(new[] { "open", "close", "text", "number", "word" }
                    .Where(kind => match.Groups[kind].Success)
                    .Select(kind => (kind, match.Groups[kind].Value)));
            }

            return tokens.Count is > 0 and <= 60 && Sequence(tokens) && !BareValue(tokens);
        }

        private static bool BareValue(List<(string Kind, string Value)> tokens)
        {
            var inner = tokens.Where(t => t.Kind is not ("open" or "close")).ToList();

            return inner.Count == 1 && (inner[0].Kind is "text" or "number" || inner[0].Value == "null");
        }

        private static bool Variable(string name)
        {
            return !reserved.Contains(name, StringComparer.OrdinalIgnoreCase)
                   && (!name.StartsWith("jube", StringComparison.OrdinalIgnoreCase) || platform.Contains(name));
        }

        private static bool Leaf((string Kind, string Value) candidate)
        {
            return candidate.Kind switch
            {
                "text" or "number" => true,
                "word" => candidate.Value is "true" or "false" or "null"
                          || (!comparators.Contains(candidate.Value) && !never.Contains(candidate.Value)
                                                                     && Variable(candidate.Value)),
                _ => false
            };
        }

        private static bool Sequence(List<(string Kind, string Value)> tokens)
        {
            var state = ConditionOracleState.Unary;
            var brackets = new Stack<bool>();

            for (var i = 0; i < tokens.Count; i++)
            {
                var current = tokens[i];
                var word = current.Kind == "word" ? current.Value : null;

                switch (state)
                {
                    case ConditionOracleState.Unary or ConditionOracleState.Right when current.Kind == "open":
                        brackets.Push(state == ConditionOracleState.Right);

                        if (brackets.Count > 8)
                        {
                            return false;
                        }

                        state = ConditionOracleState.Unary;

                        break;
                    case ConditionOracleState.Unary when word == "not":
                        state = ConditionOracleState.Unary;

                        break;
                    case ConditionOracleState.Unary when word == "empty":
                        if (++i >= tokens.Count || tokens[i].Kind != "word" || !Leaf(tokens[i])
                            || tokens[i].Value is "true" or "false" or "null")
                        {
                            return false;
                        }

                        state = ConditionOracleState.Done;

                        break;
                    case ConditionOracleState.Unary or ConditionOracleState.Right when Leaf(current):
                        state = state == ConditionOracleState.Unary
                            ? ConditionOracleState.Left
                            : ConditionOracleState.Done;

                        break;
                    case ConditionOracleState.Left when word is not null && comparators.Contains(word):
                        state = ConditionOracleState.Right;

                        break;
                    case ConditionOracleState.Left or ConditionOracleState.Done when word is "and" or "or":
                        state = ConditionOracleState.Unary;

                        break;
                    case ConditionOracleState.Left or ConditionOracleState.Done
                        when current.Kind == "close" && brackets.Count > 0:
                        state = brackets.Pop() ? ConditionOracleState.Done : ConditionOracleState.Left;

                        break;
                    default:
                        return false;
                }
            }

            return brackets.Count == 0 && state is ConditionOracleState.Left or ConditionOracleState.Done;
        }
    }
}