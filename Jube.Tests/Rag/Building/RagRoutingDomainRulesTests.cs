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

using FluentAssertions;
using Jube.Rag.Building;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagRoutingDomainRulesTests
    {
        [Theory]
        [InlineData("Jube.Case/CaseService.cs", "case-analyst")]
        [InlineData("Jube.Case/Models/Note.cs", "case-analyst")]
        [InlineData("Jube.Case/Models/CaseWorkflowDto.cs", "case-workflow-admin")]
        [InlineData("Jube.Engine/Models/Payload.cs", "model-admin")]
        [InlineData("Jube.Engine/Helpers/Hashing.cs", "model-admin")]
        [InlineData("docs/Configuration/CaseManagement/index.md", "case-analyst")]
        [InlineData("docs/Configuration/Environment.md", "platform-ops")]
        [InlineData("Jube.Process/Fluxnova/Models/Deployment.cs", "case-workflow-admin")]
        [InlineData("Jube.Process/Fluxnova/FluxnovaClient.cs", "case-workflow-admin")]
        [InlineData("Jube.Process/Abstractions/Models/ActivityHistoryItem.cs", "case-workflow-admin")]
        [InlineData("Jube.Process/Guard/Models/ExpressionNode.cs", "case-workflow-admin")]
        [InlineData("Jube.R/Server.cs", "model-risk")]
        [InlineData("Jube.AskJooby/Agents/Basic/AgentDefinitions.cs", "assistant-admin")]
        public void ASourceIsPlacedInTheDomainOfItsDeepestSegmentThatARuleNames(string sourcePath, string domain)
        {
            RagRoutingDomainRules.Resolve(sourcePath).Should().Be(RagChunkIds.RoutingDomains[domain], sourcePath);
        }

        [Theory]
        [InlineData("Jube.Sample/Widget.cs")]
        [InlineData("README.md")]
        [InlineData("Jube.Shared/Models/Interfaces/IThing.cs")]
        public void ASourceNoRuleNamesHasNoDomain(string sourcePath)
        {
            RagRoutingDomainRules.Resolve(sourcePath).Should().BeNull(sourcePath);
        }

        [Fact]
        public void AModelsFolderDoesNotPlaceItsFilesInTheModelDomain()
        {
            RagRoutingDomainRules.Resolve("Jube.Case/Models/Note.cs")
                .Should().NotBe(RagChunkIds.RoutingDomains["model-admin"]);
        }

        [Fact]
        public void ASegmentIsMatchedWhateverItsCase()
        {
            RagRoutingDomainRules.Resolve("docs/casemanagement/index.md")
                .Should().Be(RagChunkIds.RoutingDomains["case-analyst"]);
        }
    }
}