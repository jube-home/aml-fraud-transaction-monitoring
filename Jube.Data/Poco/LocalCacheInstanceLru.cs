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
        "Periodic samples of a local cache's least recently used accounting: what was requested, added, removed, evicted and updated, in both bytes and count.")]
    [PrimaryKeyConstraint("PK_LocalCacheInstanceLru")]
    [ForeignKeyConstraint("FK_LocalCacheInstanceLru_LocalCacheInstanceId_LocalCacheInstanc", ["LocalCacheInstanceId"],
        "LocalCacheInstance", ["Id"])]
    [TableIndex("IX_LocalCacheInstanceLru_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_LocalCacheInstanceLru_LocalCacheInstanceId", ["LocalCacheInstanceId"])]
    public class LocalCacheInstanceLru
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public long? LocalCacheInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? Bytes { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public long? Count { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? RequestBytes { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? RequestCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? AddBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? AddCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? RemoveBytes { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? RemoveCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? EvictionBytes { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(12)]
        public long? EvictionCount { get; set; }

        [Column(Order = 14)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(13)]
        public long? UpdateBytes { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? UpdateCount { get; set; }
    }
}