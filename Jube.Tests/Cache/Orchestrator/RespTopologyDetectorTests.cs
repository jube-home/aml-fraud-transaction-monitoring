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
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Models;
using Jube.Cache.Orchestrator.Topology;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespTopologyDetectorTests
    {
        private const string GarnetClusterServer =
            "# Server\r\ngarnet_version:2.2.10\r\nserver_name:garnet\r\nredis_version:7.4.3\r\nredis_mode:cluster\r\n";

        private const string GarnetStandaloneServer =
            "# Server\r\ngarnet_version:2.2.10\r\nserver_name:garnet\r\nredis_version:7.4.3\r\nredis_mode:standalone\r\n";

        private const string RedisStandaloneServer =
            "# Server\r\nredis_version:7.4.12\r\nredis_mode:standalone\r\ngcc_version:12.2.0\r\n";

        private const string RedisClusterServer = "# Server\r\nredis_version:7.4.12\r\nredis_mode:cluster\r\n";

        private const string SentinelServer = "# Server\r\nredis_version:7.4.12\r\nredis_mode:sentinel\r\n";

        private static RespNodeDetectionFacts Node(string? info, bool clusterInfoAnswered = false,
            bool externalManager = false, string? clusterNodes = null)
        {
            _ = ServerInfoParser.TryParse(info, out var server);

            return new RespNodeDetectionFacts
            {
                Server = server,
                ClusterInfoAnswered = clusterInfoAnswered,
                ExternalManagerIndicated = externalManager,
                KnownNodes = ClusterNodesParser.Parse(clusterNodes)
            };
        }

        private static RespTopologyDetection Detect(int endpoints, params RespNodeDetectionFacts[] nodes)
        {
            return RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                ConfiguredEndpointCount = endpoints,
                Nodes = nodes
            });
        }

        [Fact]
        public void ParsesServerInformation()
        {
            ServerInfoParser.TryParse(GarnetClusterServer, out var server).Should().BeTrue();

            server.Should().Be(new RespServerInfo
            {
                GarnetVersion = "2.2.10",
                RedisVersion = "7.4.3",
                ServerName = "garnet",
                RedisMode = "cluster"
            });
        }

        [Fact]
        public void AServiceNameMeansSentinelManages()
        {
            var detection = RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                ConfiguredEndpointCount = 5,
                ServiceName = "redis-master"
            });

            detection.Should().Be(new RespTopologyDetection(RespOrchestratorTopologyKind.SentinelManaged,
                RespOrchestratorMode.Refused, RespTopologyConcern.ExternalManager));
        }

        [Fact]
        public void ASentinelIndicatorOnAnyNodeMeansSentinelManages()
        {
            var detection = Detect(3, Node(RedisStandaloneServer),
                Node(RedisStandaloneServer, externalManager: true));

            detection.Kind.Should().Be(RespOrchestratorTopologyKind.SentinelManaged);
            detection.Mode.Should().Be(RespOrchestratorMode.Refused);
        }

        [Fact]
        public void ASentinelAmongTheEndpointsMeansSentinelManages()
        {
            Detect(1, Node(SentinelServer)).Kind.Should().Be(RespOrchestratorTopologyKind.SentinelManaged);
        }

        [Fact]
        public void RedisClusterIsObservedOnly()
        {
            Detect(3, Node(RedisClusterServer, true)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.RedisCluster, RespOrchestratorMode.ObserveOnly, RespTopologyConcern.None));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        public void GarnetClusterIsActedOn(int endpoints)
        {
            Detect(endpoints, Node(GarnetClusterServer, true), Node(null)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.GarnetCluster, RespOrchestratorMode.Act, RespTopologyConcern.None));
        }

        [Fact]
        public void RedisWithSeveralEndpointsIsObservedOnlyAsReplication()
        {
            Detect(3, Node(RedisStandaloneServer), Node(RedisStandaloneServer)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.RedisReplication, RespOrchestratorMode.ObserveOnly,
                RespTopologyConcern.None));
        }

        [Theory]
        [InlineData(1, RespTopologyConcern.None)]
        [InlineData(2, RespTopologyConcern.NodesCannotReplicate)]
        public void GarnetStandaloneIsIdle(int endpoints, RespTopologyConcern concern)
        {
            Detect(endpoints, Node(GarnetStandaloneServer)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.GarnetStandalone, RespOrchestratorMode.Idle, concern));
        }

        [Fact]
        public void OneRedisEndpointIsASingleNodeAndSilent()
        {
            Detect(1, Node(RedisStandaloneServer)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.SingleNode, RespOrchestratorMode.Idle, RespTopologyConcern.None));
        }

        [Fact]
        public void NothingReachableIsUnknown()
        {
            Detect(3, Node(null), Node(null)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.Unknown, RespOrchestratorMode.Idle,
                RespTopologyConcern.NoRecognisedNode));
        }

        [Theory]
        [InlineData(GarnetClusterServer, true, RedisStandaloneServer, false)]
        [InlineData(GarnetClusterServer, true, GarnetStandaloneServer, false)]
        [InlineData(RedisStandaloneServer, false, RedisClusterServer, true)]
        public void MixedFlavoursAreUnknown(string first, bool firstAnswered, string second, bool secondAnswered)
        {
            Detect(2, Node(first, firstAnswered), Node(second, secondAnswered)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.Unknown, RespOrchestratorMode.Idle, RespTopologyConcern.MixedFlavours));
        }

        [Fact]
        public void AGarnetClusterNodeThatDidNotAnswerClusterInfoIsNotTakenAsStandalone()
        {
            Detect(2, Node(GarnetClusterServer), Node(GarnetClusterServer, true)).Kind
                .Should().Be(RespOrchestratorTopologyKind.GarnetCluster);
        }

        [Fact]
        public void MoreThanOneSlotOwnerInOneViewIsUnknown()
        {
            const string twoShards =
                "aaa 10.0.0.1:6379@16379 myself,master - 0 0 1 connected 0-8191\n" +
                "bbb 10.0.0.2:6379@16379 master - 0 0 2 connected 8192-16383";

            Detect(2, Node(GarnetClusterServer, true, clusterNodes: twoShards)).Should().Be(new RespTopologyDetection(
                RespOrchestratorTopologyKind.Unknown, RespOrchestratorMode.Idle, RespTopologyConcern.MultipleShards));
        }

        [Fact]
        public void NodesThatDisagreeOnTheSingleOwnerAreStillOneShard()
        {
            const string stale = "aaa 10.0.0.1:6379@16379 myself,master - 0 0 1 connected 0-16383";
            const string promoted = "bbb 10.0.0.2:6379@16379 myself,master - 0 0 2 connected 0-16383";

            Detect(2, Node(GarnetClusterServer, true, clusterNodes: stale),
                    Node(GarnetClusterServer, true, clusterNodes: promoted)).Kind
                .Should().Be(RespOrchestratorTopologyKind.GarnetCluster);
        }

        [Theory]
        [InlineData("GarnetCluster", RespOrchestratorTopologyKind.GarnetCluster, RespOrchestratorMode.Act)]
        [InlineData("redisreplication", RespOrchestratorTopologyKind.RedisReplication,
            RespOrchestratorMode.ObserveOnly)]
        public void AnExplicitTopologySkipsFlavourDetection(string setting, RespOrchestratorTopologyKind expected,
            RespOrchestratorMode mode)
        {
            var detection = RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                ConfiguredEndpointCount = 1,
                TopologySetting = setting,
                Nodes = [Node(GarnetStandaloneServer)]
            });

            detection.Kind.Should().Be(expected);
            detection.Mode.Should().Be(mode);
        }

        [Theory]
        [InlineData("GarnetCluster")]
        [InlineData("RedisReplication")]
        public void AnExplicitTopologyNeverSkipsTheSentinelCheck(string setting)
        {
            var indicated = RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                ConfiguredEndpointCount = 3,
                TopologySetting = setting,
                Nodes = [Node(RedisStandaloneServer, externalManager: true)]
            });
            var named = RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                ConfiguredEndpointCount = 3,
                TopologySetting = setting,
                ServiceName = "redis-master"
            });

            indicated.Mode.Should().Be(RespOrchestratorMode.Refused);
            named.Mode.Should().Be(RespOrchestratorMode.Refused);
        }

        [Fact]
        public void GarbageNeverThrows()
        {
            var garbage = new[]
                { null, "", "ERR nope", ":::\n\0", "redis_mode:cluster", "redis_version:\nredis_mode:" };

            foreach (var text in garbage)
            {
                ServerInfoParser.TryParse(text, out var server).Should().BeFalse();
                server.Should().BeNull();
            }

            RespTopologyDetector.Detect(null).Kind.Should().Be(RespOrchestratorTopologyKind.Unknown);
            RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                ConfiguredEndpointCount = -1,
                ServiceName = null,
                TopologySetting = null,
                Nodes = null
            }).Kind.Should().Be(RespOrchestratorTopologyKind.Unknown);
            RespTopologyDetector.Detect(new RespTopologyDetectionFacts
            {
                Nodes = [null, new RespNodeDetectionFacts { KnownNodes = null, Server = new RespServerInfo() }]
            }).Kind.Should().Be(RespOrchestratorTopologyKind.Unknown);
        }
    }
}