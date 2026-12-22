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

namespace Jube.AskJooby.Reasoning
{
    public static partial class ProviderMarkup
    {
        private const int MaximumAnchorLength = 19;

        private static readonly string[] anchors =
        [
            "<\uFF5C",
            "<tool_call>",
            "[TOOL_CALLS]",
            "<|tool_call|>",
            "<function=",
            "<|tool_call_start|>",
            "```tool_code",
            "<|channel|>"
        ];

        private const string NamePattern = "(?<name>[A-Za-z_][A-Za-z0-9_]*)";

        [GeneratedRegex("invoke\\s+name\\s*=\\s*\"(?<name>[A-Za-z_][A-Za-z0-9_]*)\"", RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameInvokeAttribute();

        [GeneratedRegex("\uFF5Ctool\u2581sep\uFF5C>\\s*" + NamePattern, RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameSeparatorMarker();

        [GeneratedRegex("<tool_call>[\\s\\S]{0,400}?\"name\"\\s*:\\s*\"" + NamePattern + "\"",
            RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameToolCallTag();

        [GeneratedRegex("\\[TOOL_CALLS\\][\\s\\S]{0,400}?\"name\"\\s*:\\s*\"" + NamePattern + "\"",
            RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameToolCallsMarker();

        [GeneratedRegex("<\\|tool_call\\|>[\\s\\S]{0,400}?\"name\"\\s*:\\s*\"" + NamePattern + "\"",
            RegexOptions.CultureInvariant)]
        private static partial Regex ToolNamePipedToolCallTag();

        [GeneratedRegex("<function=" + NamePattern + ">", RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameFunctionTag();

        [GeneratedRegex(@"<\|tool_call_start\|>\s*\[?\s*" + NamePattern + @"\s*\(", RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameToolCallStartMarker();

        [GeneratedRegex(@"```tool_code\s*(?:print\(\s*)?(?:[A-Za-z_][A-Za-z0-9_]*\.)?" + NamePattern + @"\s*\(",
            RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameToolCodeFence();

        [GeneratedRegex("to=functions\\." + NamePattern, RegexOptions.CultureInvariant)]
        private static partial Regex ToolNameFunctionsTarget();

        [GeneratedRegex("(?<word>[A-Za-z]+)[ \t]*$", RegexOptions.CultureInvariant)]
        private static partial Regex TrailingWord();

        private static readonly Regex[] toolNamePatterns =
        [
            ToolNameInvokeAttribute(),
            ToolNameSeparatorMarker(),
            ToolNameToolCallTag(),
            ToolNameToolCallsMarker(),
            ToolNamePipedToolCallTag(),
            ToolNameFunctionTag(),
            ToolNameToolCallStartMarker(),
            ToolNameToolCodeFence(),
            ToolNameFunctionsTarget()
        ];

        private static readonly HashSet<string> danglingTrailingWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "for", "to", "of", "in", "on", "at", "by", "as", "with", "and", "or",
            "but", "nor", "is", "are", "was", "were", "that", "this", "which", "who", "whom",
            "whose", "when", "where", "while", "if", "because", "so", "from", "than", "then",
            "into", "onto", "about", "its", "their", "his", "her", "your", "my", "our", "not", "no"
        };

        public static bool LooksTruncated(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var match = TrailingWord().Match(value.TrimEnd());

            return match.Success && danglingTrailingWords.Contains(match.Groups["word"].Value);
        }

        public static bool Contains(string? value)
        {
            return value is not null && EarliestAnchor(value) >= 0;
        }

        public static string Strip(string? value)
        {
            if (value is null)
            {
                return string.Empty;
            }

            var at = EarliestAnchor(value);

            return at < 0 ? value : value[..at].TrimEnd();
        }

        public static string? IntendedToolName(string? value)
        {
            if (value is null)
            {
                return null;
            }

            return toolNamePatterns
                .Select(pattern => pattern.Match(value))
                .Where(match => match.Success)
                .Select(match => match.Groups["name"].Value)
                .FirstOrDefault();
        }

        public static bool ContainsFabricatedCall(string? value, IEnumerable<string>? toolNames)
        {
            return FindFabricated(value, toolNames).Index >= 0;
        }

        public static string? FabricatedToolName(string? value, IEnumerable<string>? toolNames)
        {
            return FindFabricated(value, toolNames).Name;
        }

        public static int FabricationIndex(string? value, IEnumerable<string>? toolNames)
        {
            if (value is null)
            {
                return -1;
            }

            var anchor = EarliestAnchor(value);
            var element = FindFabricated(value, toolNames).Index;

            if (anchor < 0)
            {
                return element;
            }

            return element < 0 ? anchor : Math.Min(anchor, element);
        }

        public static int SafePrefixLength(string value, IEnumerable<string>? toolNames)
        {
            var anchored = HeldAnchorIndex(value);

            if (toolNames is null)
            {
                return anchored >= 0 ? anchored : value.Length;
            }

            var names = toolNames as IReadOnlyCollection<string> ?? [.. toolNames];

            for (var at = value.IndexOf('<'); at >= 0; at = value.IndexOf('<', at + 1))
            {
                if (anchored >= 0 && anchored < at)
                {
                    return anchored;
                }

                if (OpensToolTag(value, at, names))
                {
                    return at;
                }
            }

            return anchored >= 0 ? anchored : value.Length;
        }

        private static bool OpensToolTag(string value, int at, IReadOnlyCollection<string> names)
        {
            return names
                .Where(name => !string.IsNullOrEmpty(name))
                .Select(name => "<" + name + ">")
                .Any(open => string.CompareOrdinal(value, at, open, 0, Math.Min(open.Length, value.Length - at)) == 0);
        }

        private static bool HoldsAnchorPrefix(string value, int at)
        {
            var comparable = value.Length - at;

            return anchors.Any(anchor =>
                comparable < anchor.Length && string.CompareOrdinal(value, at, anchor, 0, comparable) == 0);
        }

        private static int EarliestAnchor(string value)
        {
            var earliest = -1;

            foreach (var anchor in anchors)
            {
                var at = value.IndexOf(anchor, StringComparison.Ordinal);

                if (at >= 0 && (earliest < 0 || at < earliest))
                {
                    earliest = at;
                }
            }

            return earliest;
        }

        private static int HeldAnchorIndex(string value)
        {
            var earliest = EarliestAnchor(value);

            for (var at = Math.Max(0, value.Length - MaximumAnchorLength + 1); at < value.Length; at++)
            {
                if (earliest >= 0 && at >= earliest)
                {
                    break;
                }

                if (HoldsAnchorPrefix(value, at))
                {
                    return at;
                }
            }

            return earliest;
        }

        private static (int Index, string? Name) FindFabricated(string? value, IEnumerable<string>? toolNames)
        {
            if (value is null || toolNames is null)
            {
                return (-1, null);
            }

            var index = -1;
            string? name = null;

            var candidates = toolNames as IReadOnlyCollection<string> ?? [.. toolNames];

            foreach (var candidate in candidates)
            {
                if (string.IsNullOrEmpty(candidate))
                {
                    continue;
                }

                var open = "<" + candidate + ">";
                var at = value.IndexOf(open, StringComparison.Ordinal);

                if (at < 0 || value.IndexOf("</" + candidate + ">", at + open.Length,
                        StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                if (index >= 0 && at >= index)
                {
                    continue;
                }

                index = at;
                name = candidate;
            }

            return (index, name);
        }
    }
}