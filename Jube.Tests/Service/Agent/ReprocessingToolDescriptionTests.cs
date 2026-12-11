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

using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.Service.Agent.ServiceToolCatalogue;
using Xunit;

namespace Jube.Test.Service.Agent
{
    [Trait("Category", "Unit")]
    public sealed class ReprocessingToolDescriptionTests
    {
        private const string Instance = "EntityAnalysisModelReprocessingRuleInstance";

        [Fact]
        public void ThereIsNoToolThatUpdatesARun()
        {
            ServiceToolCatalogue.All.Select(t => t.Name).Should().NotContain(Instance + "Update");

            foreach (var toolNames in AgentDefinitions.HierarchyToolNames.Values)
            {
                toolNames.Should().NotContain(Instance + "Update");
            }
        }

        [Fact]
        public void NoRunToolSaysThatCallingTwiceCreatesTwo()
        {
            foreach (var tool in ServiceToolCatalogue.All.Where(t => t.Name.StartsWith(Instance)))
            {
                tool.Description.Should().NotContain("creates two", tool.Name);
            }
        }

        [Theory]
        [InlineData("Create")]
        [InlineData("InsertByExistingUpdateUncompleted")]
        public void RequestingARunSaysItRewritesArchiveRecords(string operation)
        {
            ServiceToolCatalogue.All.Single(t => t.Name == Instance + operation).Description.Should()
                .Contain("rewrites the archive records");
        }
    }
}
