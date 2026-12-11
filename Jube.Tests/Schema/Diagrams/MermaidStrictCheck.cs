/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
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

namespace Jube.Test.Schema.Diagrams
{
    public static class MermaidStrictCheck
    {
        private static readonly TimeSpan limit = TimeSpan.FromSeconds(2);

        private static readonly Regex entity = new(
            "^    (?<id>[A-Za-z_][A-Za-z0-9_]*)(\\[\"(?<alias>[^\"]+)\"\\])?(?<open> \\{)?$",
            RegexOptions.Compiled, limit);

        private static readonly Regex attribute = new(
            "^        (?<type>[A-Za-z_][A-Za-z0-9_]*(\\([0-9]+\\))?) (?<name>[A-Za-z_][A-Za-z0-9_]*)" +
            "( (?<keys>(PK|FK|UK)(, (PK|FK|UK))*))?$",
            RegexOptions.Compiled, limit);

        private static readonly Regex link = new(
            "^    (?<left>[A-Za-z_][A-Za-z0-9_]*) (?<lm>\\|o|\\|\\||\\}o|\\}\\|)(?<line>--|\\.\\.)" +
            "(?<rm>o\\||\\|\\||o\\{|\\|\\{) (?<right>[A-Za-z_][A-Za-z0-9_]*) : \"(?<label>[^\"]+)\"$",
            RegexOptions.Compiled, limit);

        private static readonly Regex fenced = new("^(`{3,})mermaid\\n(?<body>.*?)\\n\\1$",
            RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.Singleline, limit);

        public static IReadOnlyList<string> Blocks(string content)
        {
            return [.. fenced.Matches(content).Select(m => m.Groups["body"].Value)];
        }

        public static IReadOnlyList<string> Problems(string diagram)
        {
            var problems = new List<string>();
            var lines = diagram.Split('\n');
            var declared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var referenced = new List<string>();
            var open = false;
            var links = 0;

            if (lines[0] != "erDiagram")
            {
                problems.Add("the first line is not erDiagram");
            }

            foreach (var line in lines.Skip(1))
            {
                if (open)
                {
                    if (line == "    }")
                    {
                        open = false;
                    }
                    else if (!attribute.IsMatch(line))
                    {
                        problems.Add($"bad attribute line [{line}]");
                    }

                    continue;
                }

                var e = entity.Match(line);

                if (e.Success)
                {
                    if (links > 0)
                    {
                        problems.Add($"entity [{line}] declared after a relationship");
                    }

                    if (!declared.Add(e.Groups["id"].Value))
                    {
                        problems.Add($"entity {e.Groups["id"].Value} declared twice");
                    }

                    open = e.Groups["open"].Success;

                    continue;
                }

                var l = link.Match(line);

                if (l.Success)
                {
                    links++;
                    referenced.Add(l.Groups["left"].Value);
                    referenced.Add(l.Groups["right"].Value);

                    continue;
                }

                problems.Add($"unrecognised line [{line}]");
            }

            if (open)
            {
                problems.Add("an entity block is not closed");
            }

            problems.AddRange(referenced.Where(r => !declared.Contains(r)).Distinct()
                .Select(r => $"relationship refers to undeclared entity {r}"));

            return problems;
        }
    }
}
