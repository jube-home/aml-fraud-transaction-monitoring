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
        "A sample of one entity known to Sentinel, whether master, replica or another sentinel, with its link status, quorum and lag.")]
    [PrimaryKeyConstraint("PK_RespSentinelStatus")]
    [TableIndex("IX_RespSentinelStatus_EntityTypeId", ["EntityTypeId"])]
    [TableIndex("IX_RespSentinelStatus_Flags_Trgm", ["(lower(\"Flags\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSentinelStatus_Ip_Trgm", ["(lower(\"Ip\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSentinelStatus_MasterLinkStatus_Trgm", ["(lower(\"MasterLinkStatus\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespSentinelStatus_Name_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSentinelStatus_OccurredDate", ["OccurredDate"])]
    public class RespSentinelStatus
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
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityTypeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(4)]
        public string Ip { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? Port { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(128)")]
        [Nullable]
        [Key(6)]
        public string Flags { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(7)]
        public string MasterLinkStatus { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(8)]
        public string MasterHost { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? MasterPort { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? SlaveReplOffset { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? NumSlaves { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? NumOtherSentinels { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Quorum { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? DownAfterMilliseconds { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(15)]
        public string RunId { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(17)]
        public string Instance { get; set; }

        [Column(Order = 19)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(18)]
        public double? ReplicationLagSeconds { get; set; }
    }
}