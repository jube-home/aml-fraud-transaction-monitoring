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
        "The individual entries one counter removal batch expired, with the decrement applied and the count that remained.")]
    [PrimaryKeyConstraint("PK_CacheTtlCounterEntryRemovalBatchEntry")]
    [ForeignKeyConstraint("FK_CacheTtlCounterEntryRemovalBatchEntry_CacheTtlCounterEntryRe",
        ["CacheTtlCounterEntryRemovalBatchId"], "CacheTtlCounterEntryRemovalBatch", ["Id"])]
    [TableIndex("IX_CacheTtlCounterEntryRemovalBatchEntry_CacheTtlCounterEntryRe",
        ["CacheTtlCounterEntryRemovalBatchId"])]
    public class CacheTtlCounterEntryRemovalBatchEntry
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("bigint")]
        [NotNull]
        [Key(1)]
        public long CacheTtlCounterEntryRemovalBatchId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? ReferenceDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Value { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double DecrementCount { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double RevisedCount { get; set; }
    }
}