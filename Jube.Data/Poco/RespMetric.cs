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
        "A sample of the Redis server as a whole: clients, memory against its limit, operations per second, keyspace hits and misses, evictions and expiries, replication offset and persistence state.")]
    [PrimaryKeyConstraint("PK_RespMetric")]
    [TableIndex("IX_RespMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespMetric_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    public class RespMetric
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
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? ConnectedClients { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? BlockedClients { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? UsedMemoryBytes { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? UsedMemoryRssBytes { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? MaxMemoryBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? InstantaneousOpsPerSecond { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? TotalCommandsProcessed { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? TotalConnectionsReceived { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? KeyspaceHits { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(12)]
        public long? KeyspaceMisses { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(13)]
        public double? HitRatePercent { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? EvictedKeys { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? ExpiredKeys { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? ConnectedReplicas { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? MasterReplicationOffset { get; set; }

        [Column(Order = 19)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(18)]
        public long? UptimeSeconds { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? TotalKeys { get; set; }

        [Column(Order = 21)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(20)]
        public double? MemoryFragmentationRatio { get; set; }

        [Column(Order = 22)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(21)]
        public long? RdbLastSaveAgeSeconds { get; set; }

        [Column(Order = 23)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(22)]
        public bool? AofEnabled { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(23)]
        public DateTime? LastAofRewriteDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(24)]
        public DateTime? LastBgSaveDate { get; set; }
    }
}