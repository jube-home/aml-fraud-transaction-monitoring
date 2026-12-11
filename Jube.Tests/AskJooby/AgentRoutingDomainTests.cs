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
using Jube.AskJooby.Agents.Basic;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    public sealed class AgentRoutingDomainTests
    {
        [Fact]
        public void AHierarchyAgentSearchesWithinTheDomainItSitsUnder()
        {
            AgentDefinitions.RoutingDomainOf("advanced-analytics-training-data").Should().Be("model-risk");
            AgentDefinitions.RoutingDomainOf("calc-geospatial").Should().Be("calculation-desk");
        }

        [Theory]
        [InlineData("case-analyst")]
        [InlineData("model-admin")]
        [InlineData("platform-ops")]
        public void ADomainAgentSearchesWithinItsOwnDomain(string agentType)
        {
            AgentDefinitions.RoutingDomainOf(agentType).Should().Be(agentType);
        }

        [Fact]
        public void AnAgentOutsideEveryDomainHasNone()
        {
            AgentDefinitions.RoutingDomainOf("no-such-agent").Should().BeNull();
        }

        [Fact]
        public void EveryHierarchyAgentResolvesToItsListedDomain()
        {
            foreach (var (agentType, domain) in AgentDefinitions.HierarchyDomainOf)
            {
                AgentDefinitions.RoutingDomainOf(agentType).Should().Be(domain, agentType);
            }
        }
    }
}
