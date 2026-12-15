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
        "Per key statistics for one local cache: requests, misses, the cost of going remote on a miss, and the subscription and removal activity behind keeping it coherent.")]
    [PrimaryKeyConstraint("PK_LocalCacheInstanceKey")]
    [ForeignKeyConstraint("FK_LocalCacheInstanceKey_LocalCacheInstanceId_LocalCacheInstanc", ["LocalCacheInstanceId"],
        "LocalCacheInstance", ["Id"])]
    [TableIndex("IX_LocalCacheInstanceKey_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_LocalCacheInstanceKey_LocalCacheInstanceId", ["LocalCacheInstanceId"])]
    public class LocalCacheInstanceKey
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
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public int? Requests { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? Misses { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? MissRemoteResponseTime { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? UnpackResponseTime { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? HashSetSubscriptions { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? HashRemove { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? HashRemoveMiss { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? HashRemoveSubscription { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? HashRemoveSubscriptionMiss { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? DualMiss { get; set; }
    }
}