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
        "A sample of one etcd member: its health, its raft state and indexes, proposal counts, fsync and commit latency, and any alarms raised.")]
    [PrimaryKeyConstraint("PK_EtcdMemberStatus")]
    [TableIndex("IX_EtcdMemberStatus_Alarms_Trgm", ["(lower(\"Alarms\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_EtcdMemberStatus_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_EtcdMemberStatus_Endpoint_Trgm", ["(lower(\"Endpoint\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_EtcdMemberStatus_HealthReason_Trgm", ["(lower(\"HealthReason\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_EtcdMemberStatus_Name_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_EtcdMemberStatus_OccurredDate", ["OccurredDate"])]
    public class EtcdMemberStatus
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string Endpoint { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(3)]
        public string MemberId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(5)]
        public string PeerUrls { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(6)]
        public string ClientUrls { get; set; }

        [Column(Order = 8)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(7)]
        public bool? IsLearner { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(8)]
        public string Version { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(9)]
        public string ClusterVersion { get; set; }

        [Column(Order = 11)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(10)]
        public bool? HealthOk { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string HealthReason { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(12)]
        public string LeaderId { get; set; }

        [Column(Order = 14)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(13)]
        public bool? IsLeader { get; set; }

        [Column(Order = 15)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(14)]
        public bool? HasLeader { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? LeaderChangesTotal { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? DbSizeBytes { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? DbSizeInUseBytes { get; set; }

        [Column(Order = 19)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(18)]
        public long? RaftIndex { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? RaftTerm { get; set; }

        [Column(Order = 21)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(20)]
        public long? RaftAppliedIndex { get; set; }

        [Column(Order = 22)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(21)]
        public long? ProposalsCommittedTotal { get; set; }

        [Column(Order = 23)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(22)]
        public long? ProposalsAppliedTotal { get; set; }

        [Column(Order = 24)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(23)]
        public long? ProposalsPendingCount { get; set; }

        [Column(Order = 25)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(24)]
        public long? ProposalsFailedTotal { get; set; }

        [Column(Order = 26)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(25)]
        public double? WalFsyncAvgMicroseconds { get; set; }

        [Column(Order = 27)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(26)]
        public double? BackendCommitAvgMicroseconds { get; set; }

        [Column(Order = 28)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(27)]
        public long? SlowApplyTotal { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(28)]
        public long? SlowReadIndexesTotal { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [Key(29)]
        public int? AlarmCount { get; set; }

        [Column(Order = 31)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(30)]
        public string Alarms { get; set; }

        [Column(Order = 32)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(31)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 33)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(32)]
        public string Instance { get; set; }
    }
}