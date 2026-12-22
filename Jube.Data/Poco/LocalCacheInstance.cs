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
        "The in process local cache held by one engine instance, with how it filled at startup and its current size against the managed heap.")]
    [PrimaryKeyConstraint("PK_LocalCacheInstance")]
    public class LocalCacheInstance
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Instance { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(4)]
        public byte? Fill { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? FillStartedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? FillCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? FillBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(8)]
        public byte? Filled { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? FillEndedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? Bytes { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? Count { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(13)]
        public long? HeapSizeBytes { get; set; }

        [Column(Order = 14)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? TotalCommittedBytes { get; set; }
    }
}