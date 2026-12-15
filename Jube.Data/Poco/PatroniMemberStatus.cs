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
        "A sample of one Patroni member: its role and state, its timeline, its replication lag, and whether it is waiting on a restart.")]
    [PrimaryKeyConstraint("PK_PatroniMemberStatus")]
    [TableIndex("IX_PatroniMemberStatus_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_PatroniMemberStatus_Host_Trgm", ["(lower(\"Host\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniMemberStatus_Name_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniMemberStatus_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_PatroniMemberStatus_Role_Trgm", ["(lower(\"Role\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniMemberStatus_Scope_Trgm", ["(lower(\"Scope\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniMemberStatus_State_Trgm", ["(lower(\"State\")) gin_trgm_ops"], Method = "gin")]
    public class PatroniMemberStatus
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
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string Host { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? Port { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string ApiUrl { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(6)]
        public string Role { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(7)]
        public string State { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? TimelineId { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? LagBytes { get; set; }

        [Column(Order = 11)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(10)]
        public bool? PendingRestart { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(11)]
        public string PatroniVersion { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(12)]
        public string Scope { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? PostgresServerVersion { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(14)]
        public string DatabaseSystemIdentifier { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? XlogLocationBytes { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? ReceivedLocationBytes { get; set; }

        [Column(Order = 18)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(17)]
        public bool? ReplayPaused { get; set; }

        [Column(Order = 19)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(18)]
        public bool? ClusterUnlocked { get; set; }

        [Column(Order = 20)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(19)]
        public bool? SyncStandby { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(20)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(21)]
        public string Instance { get; set; }
    }
}