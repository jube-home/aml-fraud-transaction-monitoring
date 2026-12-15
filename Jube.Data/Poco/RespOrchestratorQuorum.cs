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
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "What one instance could see of every party to a RESP failover at one moment: etcd, the observers, the replicas of the primary and the redundancy of the store. One row per instance per sample interval and one at once when a quorum state of that instance changes, written by every instance whether or not it is the leader.")]
    [PrimaryKeyConstraint("PK_RespOrchestratorQuorum")]
    [TableIndex("IX_RespOrchestratorQuorum_ClusterName_Trgm", ["(lower(\"ClusterName\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorQuorum_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespOrchestratorQuorum_EvidenceId", ["EvidenceId"])]
    [TableIndex("IX_RespOrchestratorQuorum_Instance", ["Instance"])]
    [TableIndex("IX_RespOrchestratorQuorum_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorQuorum_LeaderInstance_Trgm", ["(lower(\"LeaderInstance\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorQuorum_ModeId", ["ModeId"])]
    [TableIndex("IX_RespOrchestratorQuorum_ObserverQuorumBasisId", ["ObserverQuorumBasisId"])]
    [TableIndex("IX_RespOrchestratorQuorum_PrimaryEndpoint_Trgm", ["(lower(\"PrimaryEndpoint\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorQuorum_QuorumStateId", ["QuorumStateId"])]
    [TableIndex("IX_RespOrchestratorQuorum_RedundancyId", ["RedundancyId"])]
    [TableIndex("IX_RespOrchestratorQuorum_TopologyKindId", ["TopologyKindId"])]
    public class RespOrchestratorQuorum
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server assigned identifier of the row.")]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the instance evaluated what this row records.")]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host name of the instance that took the sample.")]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("The orchestrator cluster name that scopes the keys in etcd.")]
        [Key(3)]
        public string ClusterName { get; set; }

        [Column(Order = 5)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when the orchestrator is switched on for the instance.")]
        [Key(4)]
        public bool? Enabled { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorTopologyKind): 0 Unknown, 1 Single node, 2 Garnet cluster, 3 Garnet standalone, 4 RESP replication, 5 Sentinel managed, 6 Redis Cluster. What the instance detected the store to be.")]
        [Key(5)]
        public int? TopologyKindId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorMode): 1 Act, 2 Observe only, 3 Idle, 4 Refused. What the orchestrator does with that store.")]
        [Key(6)]
        public int? ModeId { get; set; }

        [Column(Order = 8)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when this instance holds the leader key.")]
        [Key(7)]
        public bool? IsLeader { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host name of the instance this one sees as leader. Empty when it sees none.")]
        [Key(8)]
        public string LeaderInstance { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "The leadership term, the etcd create revision of the leader key. Empty when there is no leader.")]
        [Key(9)]
        public long? Term { get; set; }

        [Column(Order = 11)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when this instance completed a keepalive or a transaction with etcd recently enough.")]
        [Key(10)]
        public bool? EtcdReachable { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many etcd members this instance resolved.")]
        [Key(11)]
        public int? EtcdMembersConfigured { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many of those members answered their health check as healthy.")]
        [Key(12)]
        public int? EtcdMembersHealthy { get; set; }

        [Column(Order = 14)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when more than half of the etcd members are healthy and this instance reached etcd.")]
        [Key(13)]
        public bool? EtcdQuorumMet { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many instances are in the roster, the denominator of the observer quorum.")]
        [Key(14)]
        public int? ObserverRoster { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many instances in the roster have a present observation.")]
        [Key(15)]
        public int? ObserversLive { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many observers must report the primary unreachable before a failover.")]
        [Key(16)]
        public int? ObserverQuorumRequired { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorQuorumBasis): 1 Roster (a majority of the roster), 2 Degraded (unanimity of the instances still live). How the required number was reached.")]
        [Key(17)]
        public int? ObserverQuorumBasisId { get; set; }

        [Column(Order = 19)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when enough observers are live to decide that the primary is unreachable.")]
        [Key(18)]
        public bool? ObserverQuorumMet { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many observers report the primary as unreachable.")]
        [Key(19)]
        public int? ObserversReportingPrimaryUnreachable { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host and port of the primary recorded in the orchestrator state.")]
        [Key(20)]
        public string PrimaryEndpoint { get; set; }

        [Column(Order = 22)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when this instance reached the primary and it answered with the recorded identity.")]
        [Key(21)]
        public bool? PrimaryReachable { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence held that the primary is dead. Empty while the primary is reachable.")]
        [Key(22)]
        public int? EvidenceId { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many store nodes the connection string names.")]
        [Key(23)]
        public int? NodesConfigured { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many of those nodes this instance reached.")]
        [Key(24)]
        public int? NodesReachable { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many replicas are attached to the primary with their link up.")]
        [Key(25)]
        public int? ReplicasAttached { get; set; }

        [Column(Order = 27)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorRedundancy): 1 Full, 2 Degraded, 3 None, 4 No primary. How much redundancy the store has.")]
        [Key(26)]
        public int? RedundancyId { get; set; }

        [Column(Order = 28)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "The largest lag of a replica behind the primary, primary offset less replica offset. Empty when there is no replica to measure.")]
        [Key(27)]
        public long? MaximumReplicaLagBytes { get; set; }

        [Column(Order = 29)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "Host and port of the replica that would be promoted if the primary died now. Empty when there is no candidate.")]
        [Key(28)]
        public string CandidateEndpoint { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorQuorumState): 1 Healthy, 2 Degraded, 3 Lost. The worst state of any party.")]
        [Key(29)]
        public int? QuorumStateId { get; set; }
    }
}