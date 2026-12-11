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
using Jube.Cache.Orchestrator.Models;
using Jube.Cache.Orchestrator.Topology;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class ClusterNodesParserTests
    {
        private const string PrimaryKey = "e1393f4e62cf97164ccb5309f492bdc718c50c54";
        private const string ReplicaKey = "8bc030ca3fca91064458cd552003fc865aa92158";

        private const string BeforeFailover =
            "e1393f4e62cf97164ccb5309f492bdc718c50c54 172.31.77.11:6379@16379,glxg1 myself,master - 0 0 0 connected 0-16383\n" +
            "8bc030ca3fca91064458cd552003fc865aa92158 172.31.77.12:6379@16379,glxg2 slave e1393f4e62cf97164ccb5309f492bdc718c50c54 639316298468698178 639316298468696947 3 connected\n";

        private const string AfterFailover =
            "e1393f4e62cf97164ccb5309f492bdc718c50c54 172.31.77.11:6379@16379,glxg1 master - 639316298670246186 639316298670228892 0 disconnected 0-16383\r\n" +
            "8bc030ca3fca91064458cd552003fc865aa92158 172.31.77.12:6379@16379,glxg2 myself,master - 0 0 5 connected\r\n";

        [Fact]
        public void ParsesThePrimaryThatOwnsTheSlots()
        {
            var node = ClusterNodesParser.Parse(BeforeFailover)[0];

            node.Should().Be(new RespKnownNode
            {
                NodeKey = PrimaryKey,
                Endpoint = new RespNodeEndpoint("172.31.77.11", 6379),
                Hostname = "glxg1",
                IsSelf = true,
                IsPrimary = true,
                OwnsData = true,
                PrimaryNodeKey = null,
                Generation = 0,
                Connected = true
            });
        }

        [Fact]
        public void ParsesAReplicaAndThePrimaryItNames()
        {
            var node = ClusterNodesParser.Parse(BeforeFailover)[1];

            node.Should().Be(new RespKnownNode
            {
                NodeKey = ReplicaKey,
                Endpoint = new RespNodeEndpoint("172.31.77.12", 6379),
                Hostname = "glxg2",
                IsSelf = false,
                IsPrimary = false,
                OwnsData = false,
                PrimaryNodeKey = PrimaryKey,
                Generation = 3,
                Connected = true
            });
        }

        [Fact]
        public void ParsesADisconnectedOwnerAndAnEmptyPrimary()
        {
            var nodes = ClusterNodesParser.Parse(AfterFailover);

            nodes.Should().HaveCount(2);
            nodes[0].Connected.Should().BeFalse();
            nodes[0].OwnsData.Should().BeTrue();
            nodes[0].IsSelf.Should().BeFalse();
            nodes[1].IsSelf.Should().BeTrue();
            nodes[1].IsPrimary.Should().BeTrue();
            nodes[1].OwnsData.Should().BeFalse();
            nodes[1].Generation.Should().Be(5);
        }

        [Theory]
        [InlineData("0-16383", true)]
        [InlineData("42", true)]
        [InlineData("0-100 200-300", true)]
        [InlineData("[93->-e1393f4e62cf97164ccb5309f492bdc718c50c54]", false)]
        [InlineData("", false)]
        public void OwnershipComesOnlyFromOwnedSlots(string slots, bool owns)
        {
            var node = ClusterNodesParser.Parse($"abc 10.0.0.1:6379@16379 master - 0 0 1 connected {slots}").Single();

            node.OwnsData.Should().Be(owns);
            node.Hostname.Should().BeNull();
        }

        [Fact]
        public void KeepsANodeWithoutAnAddress()
        {
            var node = ClusterNodesParser.Parse("abc :0@0 master,fail,noaddr - 0 0 1 disconnected").Single();

            node.NodeKey.Should().Be("abc");
            node.Endpoint.Should().BeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("ERR This instance has cluster support disabled")]
        [InlineData("one two three four five six seven eight nine ten")]
        [InlineData("abc 10.0.0.1:6379@16379 master - x y z connected")]
        [InlineData("abc 10.0.0.1:6379@16379 master - 0 0 1 sideways")]
        [InlineData("\0\u0001\u0002\n:::\n@@@,,,")]
        public void GarbageYieldsNoNodes(string reply)
        {
            ClusterNodesParser.Parse(reply).Should().BeEmpty();
        }
    }
}
