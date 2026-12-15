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
        "The individual dated entries behind a time to live counter, which is what allows the counter to be decremented as entries age out rather than recalculated.")]
    [PrimaryKeyConstraint("PK_CacheTtlCounterEntry")]
    [TableIndex("IX_CacheTtlCounterEntry_Truncated_CreatedDate",
        ["EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "CreatedDate"])]
    [TableIndex("IX_CacheTtlCounterEntry_Truncated_ReferenceDate",
        ["EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "ReferenceDate"])]
    [TableIndex("IX_CacheTtlCounterEntry_Truncated_ReferenceDate_Value",
        ["EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "DataValue", "ReferenceDate"],
        Unique = true, Include = ["Value"])]
    public class CacheTtlCounterEntry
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
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string DataName { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string DataValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? EntityAnalysisModelTtlCounterId { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? ReferenceDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [Key(7)]
        public int Value { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(8)]
        public DateTime UpdatedDate { get; set; }
    }
}