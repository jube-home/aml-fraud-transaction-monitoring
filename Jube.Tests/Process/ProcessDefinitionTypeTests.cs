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

using System.Linq;
using FluentAssertions;
using Jube.Process.Guard;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Service.Repository.ProcessDefinition;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessDefinitionTypeTests
    {
        private static readonly IStringLocalizer strings = new ResourceManagerStringLocalizerFactory(
                Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)
            .Create(typeof(ProcessDefinitionResources));

        [Theory]
        [InlineData(ProcessDefinitionKind.Dmn, true, null, 2, null, null)]
        [InlineData(ProcessDefinitionKind.Bpmn, true, null, null, null, ProcessDefinitionResources.ProcessTypeRequired)]
        [InlineData(ProcessDefinitionKind.Bpmn, true, null, 9, null, ProcessDefinitionResources.ProcessTypeInvalid)]
        [InlineData(ProcessDefinitionKind.Bpmn, true, null, 2, 2, null)]
        [InlineData(ProcessDefinitionKind.Bpmn, false, 1, 2, 1, ProcessDefinitionResources.ProcessTypeFixed)]
        [InlineData(ProcessDefinitionKind.Bpmn, false, 1, 1, 1, null)]
        [InlineData(ProcessDefinitionKind.Bpmn, false, 1, null, 1, null)]
        [InlineData(ProcessDefinitionKind.Bpmn, false, null, 3, 3, null)]
        [InlineData(ProcessDefinitionKind.Bpmn, false, null, null, null, null)]
        public void TheTypeIsSetOnceAndNeverChanged(ProcessDefinitionKind kind, bool isNew, int? stored,
            int? requested, int? expected, string? problem)
        {
            var decided = ProcessDefinitionTypeRule.Decide(kind, isNew, stored, requested);

            decided.ProcessTypeId.Should().Be(expected);
            decided.Problem.Should().Be(problem);
        }

        [Fact]
        public void ARefusedStepAndACaseFormAreReportedAsFindingsThatNameTheType()
        {
            var findings = ProcessDefinitionTypeRule.Findings(2, ["jube.case.close", "jube.approval.approve"],
                "camunda:formKey=\"jube-case-form:x\"", strings);

            findings.Select(f => f.Code).Should().Equal(ProcessDefinitionResources.ProcessTypeStepNotAllowed,
                ProcessDefinitionResources.ProcessTypeFormNotAllowed);
            findings[0].Message.Should().Contain("jube.case.close").And.Contain("Approval");
            ProcessDefinitionTypeRule.Findings(null, ["jube.case.close"], "jube.startForm", strings).Should().BeEmpty();
        }

        [Fact]
        public void EveryLibraryAndScenarioDocumentSatisfiesTheRulesOfItsDeclaredType()
        {
            var guard = new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default);

            foreach (var library in ProcessLibrary.Definitions)
            {
                if (library.Kind != ProcessDefinitionKind.Bpmn)
                {
                    library.ProcessTypeId.Should().BeNull($"{library.Key} is a decision table");

                    continue;
                }

                library.ProcessTypeId.Should().NotBeNull(library.Key);

                var inspected = guard.Inspect(ProcessDocuments.Bpmn(library.Xml, library.Name));

                inspected.IsAccepted.Should()
                    .BeTrue($"{library.Key}: {string.Join("; ", inspected.Findings.Select(f => f.Message))}");

                var topics = inspected.Definition!.Topics;

                ProcessDefinitionTypeRule.Findings(library.ProcessTypeId, topics, library.Xml, strings)
                    .Should().BeEmpty(library.Key);
            }
        }
    }
}