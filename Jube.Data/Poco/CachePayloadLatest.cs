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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The most recent payload per entry key value for a model, which is what a rule reads when it needs only the latest state of an entity rather than its history.")]
    [PrimaryKeyConstraint("PK_CachePayloadLatest")]
    [TableIndex("IX_CachePayloadLatest_EntityAnalysisModelId_EntryKey_EntryKeyVa",
        ["EntityAnalysisModelId", "EntryKey", "EntryKeyValue"], Unique = true)]
    [TableIndex("IX_CachePayloadLatest_EntityAnalysisModelId_EntryKey_UpdatedDat",
        ["EntityAnalysisModelId", "EntryKey", "UpdatedDate DESC"])]
    public class CachePayloadLatest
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
        [Nullable]
        [Key(1)]
        public long? EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(2)]
        public string Json { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(3)]
        public Guid? EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string EntryKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string EntryKeyValue { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? ReferenceDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? Counter { get; set; }
    }
}