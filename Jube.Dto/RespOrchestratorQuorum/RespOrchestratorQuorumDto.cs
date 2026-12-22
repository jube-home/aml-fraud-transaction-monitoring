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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.RespOrchestratorQuorum
{
    [GridEndpoint("RespOrchestratorQuorum", Title = "RESP orchestrator quorum", DefaultSort = "createdDate")]
    [GridFilter(Param = "modeId", Label = "Mode", Choices = ["1=Act", "2=ObserveOnly", "3=Idle", "4=Refused"])]
    [GridFilter(Param = "redundancyId", Label = "Redundancy",
        Choices = ["1=Full", "2=Degraded", "3=None", "4=NoPrimary"])]
    [GridFilter(Param = "quorumStateId", Label = "Quorum state", Choices = ["1=Healthy", "2=Degraded", "3=Lost"])]
    [GridSearch(Label = "Instance, cluster, endpoint contains")]
    [MessagePackObject]
    public sealed record RespOrchestratorQuorumDto(
        [property: Key(0)]
        [property: Description("Server assigned identifier of the row.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("UTC. When the instance evaluated what this row records.")]
        [property: ListColumn(Order = 10, Title = "Created Date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property: Description("Host name of the instance that took the sample.")]
        [property: ListColumn(Order = 20)]
        string Instance,
        [property: Key(3)]
        [property: Description("The orchestrator cluster name that scopes the keys in etcd.")]
        [property: ListColumn(Order = 30)]
        string ClusterName,
        [property: Key(4)]
        [property: Description("True when the orchestrator is switched on for the instance.")]
        [property: ListColumn(Order = 40)]
        bool? Enabled,
        [property: Key(5)]
        [property:
            Description(
                "Enumeration (RespOrchestratorTopologyKind): 0 Unknown, 1 Single node, 2 Garnet cluster, 3 Garnet standalone, 4 RESP replication, 5 Sentinel managed, 6 Redis Cluster. What the instance detected the store to be.")]
        [property: ListColumn(Hidden = true)]
        int TopologyKindId,
        [property: Key(6)]
        [property:
            Description(
                "Name of TopologyKindId: Unknown, SingleNode, GarnetCluster, GarnetStandalone, RedisReplication, SentinelManaged, RedisCluster.")]
        [property: ListColumn(Order = 50, Title = "Topology")]
        string TopologyKindName,
        [property: Key(7)]
        [property:
            Description(
                "Enumeration (RespOrchestratorMode): 1 Act, 2 Observe only, 3 Idle, 4 Refused. What the orchestrator does with that store.")]
        [property: ListColumn(Hidden = true)]
        int ModeId,
        [property: Key(8)]
        [property: Description("Name of ModeId: Act, ObserveOnly, Idle, Refused.")]
        [property: ListColumn(Order = 60, Title = "Mode")]
        string ModeName,
        [property: Key(9)]
        [property: Description("True when this instance holds the leader key.")]
        [property: ListColumn(Order = 70)]
        bool? IsLeader,
        [property: Key(10)]
        [property: Description("Host name of the instance this one sees as leader. Empty when it sees none.")]
        [property: ListColumn(Order = 80)]
        string LeaderInstance,
        [property: Key(11)]
        [property:
            Description(
                "The leadership term, the etcd create revision of the leader key. Empty when there is no leader.")]
        [property: ListColumn(Order = 90, Format = GridFormat.Integer)]
        long? Term,
        [property: Key(12)]
        [property:
            Description("True when this instance completed a keepalive or a transaction with etcd recently enough.")]
        [property: ListColumn(Order = 100)]
        bool? EtcdReachable,
        [property: Key(13)]
        [property: Description("How many etcd members this instance resolved.")]
        [property: ListColumn(Order = 110, Title = "Etcd Members Configured", Format = GridFormat.Integer)]
        int? EtcdMembersConfigured,
        [property: Key(14)]
        [property: Description("How many of those members answered their health check as healthy.")]
        [property: ListColumn(Order = 120, Format = GridFormat.Integer)]
        int? EtcdMembersHealthy,
        [property: Key(15)]
        [property:
            Description("True when more than half of the etcd members are healthy and this instance reached etcd.")]
        [property: ListColumn(Order = 130)]
        bool? EtcdQuorumMet,
        [property: Key(16)]
        [property: Description("How many instances are in the roster, the denominator of the observer quorum.")]
        [property: ListColumn(Order = 140, Format = GridFormat.Integer)]
        int? ObserverRoster,
        [property: Key(17)]
        [property: Description("How many instances in the roster have a present observation.")]
        [property: ListColumn(Order = 150, Format = GridFormat.Integer)]
        int? ObserversLive,
        [property: Key(18)]
        [property: Description("How many observers must report the primary unreachable before a failover.")]
        [property: ListColumn(Order = 160, Format = GridFormat.Integer)]
        int? ObserverQuorumRequired,
        [property: Key(19)]
        [property:
            Description(
                "Enumeration (RespOrchestratorQuorumBasis): 1 Roster (a majority of the roster), 2 Degraded (unanimity of the instances still live). How the required number was reached.")]
        [property: ListColumn(Hidden = true)]
        int ObserverQuorumBasisId,
        [property: Key(20)]
        [property: Description("Name of ObserverQuorumBasisId: Roster, Degraded.")]
        [property: ListColumn(Order = 170, Title = "Observer Quorum Basis")]
        string ObserverQuorumBasisName,
        [property: Key(21)]
        [property: Description("True when enough observers are live to decide that the primary is unreachable.")]
        [property: ListColumn(Order = 180)]
        bool? ObserverQuorumMet,
        [property: Key(22)]
        [property: Description("How many observers report the primary as unreachable.")]
        [property: ListColumn(Order = 190, Title = "Observers Reporting Unreachable", Format = GridFormat.Integer)]
        int? ObserversReportingPrimaryUnreachable,
        [property: Key(23)]
        [property: Description("Host and port of the primary recorded in the orchestrator state.")]
        [property: ListColumn(Order = 200)]
        string PrimaryEndpoint,
        [property: Key(24)]
        [property:
            Description("True when this instance reached the primary and it answered with the recorded identity.")]
        [property: ListColumn(Order = 210)]
        bool? PrimaryReachable,
        [property: Key(25)]
        [property:
            Description(
                "Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence held that the primary is dead. Empty while the primary is reachable.")]
        [property: ListColumn(Hidden = true)]
        int? EvidenceId,
        [property: Key(26)]
        [property: Description("Name of EvidenceId: Hard, Silent. Empty when there is none.")]
        [property: ListColumn(Order = 220, Title = "Evidence")]
        string? EvidenceName,
        [property: Key(27)]
        [property: Description("How many store nodes the connection string names.")]
        [property: ListColumn(Order = 230, Format = GridFormat.Integer)]
        int? NodesConfigured,
        [property: Key(28)]
        [property: Description("How many of those nodes this instance reached.")]
        [property: ListColumn(Order = 240, Format = GridFormat.Integer)]
        int? NodesReachable,
        [property: Key(29)]
        [property: Description("How many replicas are attached to the primary with their link up.")]
        [property: ListColumn(Order = 250, Format = GridFormat.Integer)]
        int? ReplicasAttached,
        [property: Key(30)]
        [property:
            Description(
                "Enumeration (RespOrchestratorRedundancy): 1 Full, 2 Degraded, 3 None, 4 No primary. How much redundancy the store has.")]
        [property: ListColumn(Hidden = true)]
        int RedundancyId,
        [property: Key(31)]
        [property: Description("Name of RedundancyId: Full, Degraded, None, NoPrimary.")]
        [property: ListColumn(Order = 260, Title = "Redundancy")]
        string RedundancyName,
        [property: Key(32)]
        [property:
            Description(
                "The largest lag of a replica behind the primary, primary offset less replica offset. Empty when there is no replica to measure.")]
        [property: ListColumn(Order = 270, Title = "Maximum Replica Lag", Unit = "B", Format = GridFormat.Integer)]
        long? MaximumReplicaLagBytes,
        [property: Key(33)]
        [property:
            Description(
                "Host and port of the replica that would be promoted if the primary died now. Empty when there is no candidate.")]
        [property: ListColumn(Order = 280)]
        string CandidateEndpoint,
        [property: Key(34)]
        [property:
            Description(
                "Enumeration (RespOrchestratorQuorumState): 1 Healthy, 2 Degraded, 3 Lost. The worst state of any party.")]
        [property: ListColumn(Hidden = true)]
        int QuorumStateId,
        [property: Key(35)]
        [property: Description("Name of QuorumStateId: Healthy, Degraded, Lost.")]
        [property: ListColumn(Order = 290, Title = "Quorum State")]
        string QuorumStateName);
}