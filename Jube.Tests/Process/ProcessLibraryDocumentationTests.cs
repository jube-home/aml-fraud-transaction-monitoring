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
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessLibraryDocumentationTests
    {
        private static readonly ProcessDefinitionGuard guard = new(tools: ProcessToolRegistry.Default);

        private static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Join(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
        }

        private static string Guide => Path.Join(Root(), "docs", "Configuration", "Models", "Processes",
            "DesignersGuide", "index.md");

        [Fact]
        public void EveryLibraryDiagramPassesTheGuardWithNoFindingsAndNoWarnings()
        {
            foreach (var library in ProcessLibrary.Definitions.Where(d => d.Kind == ProcessDefinitionKind.Bpmn))
            {
                var result = guard.Inspect(new ProcessDefinitionSubmission(1, library.Kind, library.Name,
                    Encoding.UTF8.GetBytes(library.Xml)));

                result.Findings.Should().BeEmpty(library.Key + ": "
                                                             + string.Join("; ",
                                                                 result.Findings.Select(f =>
                                                                     f.Code + " " + f.Message)));
                result.IsAccepted.Should().BeTrue(library.Key);
            }
        }

        [Fact]
        public void EveryLibraryProcessStatesItsPurposeStartAndProductInLabelledLines()
        {
            foreach (var library in ProcessLibrary.Definitions.Where(d => d.Kind == ProcessDefinitionKind.Bpmn))
            {
                var documentation = System.Xml.Linq.XDocument.Parse(library.Xml)
                    .Descendants("{http://www.omg.org/spec/BPMN/20100524/MODEL}process").Single()
                    .Element("{http://www.omg.org/spec/BPMN/20100524/MODEL}documentation")?.Value ?? string.Empty;

                documentation.Should().Contain("Purpose:", library.Key);
                documentation.Should().Contain("Starts when:", library.Key);
                documentation.Should().Contain("Produces:", library.Key);
                documentation.Should().Contain("Owner:", library.Key);
            }
        }

        [Fact]
        public void TheStepsTableIsGeneratedFromTheDiagramDocumentationAndIsDeterministic()
        {
            var library = ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.DecisionReviewKey);

            var table = LibraryStepsTable.Render(library.Xml);

            table.Should().StartWith("| Step | Kind | What happens |");
            table.Should().Contain("| Review the request | Person |").And.Contain("jube.decision.apply");
            table.Should().Contain("Rejected to Reject").And.Contain("Approved to Apply");
            LibraryStepsTable.Render(library.Xml).Should().Be(table);
        }

        [Fact]
        public void TheDesignersGuideEmbedsTheSameStepsTableForEveryLibraryProcess()
        {
            var guide = File.ReadAllText(Guide).Replace("\r\n", "\n");
            var changed = false;

            foreach (var library in ProcessLibrary.Definitions.Where(d => d.Kind == ProcessDefinitionKind.Bpmn
                                                                          && !ProcessScenarioCatalogue.LibraryKeys
                                                                              .Contains(d.Key)))
            {
                var begin = LibraryStepsTable.BeginMarker(library.Key);
                var expected = LibraryStepsTable.Block(library.Key, library.Xml);

                var start = guide.IndexOf(begin, StringComparison.Ordinal);

                if (start < 0)
                {
                    throw new Xunit.Sdk.XunitException(
                        $"The Designer's Guide has no steps block for {library.Key}. Add {begin} and {LibraryStepsTable.EndMarker}.");
                }

                var end = guide.IndexOf(LibraryStepsTable.EndMarker, start, StringComparison.Ordinal) +
                          LibraryStepsTable.EndMarker.Length;
                var actual = guide[start..end];

                if (MarkdownText.Unpadded(actual) == MarkdownText.Unpadded(expected))
                {
                    continue;
                }

                if (Environment.GetEnvironmentVariable("JubeWriteProcessDocs") == "1")
                {
                    // codeql[cs/string-concatenation-in-loop]
                    guide = guide[..start] + expected + guide[end..];
                    changed = true;

                    continue;
                }

                actual.Should().Be(expected,
                    $"the steps table of {library.Key} in the Designer's Guide is out of date; " +
                    "run this test with JubeWriteProcessDocs=1 to regenerate it");
            }

            if (changed)
            {
                File.WriteAllText(Guide, guide);
            }
        }
    }
}