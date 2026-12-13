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
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Models;

namespace Jube.Service.Process
{
    public static partial class LlmPromptTemplate
    {
        public const string PromptVariable = "prompt";
        public const string ResponseFormatVariable = "responseFormat";
        public const string ResponseFieldsVariable = "responseFields";
        public const int MaximumTokens = 20;
        public const int MaximumValueCharacters = 2000;
        public const int MaximumPromptCharacters = 8000;

        [GeneratedRegex(@"\[@([A-Za-z][A-Za-z0-9_]{0,63})@\]", RegexOptions.CultureInvariant)]
        private static partial Regex WellFormed();

        private static readonly string[] reserved = [PromptVariable, ResponseFormatVariable, ResponseFieldsVariable];

        public static LlmPromptResolution Resolve(string template,
            IReadOnlyDictionary<string, ProcessVariable> inputs)
        {
            var tokens = Tokenisation.Tokenisation.ReturnTokens(template);
            var matches = WellFormed().Matches(template);

            if (tokens.Count != matches.Count
                || !tokens.SequenceEqual(matches.Select(m => m.Groups[1].Value), StringComparer.Ordinal))
            {
                return Refused(
                    "A token in the prompt is not written as [@name@], where the name is letters, digits and underscores.");
            }

            if (matches.Count > MaximumTokens)
            {
                return Refused($"The prompt has more than {MaximumTokens} tokens.");
            }

            var values = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var name in tokens.Distinct(StringComparer.Ordinal))
            {
                if (reserved.Contains(name, StringComparer.Ordinal) || !inputs.TryGetValue(name, out var variable))
                {
                    return Refused($"[@{name}@] does not name an input of this step.");
                }

                var value = variable.Raw ?? string.Empty;

                if (value.Length > MaximumValueCharacters)
                {
                    return Refused($"The value of [@{name}@] is longer than {MaximumValueCharacters} characters.");
                }

                values[name] = value;
            }

            var length = template.Length + matches.Sum(m => (long)values[m.Groups[1].Value].Length - m.Length);

            if (length > MaximumPromptCharacters)
            {
                return Refused(
                    $"The prompt is longer than {MaximumPromptCharacters} characters once its tokens are filled in.");
            }

            return new LlmPromptResolution(WellFormed().Replace(template, match => values[match.Groups[1].Value]),
                [.. values.Values.Where(v => v.Length > 0)], null);
        }

        private static LlmPromptResolution Refused(string reason)
        {
            return new LlmPromptResolution(string.Empty, [], reason);
        }
    }
}