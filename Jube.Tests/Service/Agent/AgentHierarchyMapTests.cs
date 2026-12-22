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
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.App.AgentHierarchy;
using Jube.Test.Security.PenTest;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Agent
{
    [Trait("Category", "Unit")]
    public sealed class AgentHierarchyMapTests
    {
        private const string Regenerate =
            "build Jube.App, or run it with --agent-hierarchy-map, and commit the result";

        private static string MapPath => Path.Combine(AgentDocuments.Directory, "agent-hierarchy.json");

        private static JObject Map()
        {
            return JObject.Parse(File.ReadAllText(MapPath));
        }

        [Fact]
        public void TheMapIsPresentBesideTheHierarchyItIsWrittenFrom()
        {
            File.Exists(MapPath).Should().BeTrue($"{MapPath} is missing: {Regenerate}");
        }

        [Fact]
        public void TheMapIsWhatTheBuildWouldWriteFromTheHierarchyToday()
        {
            var built = AgentHierarchyMapBuilder.Build(PenTestPaths.RepositoryRoot);

            (File.ReadAllText(MapPath) == built).Should().BeTrue(
                $"agent-hierarchy.json is not what index.md and tool-inventory.md describe: {Regenerate}");
        }

        [Fact]
        public void TheFactsFileIsWhatTheBuildWouldWriteFromTheMapToday()
        {
            var path = AgentHierarchyMapBuilder.FactsPathOf(PenTestPaths.RepositoryRoot);

            File.Exists(path).Should().BeTrue($"{path} is missing: {Regenerate}");

            (File.ReadAllText(path) == AgentHierarchyMapBuilder.BuildFacts(File.ReadAllText(MapPath), PenTestPaths.RepositoryRoot)).Should().BeTrue(
                $"docs/facts.json no longer agrees with agent-hierarchy.json: {Regenerate}");
        }

        [Fact]
        public void TheMapNamesExactlyTheLeafAgentsOfTheHierarchy()
        {
            var mapped = Map()["tree"]!.SelectMany(domain => domain["g"]!).SelectMany(group => group[1]!)
                .Select(leaf => leaf[0]!.Value<string>()!).OrderBy(n => n, StringComparer.Ordinal).ToList();

            var documented = AgentDocuments.Agents.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();

            mapped.Should().Equal(documented,
                $"agent-hierarchy.json no longer agrees with docs/AskJooby/AgentHierarchy/index.md: {Regenerate}");
        }

        [Fact]
        public void EveryLeafAgentInTheMapHoldsTheToolsTheHierarchyGivesIt()
        {
            var leaves = (JObject)Map()["tools"]!["leaf"]!;

            var drifted = AgentDocuments.Agents
                .Where(a => leaves[a.Name] == null ||
                            !leaves[a.Name]!.Select(t => t.Value<string>()).SequenceEqual(a.Tools.Select(t => t.Name)))
                .Select(a => a.Slug).OrderBy(n => n, StringComparer.Ordinal).ToList();

            drifted.Should().BeEmpty(
                $"these agents hold different tools in agent-hierarchy.json and in index.md, so {Regenerate}: "
                + string.Join(", ", drifted));
        }

        [Fact]
        public void EveryToolInTheMapCarriesItsKindAndADescription()
        {
            var operations = (JObject)Map()["tools"]!["ops"]!;
            string[] kinds = ["R", "W", "D"];

            var assigned = AgentDocuments.Agents.SelectMany(a => a.Tools).Select(t => t.Name).Distinct().ToList();

            var wrong = assigned.Where(name => operations[name] == null
                                               || !kinds.Contains(operations[name]![0]!.Value<string>())
                                               || string.IsNullOrWhiteSpace(operations[name]![2]!.Value<string>()))
                .OrderBy(n => n, StringComparer.Ordinal).ToList();

            wrong.Should().BeEmpty(
                $"these tools are missing from agent-hierarchy.json, or have no kind or description there, so "
                + $"{Regenerate}: " + string.Join(", ", wrong));
        }

        [Fact]
        public void TheShapeTheMapReportsIsTheShapeOfTheHierarchy()
        {
            var shape = Map()["shape"]!;

            shape["leafAgents"]!.Value<int>().Should().Be(AgentDocuments.Agents.Count, Regenerate);
            shape["toolsAssigned"]!.Value<int>().Should().Be(AgentDocuments.Agents.Sum(a => a.Tools.Count), Regenerate);
        }
    }
}