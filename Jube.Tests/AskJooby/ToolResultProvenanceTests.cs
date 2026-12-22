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
using FluentAssertions;
using Jube.AskJooby.Agents.Basic.Models;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    public sealed class ToolResultProvenanceTests
    {
        [Theory]
        [InlineData(ToolResultProvenance.PlatformGenerated, true)]
        [InlineData(ToolResultProvenance.PreScreened, true)]
        [InlineData(ToolResultProvenance.PlatformData, true)]
        [InlineData(ToolResultProvenance.DelegateReport, true)]
        [InlineData(ToolResultProvenance.ExternalContent, false)]
        [InlineData(ToolResultProvenance.StoredConversationText, false)]
        [InlineData(ToolResultProvenance.CallerSupplied, false)]
        public void SkipsResultScreeningFollowsTheDeclaredProvenance(ToolResultProvenance provenance, bool skips)
        {
            AgentGuardToolProvenance.SkipsResultScreening(provenance).Should().Be(skips);
        }

        [Fact]
        public void ANewProvenanceForcesADecisionAboutScreening()
        {
            Enum.GetValues<ToolResultProvenance>().Should().HaveCount(7);
        }

        [Fact]
        public void UnscreenedResultToolsHoldsOnlyTheNamesOfTheSkippingDefinitions()
        {
            AgentToolDefinition[] tools =
            [
                new(AIFunctionFactory.Create(() => string.Empty, "ReadRows"), [], ToolResultProvenance.PlatformData),
                new(AIFunctionFactory.Create(() => string.Empty, "ReadWeb"), [],
                    ToolResultProvenance.ExternalContent)
            ];

            AgentGuardToolProvenance.UnscreenedResultTools(tools).Should().Equal("ReadRows");
        }
    }
}
