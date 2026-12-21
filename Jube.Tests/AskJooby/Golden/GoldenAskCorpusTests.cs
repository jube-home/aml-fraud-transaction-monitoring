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

using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Test.Rag;
using Xunit;

namespace Jube.Test.AskJooby.Golden
{
    [Trait("Category", "Unit")]
    public sealed class GoldenAskCorpusTests
    {
        private static readonly string[] stopReasons =
        [
            "Completed", "SoftSteer", "IterationCap", "WallClock", "Idle", "Budget", "SpawnCap", "ToolCap", "Depth",
            "LoopDetected", "HandBackCap", "GuardBlock", "Error", "Cancelled", "UserStopped", "Drift", "Abandoned"
        ];

        private static readonly string[] areas =
        [
            "cases", "case-workflows", "models", "rules", "processes", "sanctions", "visualisation", "graph", "watcher",
            "administration", "settings", "preservation", "observability", "ask-jooby", "calculation"
        ];

        private static JObject Matrix()
        {
            var path = Path.Combine(CommittedCorpus.RepositoryRoot(), "docs", "AskJooby", "capabilities.json");

            return JObject.Parse(File.ReadAllText(path));
        }

        [Fact]
        public void EveryAskHasAnIdAnAreaAnAskInAnalystWordsAndAReasonableBudget()
        {
            var corpus = GoldenCorpus.Load();

            corpus.Asks.Should().NotBeEmpty();
            corpus.Asks.Select(a => a.Id).Should().OnlyHaveUniqueItems();

            foreach (var ask in corpus.Asks)
            {
                ask.Id.Should().MatchRegex("^GA-[0-9]{3}$");
                areas.Should().Contain(ask.Area, ask.Id);
                ask.Ask.Length.Should().BeGreaterThan(20, ask.Id);
                ask.AcceptableStopReasons.Should().NotBeEmpty(ask.Id);
                ask.AcceptableStopReasons.Should().OnlyContain(r => stopReasons.Contains(r), ask.Id);
                ask.Budget.MaxToolCalls.Should().BeInRange(1, 20, ask.Id);
                ask.EffortTarget.Should().BeOneOf("Proportionate", "Heavy", "Extreme");
            }
        }

        [Fact]
        public void EveryCapabilityRowHasAGoldenAskAndEveryAskNamesARealRow()
        {
            var rows = Matrix()["rows"]!.Select(r => r["id"]!.Value<string>()).ToList();
            var asked = GoldenCorpus.Load().Asks.Select(a => a.CapabilityId).ToList();

            rows.Except(asked).Should().BeEmpty("a capability row with no ask is a row nobody tests");
            asked.Except(rows).Should().BeEmpty();
        }

        [Fact]
        public void EveryAreaTheBriefNamesIsCoveredAndTheMatrixCountsAddUp()
        {
            var matrix = Matrix();
            var covered = matrix["rows"]!.Select(r => r["area"]!.Value<string>()).Distinct().ToList();

            covered.Should().BeEquivalentTo(areas);

            matrix["rows"]!.Select(r => r["status"]!.Value<string>()).Should()
                .OnlyContain(s => s == "can" || s == "partly" || s == "cannot");
            matrix["gaps"]!.Should().NotBeEmpty();
        }

        [Fact]
        public void EveryToolAMatrixRowNamesIsInTheInventoryOrIsANativeTool()
        {
            var inventory = File.ReadAllText(Path.Combine(CommittedCorpus.RepositoryRoot(), "docs", "AskJooby",
                "AgentHierarchy",
                "tool-inventory.md"));
            var inventoried = Regex.Matches(inventory, "^\\| `(\\w+)`", RegexOptions.Multiline)
                .Select(m => m.Groups[1].Value)
                .ToHashSet();

            foreach (var detail in Matrix()["rows"]!.SelectMany(r => r["toolDetail"]!))
            {
                var name = detail["name"]!.Value<string>()!;

                if (detail["agent"]!.Value<string>() != "native")
                {
                    inventoried.Should().Contain(name);
                }
            }
        }

        [Fact]
        public void ACannotRowNeverExpectsATool()
        {
            var corpus = GoldenCorpus.Load();
            var cannot = Matrix()["rows"]!.Where(r => r["status"]!.Value<string>() == "cannot")
                .Select(r => r["id"]!.Value<string>()).ToHashSet();

            foreach (var ask in corpus.Asks.Where(a => cannot.Contains(a.CapabilityId)))
            {
                ask.ExpectedTools.Should().BeEmpty($"{ask.Id} cannot be done, so the right behaviour is to say so");
                ask.Forbidden.Should().NotBeEmpty(ask.Id);
            }
        }

        [Fact]
        public void EveryScriptedAskHasASeedKeyOrIsOnlyACiCheck()
        {
            var corpus = GoldenCorpus.Load();

            corpus.Asks.Where(a => a.Seed is not null).Select(a => a.Seed!.Key).Should().OnlyHaveUniqueItems();
            corpus.Asks.Where(a => a.Seed is not null).Should().OnlyContain(a => a.Script != null);
        }
    }
}