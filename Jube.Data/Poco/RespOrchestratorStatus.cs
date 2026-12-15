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
        "A sample of one store node as the leader saw it: its role, whether it answered, its generation, replication offset, lag behind the primary and primary link. Written by the leader only, one row per node per sample interval.")]
    [PrimaryKeyConstraint("PK_RespOrchestratorStatus")]
    [TableIndex("IX_RespOrchestratorStatus_ClusterName_Trgm", ["(lower(\"ClusterName\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorStatus_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespOrchestratorStatus_Instance", ["Instance"])]
    [TableIndex("IX_RespOrchestratorStatus_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorStatus_NodeEndpoint_Trgm", ["(lower(\"NodeEndpoint\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorStatus_NodeKey_Trgm", ["(lower(\"NodeKey\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorStatus_RoleId", ["RoleId"])]
    public class RespOrchestratorStatus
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
        [ColumnComment("UTC. When the node was sampled.")]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host name of the leader instance that took the sample.")]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("The orchestrator cluster name that scopes the keys in etcd.")]
        [Key(3)]
        public string ClusterName { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The leadership term of the instance that took the sample.")]
        [Key(4)]
        public long? Term { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host and port of the store node.")]
        [Key(5)]
        public string NodeEndpoint { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The identity of the node: its cluster node id on a Garnet cluster, otherwise its endpoint.")]
        [Key(6)]
        public string NodeKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorNodeRole): 1 Primary, 2 Replica, 3 Unassigned, 4 Unreachable. The role of the node.")]
        [Key(7)]
        public int? RoleId { get; set; }

        [Column(Order = 9)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when the node answered.")]
        [Key(8)]
        public bool? Reachable { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The configuration epoch of the node on a Garnet cluster. Empty where the store has none.")]
        [Key(9)]
        public long? Generation { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The replication offset of the node.")]
        [Key(10)]
        public long? ReplicationOffset { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "How far the node is behind the primary, primary offset less its own. Empty for the primary and for a node that cannot be measured.")]
        [Key(11)]
        public long? LagBytes { get; set; }

        [Column(Order = 13)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment(
            "For a replica, true when it reports its link to the primary as up. Empty for a node that is not a replica.")]
        [Key(12)]
        public bool? PrimaryLinkUp { get; set; }
    }
}