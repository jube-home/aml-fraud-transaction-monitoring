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
using FluentAssertions;
using Jube.Dto.Repository.GraphRegistryEdge;
using Jube.Service.Repository.GraphRegistryEdge;
using Xunit;
using EdgePoco = Jube.Data.Poco.GraphRegistryEdge;

namespace Jube.Test.Service.Repository.GraphRegistryEdge
{
    [Trait("Category", "Unit")]
    public sealed class GraphRegistryEdgeNodeKeyTests
    {
        private static EdgePoco Stored(string from, string to, string? fromNode = null, string? toNode = null)
        {
            return new EdgePoco { FromKey = from, ToKey = to, FromNodeKey = fromNode!, ToNodeKey = toNode! };
        }

        private static GraphRegistryEdgeDto Sent(bool? toSameAsFrom, bool? joinNodes, string? fromNode = null,
            string? toNode = null)
        {
            return new GraphRegistryEdgeDto
            {
                FromKey = "AccountId", ToKey = "ToAccountId", FromNodeKey = fromNode, ToNodeKey = toNode,
                ToSameAsFrom = toSameAsFrom, JoinNodes = joinNodes
            };
        }

        [Fact]
        public void AToNodeEqualToTheFromNodeReadsAsTheSameKindOfThingAndWritesBackUnchanged()
        {
            var dto = GraphRegistryEdgeMapper.ToDto(Stored("AccountId", "ToAccountId", toNode: "AccountId"));

            dto.ToSameAsFrom.Should().BeTrue();
            dto.JoinNodes.Should().BeFalse();
            dto.ToNodeKey.Should().BeNull();

            var poco = GraphRegistryEdgeMapper.ToPoco(dto);

            poco.FromNodeKey.Should().BeNull();
            poco.ToNodeKey.Should().Be("AccountId");
        }

        [Theory]
        [InlineData("Customer", null)]
        [InlineData(null, "Device")]
        [InlineData("Customer", "Device")]
        [InlineData("Customer", "Customer")]
        public void StoredNodeKeysSurviveARead(string? fromNode, string? toNode)
        {
            var poco = GraphRegistryEdgeMapper.ToPoco(
                GraphRegistryEdgeMapper.ToDto(Stored("PayerId", "ToAccountId", fromNode, toNode)));

            poco.FromNodeKey.Should().Be(fromNode);
            poco.ToNodeKey.Should().Be(toNode);
        }

        [Fact]
        public void ACallerSendingNeitherSwitchHasItsKeysStoredAsSent()
        {
            var poco = GraphRegistryEdgeMapper.ToPoco(Sent(null, null, " Customer ", " "));

            poco.FromNodeKey.Should().Be("Customer");
            poco.ToNodeKey.Should().BeNull();
        }

        [Fact]
        public void BothSwitchesOffClearTheKeys()
        {
            var poco = GraphRegistryEdgeMapper.ToPoco(Sent(false, false, "Customer", "Device"));

            poco.FromNodeKey.Should().BeNull();
            poco.ToNodeKey.Should().BeNull();
        }

        [Fact]
        public void AKeyEqualToItsOwnFieldIsStoredAsNone()
        {
            var poco = GraphRegistryEdgeMapper.ToPoco(Sent(false, true, "AccountId", "ToAccountId"));

            poco.FromNodeKey.Should().BeNull();
            poco.ToNodeKey.Should().BeNull();
        }

        [Fact]
        public void TheSameKindOfThingFilesToUnderTheJoinedFromNode()
        {
            var poco = GraphRegistryEdgeMapper.ToPoco(Sent(true, true, "Customer", "Device"));

            poco.FromNodeKey.Should().Be("Customer");
            poco.ToNodeKey.Should().Be("Customer");
        }

        [Fact]
        public void TheModelOfTheEdgeIsCarriedBothWays()
        {
            var model = Guid.NewGuid();
            var poco = Stored("AccountId", "Email");
            poco.EntityAnalysisModelGuid = model;

            var dto = GraphRegistryEdgeMapper.ToDto(poco);

            dto.EntityAnalysisModelGuid.Should().Be(model);
            GraphRegistryEdgeMapper.ToPoco(dto).EntityAnalysisModelGuid.Should().Be(model);
        }
    }
}
