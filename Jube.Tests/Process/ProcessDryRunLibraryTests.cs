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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessDryRunLibraryTests
    {
        public static IEnumerable<object[]> Diagrams()
        {
            return ProcessLibrary.Definitions.Where(d => d.Kind == ProcessDefinitionKind.Bpmn)
                .Select(d => new object[] { d.Key });
        }

        [Theory]
        [MemberData(nameof(Diagrams))]
        public void EveryLibraryDiagramRunsWithDefaultChoicesToAnEndEventAndEveryStepSaysWhatHappened(string key)
        {
            var xml = ProcessLibrary.Definitions.Single(d => d.Key == key).Xml;

            var result = new ProcessDryRunner(ProcessToolRegistry.Default).Run(xml, ProcessDryRunInput.Empty with
            {
                Variables = new Dictionary<string, object?> { ["caseId"] = 1L, ["priority"] = 1L, ["requestId"] = 1L }
            });

            (result.Problem is null).Should().BeTrue($"{key}: {result.Problem?.Message}");
            result.Completed.Should().BeTrue();
            result.Outcome.Should().NotBeNullOrWhiteSpace();
            result.Steps.Should().NotBeEmpty();
            result.Steps.Should().OnlyContain(s => s.Sentence.Length > 5);
            result.FlowsTaken.Should().NotBeEmpty();
        }

        [Theory]
        [MemberData(nameof(Diagrams))]
        public void EveryLibraryDiagramPassesTheGuardSoTheServiceWouldRunIt(string key)
        {
            var xml = ProcessLibrary.Definitions.Single(d => d.Key == key).Xml;

            var inspected = ProcessDryRunRequests.Inspect(
                new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default), 1, xml);

            inspected.IsAccepted.Should().BeTrue(string.Join("; ", inspected.Findings.Select(f => f.Message)));
        }

        [Fact]
        public void TheRequestInformationExampleCanBeSteeredToChaseAfterSilence()
        {
            var xml = ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.RequestInformationKey).Xml;
            var runner = new ProcessDryRunner(ProcessToolRegistry.Default);

            var answered = runner.Run(xml, ProcessDryRunInput.Empty);

            answered.Outcome.Should().Be("Reviewed");

            var silent = runner.Run(xml, ProcessDryRunInput.Empty with
            {
                Choices = new Dictionary<string, string> { ["wait"] = "silence" }
            });

            silent.Outcome.Should().Be("Chased");
            silent.Steps.Select(s => s.ElementId).Should()
                .Equal("start", "ask", "wait", "silence", "chase", "doneChased");
            silent.Unreached.Select(u => u.ElementId).Should().Contain(["replied", "review", "doneReplied"]);

            var unsatisfied = runner.Run(xml, ProcessDryRunInput.Empty with
            {
                Choices = new Dictionary<string, string> { ["review"] = "unsatisfied" }
            });

            unsatisfied.Outcome.Should().Be("Chased");
            unsatisfied.FlowsTaken.Should().Contain("toChaseAgain");
        }
    }
}