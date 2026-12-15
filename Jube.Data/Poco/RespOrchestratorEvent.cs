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
        "What the RESP orchestrator decided and did: leadership, formation, failovers with the estimated loss, attachment of replicas and the loss and return of quorum. Appended by the instance that raised the event.")]
    [PrimaryKeyConstraint("PK_RespOrchestratorEvent")]
    [TableIndex("IX_RespOrchestratorEvent_ClusterName_Trgm", ["(lower(\"ClusterName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_Detail_Trgm", ["(lower(\"Detail\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_EventTypeId", ["EventTypeId"])]
    [TableIndex("IX_RespOrchestratorEvent_EvidenceId", ["EvidenceId"])]
    [TableIndex("IX_RespOrchestratorEvent_Instance", ["Instance"])]
    [TableIndex("IX_RespOrchestratorEvent_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_NewValue_Trgm", ["(lower(\"NewValue\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_NodeEndpoint_Trgm", ["(lower(\"NodeEndpoint\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_NodeKey_Trgm", ["(lower(\"NodeKey\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_RespOrchestratorEvent_PartyId", ["PartyId"])]
    [TableIndex("IX_RespOrchestratorEvent_PreviousValue_Trgm", ["(lower(\"PreviousValue\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespOrchestratorEvent_ReasonId", ["ReasonId"])]
    public class RespOrchestratorEvent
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
        [ColumnComment("UTC. When the event happened.")]
        [Key(1)]
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host name of the instance that raised the event.")]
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
        [ColumnComment("The leadership term at the time. Empty when the instance saw no leader.")]
        [Key(4)]
        public long? Term { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorEventType): 1 Leadership acquired, 2 Leadership lost, 3 Primary adopted, 4 Topology formed, 5 Failover withheld, 6 Failover started, 7 Failover completed, 8 Failover timed out, 9 Ownership restored, 10 Generation hardened, 11 Node met, 12 Node forgotten, 13 Replica attached, 14 Replica lagging, 15 Stale primary demoted, 16 Split ownership, 17 State foreign, 18 Quorum degraded, 19 Quorum lost, 20 Quorum restored, 21 Roster shrunk, 22 External manager detected, 23 Action not converging, 24 Disabled on instance, 25 Primary role lost. What happened.")]
        [Key(5)]
        public int? EventTypeId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Host and port of the store node the event is about. Empty when it is about no node.")]
        [Key(6)]
        public string NodeEndpoint { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The identity of that node.")]
        [Key(7)]
        public string NodeKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The value before the change, such as the previous primary.")]
        [Key(8)]
        public string PreviousValue { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The value after the change, such as the new primary.")]
        [Key(9)]
        public string NewValue { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorWithheldReason): 1 Observer quorum not met, 2 Observers disagree, 3 Confirm window not elapsed, 4 Cooldown, 5 No candidate, 6 Etcd unavailable, 7 Strict quorum, 8 Candidate not synchronised, 9 Abandoned target unsettled. Why a failover was withheld. Empty for other events.")]
        [Key(10)]
        public int? ReasonId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorQuorumParty): 1 Etcd, 2 Observers, 3 Store witnesses, 4 Redundancy, 5 Leader. The quorum party the event is about. Empty for other events.")]
        [Key(11)]
        public int? PartyId { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence that the primary was dead. Empty for other events.")]
        [Key(12)]
        public int? EvidenceId { get; set; }

        [Column(Order = 14)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment("True when the decision was taken on a degraded observer quorum.")]
        [Key(13)]
        public bool? DegradedQuorum { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The replication offset of the replica chosen for promotion.")]
        [Key(14)]
        public long? CandidateOffset { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The last replication offset seen on the primary that failed.")]
        [Key(15)]
        public long? LastPrimaryOffset { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The estimated writes lost by the failover, last primary offset less candidate offset.")]
        [Key(16)]
        public long? EstimatedLossBytes { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(2048)")]
        [Nullable]
        [ColumnComment("Further text about the event.")]
        [Key(17)]
        public string Detail { get; set; }
    }
}