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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.App.AgentHierarchy
{
    public static partial class AgentHierarchyMapBuilder
    {
        public const string MapFileName = "agent-hierarchy.json";
        private const string StraightThrough = "Straight through";
        private const string ConfirmationFlag = "confirmation";

        [GeneratedRegex(@"^## (?<name>.+?) \(`(?<slug>[a-z0-9-]+)`\)\s*$")]
        private static partial Regex DomainHeading();

        [GeneratedRegex(@"^#### (?<name>.+?)(?: \(`(?<slug>[a-z0-9-]+)`\))?\s*$")]
        private static partial Regex AgentHeading();

        [GeneratedRegex(@"^- \*\*(?<key>[^:*]+):\*\*\s*(?<value>.*)$")]
        private static partial Regex Field();

        [GeneratedRegex(@"^ {2,4}\* `(?<tool>[A-Za-z0-9_]+)`:\s*(?<text>.*)$")]
        private static partial Regex ToolBullet();

        [GeneratedRegex(
            @"^\|\s*`(?<tool>[A-Za-z0-9_]+)`\s*\|\s*(?<kind>\w+)\s*\|\s*`(?<slug>[a-z0-9-]+|—)`\s*\|\s*(?<access>.+?)\s*\|\s*$")]
        private static partial Regex InventoryRow();

        [GeneratedRegex(@"^Level (?<level>\d), child of (?<parent>.+)$")]
        private static partial Regex Placement();

        [GeneratedRegex(@"\s*_\(\s*permissions\s+from.*$", RegexOptions.Singleline)]
        private static partial Regex PermissionNote();

        [GeneratedRegex(@"\s*\*\*(?:Write|Delete)[^*]*\*\*", RegexOptions.Singleline)]
        private static partial Regex WriteNote();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();

        [GeneratedRegex(@"\s*\(.*$")]
        private static partial Regex ParentNote();

        public const string FactsFileName = "facts.json";

        public static string FactsPathOf(string repositoryRoot)
        {
            return Path.Combine(repositoryRoot, "docs", FactsFileName);
        }

        public static string BuildFacts(string map, string repositoryRoot)
        {
            var parsed = JObject.Parse(map);
            var shape = (JObject)parsed["shape"];
            var operations = ((JObject)parsed["tools"]["ops"]).Properties().Select(p => (JArray)p.Value).ToList();

            var straight = parsed["tree"].SelectMany(domain => domain["g"]).Where(group => group.Count() > 2)
                .Sum(group => group[1].Count());

            var facts = new JObject
            {
                ["source"] = "Written by the build of Jube.App; never edited by hand.",
                ["agents"] = new JObject
                {
                    ["domains"] = shape["domains"],
                    ["supervisors"] = shape["supervisors"],
                    ["leafAgents"] = shape["leafAgents"],
                    ["leavesStraightToDomain"] = straight,
                    ["toolsAssigned"] = shape["toolsAssigned"],
                    ["operations"] = shape["operations"],
                    ["read"] = Kind("R"),
                    ["write"] = Kind("W"),
                    ["delete"] = Kind("D"),
                    ["landlordOnly"] = operations.Count(o =>
                        o[1].Value<string>().Contains("landlord", StringComparison.Ordinal))
                }
            };

            Add(facts, "docs", ("words", RepositoryCounts.DocumentationWords(repositoryRoot)),
                ("chunks", RepositoryCounts.SearchChunks(repositoryRoot)));

            return facts.ToString(Formatting.Indented) + "\n";

            static void Add(JObject target, string name, params (string Key, int? Value)[] figures)
            {
                var present = figures.Where(f => f.Value.HasValue).ToList();

                if (present.Count == 0)
                {
                    return;
                }

                target[name] = new JObject(present.Select(f => new JProperty(f.Key, f.Value!.Value)));
            }

            int Kind(string kind) => operations.Count(o => o[0].Value<string>() == kind);
        }

        public static string DirectoryOf(string repositoryRoot)
        {
            return Path.Combine(repositoryRoot, "docs", "AskJooby", "AgentHierarchy");
        }

        public static string Build(string repositoryRoot)
        {
            var directory = DirectoryOf(repositoryRoot);
            var inventory = ReadInventory(Path.Combine(directory, "tool-inventory.md"));
            var blocks = ReadBlocks(Path.Combine(directory, "index.md")).Where(b => b.Domain != null).ToList();

            var domains = new List<AgentHierarchyDomain>();
            var groups = new Dictionary<(string Domain, string Name), AgentHierarchyGroup>();
            var operations = new JObject();
            var leafTools = new JObject();
            var supervisors = 0;
            var assigned = 0;

            foreach (var block in blocks)
            {
                var placement = Placement().Match(Squash(block.Fields.GetValueOrDefault("Hierarchy Placement", "")));

                if (!placement.Success)
                {
                    throw new InvalidDataException($"{block.Name}: no hierarchy placement that can be read.");
                }

                block.Level = int.Parse(placement.Groups["level"].Value);
                block.Parent = ParentNote().Replace(placement.Groups["parent"].Value, string.Empty);
                block.Persona = Squash(block.Fields.GetValueOrDefault("Semantic Persona", ""));

                if (block.Level == 2)
                {
                    domains.Add(new AgentHierarchyDomain(block.Name, block.Persona));
                }
            }

            var byDomain = domains.ToDictionary(d => d.Name, StringComparer.Ordinal);

            foreach (var block in blocks.Where(b => b.Level > 2 && b.Slug == null))
            {
                var name = block.Name.EndsWith(" Supervisor", StringComparison.Ordinal)
                    ? block.Name[..^" Supervisor".Length]
                    : block.Name;

                var group = new AgentHierarchyGroup(name, false);

                byDomain[block.Domain].Groups.Add(group);
                groups[(block.Domain, block.Name)] = group;
                supervisors++;
            }

            foreach (var block in blocks.Where(b => b.Level > 2 && b.Slug != null))
            {
                if (block.Tools.Count == 0)
                {
                    throw new InvalidDataException($"{block.Name}: a leaf agent with no tools.");
                }

                if (leafTools[block.Name] != null)
                {
                    throw new InvalidDataException(
                        $"{block.Name}: two leaf agents share this name, and the map is keyed by it.");
                }

                var names = new JArray();
                var writes = 0;

                foreach (var (tool, text) in block.Tools)
                {
                    var flagged = text.Contains(ConfirmationFlag, StringComparison.Ordinal);
                    var description = Squash(WriteNote().Replace(PermissionNote().Replace(Squash(text), string.Empty),
                        string.Empty));

                    var (kind, access) = inventory.TryGetValue(tool, out var row)
                        ? row
                        : (flagged ? "W" : "R", string.Empty);

                    operations[tool] = new JArray(kind, access, description);
                    names.Add(tool);
                    writes += flagged ? 1 : 0;
                }

                assigned += names.Count;
                leafTools[block.Name] = names;

                var leaf = new JArray(block.Name, block.Persona, names.Count, writes);

                if (block.Level == 3)
                {
                    if (!groups.TryGetValue((block.Domain, StraightThrough), out var straight))
                    {
                        straight = new AgentHierarchyGroup(StraightThrough, true);
                        groups[(block.Domain, StraightThrough)] = straight;
                        byDomain[block.Domain].Groups.Add(straight);
                    }

                    straight.Leaves.Add(leaf);
                }
                else if (groups.TryGetValue((block.Domain, block.Parent), out var group))
                {
                    group.Leaves.Add(leaf);
                }
                else
                {
                    throw new InvalidDataException(
                        $"{block.Name}: its supervisor \"{block.Parent}\" is not in the {block.Domain} domain.");
                }
            }

            var map = new JObject
            {
                ["source"] = new JArray("docs/AskJooby/AgentHierarchy/index.md",
                    "docs/AskJooby/AgentHierarchy/tool-inventory.md"),
                ["shape"] = new JObject
                {
                    ["domains"] = domains.Count,
                    ["supervisors"] = supervisors,
                    ["leafAgents"] = leafTools.Count,
                    ["toolsAssigned"] = assigned,
                    ["operations"] = operations.Count
                },
                ["tree"] = new JArray(domains.Select(d => new JObject
                {
                    ["n"] = d.Name,
                    ["d"] = d.Persona,
                    ["g"] = new JArray(d.Groups.OrderBy(g => g.Straight).Select(g => g.Straight
                        ? new JArray(g.Name, new JArray(g.Leaves), 1)
                        : new JArray(g.Name, new JArray(g.Leaves))))
                })),
                ["tools"] = new JObject { ["ops"] = operations, ["leaf"] = leafTools }
            };

            return map.ToString(Formatting.None) + "\n";
        }

        private static string Squash(string text)
        {
            return Whitespace().Replace(text, " ").Trim();
        }

        private static Dictionary<string, (string Kind, string Access)> ReadInventory(string path)
        {
            var rows = new Dictionary<string, (string Kind, string Access)>(StringComparer.Ordinal);

            foreach (var line in File.ReadLines(path))
            {
                var row = InventoryRow().Match(line);

                if (row.Success)
                {
                    rows[row.Groups["tool"].Value] =
                        (row.Groups["kind"].Value[..1], Squash(row.Groups["access"].Value));
                }
            }

            return rows;
        }

        private static List<AgentHierarchyBlock> ReadBlocks(string path)
        {
            var blocks = new List<AgentHierarchyBlock>();
            string domain = null;
            AgentHierarchyBlock block = null;
            string key = null;
            var inTool = false;

            foreach (var line in File.ReadLines(path))
            {
                var domainHeading = DomainHeading().Match(line);

                if (domainHeading.Success)
                {
                    domain = domainHeading.Groups["name"].Value;
                    block = null;

                    continue;
                }

                if (line.StartsWith("## ", StringComparison.Ordinal) ||
                    line.StartsWith("### ", StringComparison.Ordinal))
                {
                    block = null;

                    continue;
                }

                var heading = AgentHeading().Match(line);

                if (heading.Success)
                {
                    block = new AgentHierarchyBlock(domain, heading.Groups["name"].Value,
                        heading.Groups["slug"].Success ? heading.Groups["slug"].Value : null);

                    blocks.Add(block);
                    key = null;
                    inTool = false;

                    continue;
                }

                if (block == null)
                {
                    continue;
                }

                var field = Field().Match(line);

                if (field.Success)
                {
                    key = field.Groups["key"].Value.Trim();
                    block.Fields[key] = field.Groups["value"].Value;
                    inTool = false;

                    continue;
                }

                var bullet = ToolBullet().Match(line);

                if (bullet.Success)
                {
                    block.Tools.Add((bullet.Groups["tool"].Value, bullet.Groups["text"].Value));
                    inTool = true;

                    continue;
                }

                if (line.StartsWith("---", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (inTool)
                {
                    var last = block.Tools[^1];

                    block.Tools[^1] = (last.Tool, last.Text + " " + line.Trim());
                }
                else if (key != null)
                {
                    block.Fields[key] += " " + line.Trim();
                }
            }

            return blocks;
        }
    }
}