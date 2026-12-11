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
using Jube.Cache.Orchestrator.Models;
using Jube.Cache.Orchestrator.Topology;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class ReplicationInfoParserTests
    {
        private const string GarnetPrimary =
            "# Replication\r\nrole:master\r\nconnected_slaves:1\r\nmaster_failover_state:no-failover\r\n" +
            "master_repl_offset:160\r\nsecond_repl_offset:9223372036854775807\r\nlast_failover_state:no-failover\r\n" +
            "slave0:ip=172.22.0.3,port=6379,state=online,offset=160,lag=0,sequenceNumber=0\r\n";

        private const string GarnetReplicaOfADeadPrimary =
            "# Replication\r\nrole:slave\r\nconnected_slaves:0\r\nmaster_failover_state:no-failover\r\n" +
            "master_repl_offset:160\r\nlast_failover_state:no-failover\r\nmaster_host:172.22.0.2\r\n" +
            "master_port:6379\r\nmaster_link_status:down\r\n";

        private const string GarnetStandalone =
            "# Replication\r\nrole:master\r\nconnected_slaves:0\r\nmaster_failover_state:no-failover\r\n" +
            "master_repl_offset:N/A\r\n";

        private const string RedisReplica =
            "# Replication\r\nrole:slave\r\nmaster_host:redis1\r\nmaster_port:6379\r\nmaster_link_status:up\r\n" +
            "slave_read_repl_offset:52\r\nslave_repl_offset:50\r\nconnected_slaves:0\r\n" +
            "master_failover_state:no-failover\r\nmaster_repl_offset:64\r\n";

        [Fact]
        public void ParsesAGarnetPrimary()
        {
            ReplicationInfoParser.TryParse(GarnetPrimary, out var replication).Should().BeTrue();

            replication.IsPrimary.Should().BeTrue();
            replication.ConnectedReplicas.Should().Be(1);
            replication.ReplicationOffset.Should().Be(160);
            replication.PrimaryLinkUp.Should().BeNull();
            replication.PrimaryEndpoint.Should().BeNull();
            replication.PromotionState.Should().Be(RespPromotionState.None);
        }

        [Fact]
        public void ParsesAGarnetReplicaWithItsLinkDown()
        {
            ReplicationInfoParser.TryParse(GarnetReplicaOfADeadPrimary, out var replication).Should().BeTrue();

            replication.IsPrimary.Should().BeFalse();
            replication.PrimaryLinkUp.Should().BeFalse();
            replication.ReplicationOffset.Should().Be(160);
            replication.PrimaryEndpoint.Should().Be(new RespNodeEndpoint("172.22.0.2", 6379));
        }

        [Fact]
        public void ARedisReplicaReportsItsOwnOffset()
        {
            ReplicationInfoParser.TryParse(RedisReplica, out var replication).Should().BeTrue();

            replication.ReplicationOffset.Should().Be(50);
            replication.PrimaryLinkUp.Should().BeTrue();
            replication.PrimaryEndpoint.Should().Be(new RespNodeEndpoint("redis1", 6379));
        }

        [Fact]
        public void AnUnavailableOffsetIsAbsent()
        {
            ReplicationInfoParser.TryParse(GarnetStandalone, out var replication).Should().BeTrue();

            replication.ReplicationOffset.Should().BeNull();
            replication.ConnectedReplicas.Should().Be(0);
        }

        [Theory]
        [InlineData("no-failover", "no-failover", RespPromotionState.None)]
        [InlineData("no-failover", "begin-failover", RespPromotionState.InProgress)]
        [InlineData("no-failover", "taking-over-as-primary", RespPromotionState.InProgress)]
        [InlineData("waiting-for-sync", "failover-completed", RespPromotionState.InProgress)]
        [InlineData("failover-in-progress", "no-failover", RespPromotionState.InProgress)]
        [InlineData("no-failover", "failover-completed", RespPromotionState.Completed)]
        [InlineData("no-failover", "failover-aborted", RespPromotionState.Aborted)]
        [InlineData("something-new", "something-else", RespPromotionState.None)]
        public void ReadsThePromotionState(string current, string last, RespPromotionState expected)
        {
            ReplicationInfoParser.TryParse(
                    $"role:slave\nmaster_failover_state:{current}\nlast_failover_state:{last}", out var replication)
                .Should().BeTrue();

            replication.PromotionState.Should().Be(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("ERR unknown command")]
        [InlineData("role:sentinel")]
        [InlineData(":::\n#\nrole")]
        public void GarbageIsRejected(string info)
        {
            ReplicationInfoParser.TryParse(info, out var replication).Should().BeFalse();

            replication.Should().BeNull();
        }

        [Fact]
        public void UnreadableValuesAreAbsent()
        {
            ReplicationInfoParser.TryParse(
                    "role:slave\nconnected_slaves:many\nmaster_repl_offset:-1\nmaster_port:999999\n" +
                    "master_host:x\nmaster_link_status:perhaps", out var replication)
                .Should().BeTrue();

            replication.ConnectedReplicas.Should().Be(0);
            replication.ReplicationOffset.Should().BeNull();
            replication.PrimaryEndpoint.Should().BeNull();
            replication.PrimaryLinkUp.Should().BeNull();
        }

        [Theory]
        [InlineData("# Keyspace\r\ndb0:keys=1,expires=0,avg_ttl=0\r\n", true)]
        [InlineData("# Keyspace\r\ndb0:keys=0,expires=0\r\ndb3:keys=7,expires=0,avg_ttl=0,subexpiry=0\r\n", true)]
        [InlineData("# Keyspace\r\ndb0:keys=0,expires=0,avg_ttl=0\r\n", false)]
        [InlineData("# Keyspace\r\n", false)]
        public void ReadsWhetherANodeHoldsKeys(string info, bool expected)
        {
            KeyspaceInfoParser.TryParse(info, out var holdsKeys).Should().BeTrue();

            holdsKeys.Should().Be(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("ERR unknown command")]
        [InlineData("db0:nonsense")]
        public void AnUnreadableKeyspaceIsNotTakenAsEmpty(string info)
        {
            KeyspaceInfoParser.TryParse(info, out _).Should().BeFalse();
        }
    }
}
