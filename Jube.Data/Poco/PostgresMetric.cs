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
        "A sample of the Postgres instance as a whole: connections, transaction and row throughput, cache hit ratio, deadlocks, temporary file use, replication lag and database size. This is the starting point for a database health question.")]
    [PrimaryKeyConstraint("PK_PostgresMetric")]
    [TableIndex("IX_PostgresMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_PostgresMetric_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    public class PostgresMetric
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
        public int? ActiveConnections { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public long? TransactionsCommitted { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? TransactionsRolledBack { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? BlocksRead { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? BlocksHit { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? CacheHitRatioPercent { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? RowsReturned { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? RowsFetched { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? RowsInserted { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(12)]
        public long? RowsUpdated { get; set; }

        [Column(Order = 14)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(13)]
        public long? RowsDeleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? Deadlocks { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? TempFilesCreated { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? TempBytesWritten { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? Conflicts { get; set; }

        [Column(Order = 19)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(18)]
        public bool? IsInRecovery { get; set; }

        [Column(Order = 20)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(19)]
        public double? ReplicationLagSeconds { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? ReplicaCount { get; set; }

        [Column(Order = 22)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(21)]
        public long? DatabaseSizeBytes { get; set; }

        [Column(Order = 23)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(22)]
        public double? LongestRunningQuerySeconds { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? WaitingBackends { get; set; }

        [Column(Order = 25)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(24)]
        public long? WalBytesGenerated { get; set; }
    }
}