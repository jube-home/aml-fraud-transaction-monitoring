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

namespace Jube.Process.Guard
{
    public static class ExpressionVocabulary
    {
        public const int MaximumConditionCharacters = 500;
        public const int MaximumTokens = 60;
        public const int MaximumBracketDepth = 8;
        public const int MaximumNameCharacters = 64;
        public const int MaximumTextCharacters = 200;
        public const int MaximumIntegerDigits = 15;
        public const int MaximumFractionDigits = 6;
        public const string TextCharacters = " _.:/@+,-";

        public static readonly IReadOnlySet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "and", "or", "not", "empty", "eq", "ne", "lt", "le", "gt", "ge", "true", "false", "null", "div", "mod",
            "instanceof"
        };

        private static readonly HashSet<string> reserved = new(StringComparer.OrdinalIgnoreCase)
        {
            "execution", "task", "authenticatedUserId", "processInstance", "processEngine", "runtimeService",
            "taskService", "repositoryService", "historyService", "managementService", "identityService",
            "formService", "caseService", "decisionService", "T", "new", "class", "instanceof", "java", "javax",
            "org", "com", "this", "script", "env", "System"
        };

        public static bool IsName(string value)
        {
            return value.Length is > 0 and <= MaximumNameCharacters
                   && (char.IsAsciiLetter(value[0]) || value[0] == '_')
                   && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
        }

        public static bool IsReserved(string name)
        {
            return reserved.Contains(name)
                   || (name.StartsWith("jube", StringComparison.OrdinalIgnoreCase)
                       && !ProcessPlatformVariables.Names.Contains(name));
        }

        public static bool IsVariable(string name)
        {
            return IsName(name) && !Keywords.Contains(name) && !IsReserved(name);
        }

        public static bool IsTextCharacter(char value)
        {
            return char.IsLetter(value) || char.IsDigit(value) || TextCharacters.Contains(value);
        }

        public static bool IsNumber(string value)
        {
            var body = value.StartsWith('-') ? value[1..] : value;
            var point = body.IndexOf('.');
            var whole = point < 0 ? body : body[..point];
            var fraction = point < 0 ? null : body[(point + 1)..];

            return whole.Length is > 0 and <= MaximumIntegerDigits && whole.All(char.IsAsciiDigit)
                                                                   && (fraction is null ||
                                                                       (fraction.Length is > 0
                                                                            and <= MaximumFractionDigits
                                                                        && fraction.All(char.IsAsciiDigit)));
        }
    }
}