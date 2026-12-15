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
        "Audit history for EntityAnalysisModelListValue. On update the superseded EntityAnalysisModelListValue row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelListValueId points back at the live row. See EntityAnalysisModelListValue for what the columns mean.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelListValueVersion")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelListValueVersion_EntityAnalysisModelListV",
        ["EntityAnalysisModelListValueId"], "EntityAnalysisModelListValue", ["Id"])]
    public class EntityAnalysisModelListValueVersion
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
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? EntityAnalysisModelListValueId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelListId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string ListValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(6)]
        public byte? Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string DeletedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? InheritedId { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? Version { get; set; }

        [Column(Order = 12)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(11)]
        public Guid Guid { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeleteExpiryDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}