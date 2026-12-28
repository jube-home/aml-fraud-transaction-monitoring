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
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Library;
using Jube.Service.Process.Library.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Process.Tools.Models;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed partial class ProcessScenarioTests
    {
        private static readonly ProcessDefinitionGuard guard = new(tools: ProcessToolRegistry.Default);

        private static readonly XNamespace bpmn = "http://www.omg.org/spec/BPMN/20100524/MODEL";

        private static readonly string[] basePrcCases =
            ["PRC-CLOSE-1", "PRC-CLOSE-2", "PRC-CLOSE-3", "PRC-CLOSE-4", "PRC-REOPEN-1", "PRC-REOPEN-2"];

        public static IEnumerable<object[]> ScenarioDefinitions()
        {
            return ProcessScenarioLibrary.Definitions.Select(d => new object[] { d.Key });
        }

        public static IEnumerable<object[]> Scenarios()
        {
            return ProcessScenarioCatalogue.All.Select(s => new object[] { s.Slug });
        }

        private static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Join(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
        }

        private static string ScenarioDirectory =>
            Path.Join(Root(), "docs", "Configuration", "Models", "Processes", "Scenarios");

        private static string PagePath(string slug)
        {
            return Path.Join(ScenarioDirectory, slug, "index.md");
        }

        private static string Page(string slug)
        {
            return File.ReadAllText(PagePath(slug)).Replace("\r\n", "\n");
        }

        private static ProcessLibraryDefinition Definition(string key)
        {
            return ProcessLibrary.Definitions.Single(d => d.Key == key);
        }

        private static HashSet<string> LocaleValues()
        {
            var json = JObject.Parse(File.ReadAllText(Path.Join(Root(), "Jube.App", "Vue", "src", "locales",
                "en.json")));

            var values = json.DescendantsAndSelf().OfType<JValue>().Where(v => v.Type == JTokenType.String)
                .Select(v => (string)v!).ToHashSet(StringComparer.Ordinal);

            foreach (var label in typeof(Dto.Forms.FormChildAttribute).Assembly.GetTypes()
                         .SelectMany(t => t.GetCustomAttributes(typeof(Dto.Forms.FormChildAttribute), false))
                         .Cast<Dto.Forms.FormChildAttribute>().Select(a => a.Label)
                         .Where(l => !string.IsNullOrEmpty(l)))
            {
                values.Add(label);
            }

            return values;
        }

        [Fact]
        public void ThereAreBetweenFifteenAndTwentyFiveScenarioProcessesAndEveryOneIsInTheLibraryList()
        {
            ProcessScenarioLibrary.Definitions.Count.Should().BeInRange(15, 25);
            ProcessScenarioLibrary.Definitions.Select(d => d.Key).Should().OnlyHaveUniqueItems();
            ProcessScenarioLibrary.Definitions.Select(d => d.Key).Should()
                .BeSubsetOf(ProcessLibrary.Definitions.Select(d => d.Key));
            ProcessScenarioLibrary.Definitions.Select(d => d.Key).Should()
                .BeEquivalentTo(ProcessScenarioCatalogue.LibraryKeys);
            ProcessScenarioLibrary.Definitions.Should().OnlyContain(d => KebabKeyRegex().IsMatch(d.Key));
            ProcessScenarioLibrary.Definitions.Should()
                .OnlyContain(d => d.Name.Length > 8 && d.Description.Length > 40);
            ProcessScenarioLibrary.Definitions.Should()
                .OnlyContain(d => d.RunAsUser == ProcessLibraryInstaller.Installer);
        }

        [Theory]
        [MemberData(nameof(ScenarioDefinitions))]
        public void EveryScenarioLibraryDiagramPassesTheGuardWithNoFindingsAndNoWarnings(string key)
        {
            var library = Definition(key);

            var result = guard.Inspect(new ProcessDefinitionSubmission(1, library.Kind, library.Name,
                Encoding.UTF8.GetBytes(library.Xml)));

            result.Findings.Should().BeEmpty(key + ": "
                                                 + string.Join("; ",
                                                     result.Findings.Select(f => f.Code + " " + f.Message)));
            result.IsAccepted.Should().BeTrue(key);

            var documentation = XDocument.Parse(library.Xml).Descendants(bpmn + "process").Single()
                .Element(bpmn + "documentation")?.Value ?? string.Empty;

            documentation.Should().Contain("Purpose:").And.Contain("Starts when:").And.Contain("Produces:")
                .And.Contain("Owner:");
        }

        [Theory]
        [MemberData(nameof(ScenarioDefinitions))]
        public void EveryScenarioLibraryDiagramRunsWithDefaultChoicesToAnEndEvent(string key)
        {
            var result = new ProcessDryRunner(ProcessToolRegistry.Default).Run(Definition(key).Xml,
                ProcessDryRunInput.Empty with
                {
                    Variables = new Dictionary<string, object?>
                        { ["caseId"] = 1L, ["priority"] = 1L, ["requestId"] = 1L }
                });

            (result.Problem is null).Should().BeTrue($"{key}: {result.Problem?.Message}");
            result.Completed.Should().BeTrue(key);
            result.Outcome.Should().NotBeNullOrWhiteSpace(key);
        }

        [Theory]
        [MemberData(nameof(ScenarioDefinitions))]
        public void EveryToolStepOfAScenarioNamesARegisteredReadOrAllowedWriteToolAndHasAnErrorBoundary(string key)
        {
            var process = XDocument.Parse(Definition(key).Xml).Descendants(bpmn + "process").Single();
            var boundaries = process.Elements(bpmn + "boundaryEvent")
                .Where(b => b.Element(bpmn + "errorEventDefinition") is not null)
                .Select(b => (string?)b.Attribute("attachedToRef")).ToHashSet();

            foreach (var task in process.Elements(bpmn + "serviceTask")
                         .Where(t => ((string?)t.Attribute(XNamespace.Get("http://camunda.org/schema/1.0/bpmn") +
                                                           "topic"))
                             ?.StartsWith("jube.tool.", StringComparison.Ordinal) == true))
            {
                var topic = (string)task.Attribute(XNamespace.Get("http://camunda.org/schema/1.0/bpmn") + "topic")!;
                var name = topic["jube.tool.".Length..];

                ProcessToolRegistry.Default.Entry(name).Should().NotBeNull($"{key}: {name}");

                var classification = ProcessToolRegistry.Default.Classifications.SingleOrDefault(c => c.Name == name);

                classification?.Classification.Should().NotBe(ProcessToolClassification.Refused, $"{key}: {name}");

                boundaries.Should().Contain((string)task.Attribute("id")!, $"{key}: {name} needs an error boundary");
            }
        }

        [Fact]
        public void TheScenarioCatalogueNamesRealProcessesSeededCasesAndStartsThatAreAllDefined()
        {
            var cases = ProcessScenarioCatalogue.Cases.Select(c => c.Key).Concat(basePrcCases).ToHashSet();
            var keys = ProcessLibrary.Definitions.Select(d => d.Key).ToHashSet();

            ProcessScenarioCatalogue.All.Select(s => s.Slug).Should().OnlyHaveUniqueItems();
            ProcessScenarioCatalogue.Cases.Select(c => c.Key).Should().OnlyHaveUniqueItems();
            ProcessScenarioCatalogue.Cases.Should().OnlyContain(c => PrcCaseKeyRegex().IsMatch(c.Key));

            foreach (var scenario in ProcessScenarioCatalogue.All)
            {
                scenario.Processes.Should().NotBeEmpty(scenario.Slug).And
                    .OnlyContain(p => keys.Contains(p), scenario.Slug);

                foreach (var key in scenario.Cases)
                {
                    cases.Should().Contain(key, scenario.Slug);
                }

                scenario.Signers.Should().NotBeEmpty(scenario.Slug);
            }

            foreach (var start in ProcessScenarioCatalogue.Starts)
            {
                cases.Should().Contain(start.CaseKeyValue);
                keys.Should().Contain(start.Process);
            }

            ProcessScenarioLibrary.Definitions.Select(d => d.Key)
                .Should().OnlyContain(k => ProcessScenarioCatalogue.All.Any(s => s.Processes.Contains(k)));
        }

        [Theory]
        [MemberData(nameof(Scenarios))]
        public void EveryScenarioHasAPageThatNamesItsSeededKeyItsSignersAndTheFiveSections(string slug)
        {
            var scenario = ProcessScenarioCatalogue.All.Single(s => s.Slug == slug);

            File.Exists(PagePath(slug)).Should().BeTrue(slug);

            var page = Page(slug);

            page.Should().StartWith("---\nlayout: default\n");
            page.Should().Contain("parent: Scenarios").And.Contain("grand_parent: Processes");
            (page.Contains("`" + scenario.SeededKey + "`", StringComparison.Ordinal)
             || page.Contains("*" + scenario.SeededKey + "*", StringComparison.Ordinal)).Should().BeTrue(slug);

            foreach (var key in scenario.Cases)
            {
                page.Should().Contain(key);
            }

            foreach (var signer in scenario.Signers)
            {
                page.Should().Contain("- `" + signer + "`");
            }

            foreach (var heading in new[]
                     {
                         "## What this teaches", "## The demonstration data", "## Walkthrough",
                         "## What to look at afterwards", "## How to reset"
                     })
            {
                page.Should().Contain(heading);
            }

            NumberedStepRegex().Count(page).Should().BeGreaterThan(3, slug);
        }

        [Fact]
        public void TheStepsTablesOnTheScenarioPagesAreGeneratedFromTheDiagrams()
        {
            foreach (var scenario in ProcessScenarioCatalogue.All)
            {
                var page = Page(scenario.Slug);
                var changed = false;

                foreach (var key in scenario.Processes.Where(k => Definition(k).Kind == ProcessDefinitionKind.Bpmn))
                {
                    var begin = LibraryStepsTable.BeginMarker(key);
                    var expected = LibraryStepsTable.Block(key, Definition(key).Xml);
                    var start = page.IndexOf(begin, StringComparison.Ordinal);

                    if (start < 0)
                    {
                        throw new Xunit.Sdk.XunitException(
                            $"The page of {scenario.Slug} has no steps block for {key}. Add {begin} and {LibraryStepsTable.EndMarker}.");
                    }

                    var end = page.IndexOf(LibraryStepsTable.EndMarker, start, StringComparison.Ordinal)
                              + LibraryStepsTable.EndMarker.Length;
                    var actual = page[start..end];

                    if (MarkdownText.Unpadded(actual) == MarkdownText.Unpadded(expected))
                    {
                        continue;
                    }

                    if (Environment.GetEnvironmentVariable("JubeWriteProcessDocs") == "1")
                    {
                        // codeql[cs/string-concatenation-in-loop]
                        page = page[..start] + expected + page[end..];
                        changed = true;

                        continue;
                    }

                    actual.Should().Be(expected,
                        $"the steps table of {key} on the page of {scenario.Slug} is out of date; " +
                        "run this test with JubeWriteProcessDocs=1 to regenerate it");
                }

                if (changed)
                {
                    File.WriteAllText(PagePath(scenario.Slug), page);
                }
            }
        }

        [Fact]
        public void EveryStepNameQuotedInAScenarioStepsTableExistsInTheDiagramItDescribes()
        {
            foreach (var scenario in ProcessScenarioCatalogue.All)
            {
                var page = Page(scenario.Slug);

                foreach (var key in scenario.Processes.Where(k => Definition(k).Kind == ProcessDefinitionKind.Bpmn))
                {
                    var start = page.IndexOf(LibraryStepsTable.BeginMarker(key), StringComparison.Ordinal);

                    start.Should().BeGreaterThanOrEqualTo(0, $"{scenario.Slug}: {key}");

                    var end = page.IndexOf(LibraryStepsTable.EndMarker, start, StringComparison.Ordinal);
                    var names = page[start..end].Split('\n').Skip(3)
                        .Where(l => l.StartsWith("| ", StringComparison.Ordinal))
                        .Select(l => l.Split('|')[1].Trim().Replace("\\|", "|")).ToList();

                    names.Should().NotBeEmpty($"{scenario.Slug}: {key}");

                    var diagram = XDocument.Parse(Definition(key).Xml).Descendants(bpmn + "process").Single().Elements()
                        .Where(e => e.Attribute("id") is not null)
                        .SelectMany(e => new[] { (string?)e.Attribute("name"), (string?)e.Attribute("id") })
                        .Where(n => n is not null).Select(n => n!).ToHashSet();

                    foreach (var name in names)
                    {
                        diagram.Should().Contain(name, $"{scenario.Slug}: {key}");
                    }
                }
            }
        }

        [Fact]
        public void EveryInterfaceLabelInBoldOnAScenarioPageExistsInTheEnglishLocale()
        {
            var values = LocaleValues();

            var prefixes = values.Where(v => v.Contains('{'))
                .Select(v => v[..v.IndexOf('{')].TrimEnd(':', ' ').Trim()).Where(p => p.Length >= 4).ToHashSet();

            List<string> missing =
            [
                .. ProcessScenarioCatalogue.All
                    .SelectMany(scenario => BoldLabelRegex().Matches(MarkdownText.Unwrapped(Page(scenario.Slug)))
                        .Select(match => (scenario.Slug, Label: match.Groups[1].Value)))
                    .Where(w => !values.Contains(w.Label) && !prefixes.Contains(w.Label))
                    .Select(s => $"{s.Slug}: {s.Label}")
            ];

            missing.Should().BeEmpty();
        }

        [Fact]
        public void EveryScenarioPageCarriesShotMarkersWithUniqueIdsAndOnlyTheStepsVocabulary()
        {
            var ids = new List<string>();

            foreach (var scenario in ProcessScenarioCatalogue.All)
            {
                var page = Page(scenario.Slug);
                var markers = ShotMarkerRegex().Matches(page);

                markers.Count.Should().BeGreaterThanOrEqualTo(2, scenario.Slug);

                foreach (Match marker in markers)
                {
                    ids.Add(marker.Groups["id"].Value);
                    marker.Groups["body"].Value.Should().Contain("steps=none").And.Contain("route=/").And
                        .Contain("alt=");
                    marker.Groups["id"].Value.Should().StartWith("scenario-" + scenario.Slug);
                }
            }

            ids.Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void TheScenarioIndexListsEveryScenarioWithItsSeededKeyAndSigners()
        {
            var index = File.ReadAllText(Path.Join(ScenarioDirectory, "index.md")).Replace("\r\n", "\n");

            index.Should().Contain("has_children: true").And.Contain("parent: Processes");

            foreach (var scenario in ProcessScenarioCatalogue.All)
            {
                var row = index.Split('\n').SingleOrDefault(l => l.Contains($"({scenario.Slug}/index.md)"));

                row.Should().NotBeNull(scenario.Slug);
                row.Should().Contain("`" + scenario.SeededKey + "`");

                foreach (var signer in scenario.Signers)
                {
                    row.Should().Contain(signer);
                }
            }
        }

        [Fact]
        public void TheDemonstrationTenantSeedNamesTheSentinelAndEveryStartedCaseIsSeeded()
        {
            ProcessScenarioCatalogue.Cases.Select(c => c.Key).Should().Contain(ProcessScenarioCatalogue.Sentinel);
            ProcessScenarioCatalogue.Starts.Select(s => s.CaseKeyValue)
                .Should().OnlyContain(k => ProcessScenarioCatalogue.Cases.Any(c => c.Key == k));
            ProcessScenarioCatalogue.Cases.Where(c => c.Held).Select(c => c.Key).Should()
                .Equal("PRC-HOLD-1", "PRC-HOLD-2");
        }

        [GeneratedRegex("^[a-z]+(-[a-z]+)*$")]
        private static partial Regex KebabKeyRegex();

        [GeneratedRegex("^PRC-[A-Z]+-[0-9]+$")]
        private static partial Regex PrcCaseKeyRegex();

        [GeneratedRegex(@"^\d+\. ", RegexOptions.Multiline)]
        private static partial Regex NumberedStepRegex();

        [GeneratedRegex(@"\*\*([^*\n]+)\*\*")]
        private static partial Regex BoldLabelRegex();

        [GeneratedRegex(@"\{% comment %\}SHOT id=(?<id>[a-z0-9-]+)(?<body>[\s\S]*?)\{% endcomment %\}")]
        private static partial Regex ShotMarkerRegex();
    }
}