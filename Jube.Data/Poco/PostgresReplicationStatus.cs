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
        "A sample of one replication connection: where the replica has got to, how far behind it is at each stage, and whether it is synchronous.")]
    [PrimaryKeyConstraint("PK_PostgresReplicationStatus")]
    [TableIndex("IX_PostgresReplicationStatus_ApplicationName_Trgm", ["(lower(\"ApplicationName\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_PostgresReplicationStatus_ClientAddress_Trgm", ["(lower(\"ClientAddress\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_PostgresReplicationStatus_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_PostgresReplicationStatus_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_PostgresReplicationStatus_State_Trgm", ["(lower(\"State\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PostgresReplicationStatus_SyncState_Trgm", ["(lower(\"SyncState\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PostgresReplicationStatus_UserName_Trgm", ["(lower(\"UserName\")) gin_trgm_ops"], Method = "gin")]
    public class PostgresReplicationStatus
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
        public int? Pid { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string UserName { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string ApplicationName { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(5)]
        public string ClientAddress { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(6)]
        public string State { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(7)]
        public string SentLsn { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(8)]
        public string WriteLsn { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(9)]
        public string FlushLsn { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(10)]
        public string ReplayLsn { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(11)]
        public double? WriteLagSeconds { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(12)]
        public double? FlushLagSeconds { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(13)]
        public double? ReplayLagSeconds { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(14)]
        public string SyncState { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? SyncPriority { get; set; }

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
    }
}