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
    [TableComment("One value in a list, optionally expiring at DeleteExpiryDate.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelListValue")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelListValue_EntityAnalysisModelListId_Entit",
        ["EntityAnalysisModelListId"], "EntityAnalysisModelList", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelListValue_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelListValue_EntityAnalysisModelListId_Delet",
        ["EntityAnalysisModelListId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelListValue_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModelListValue_ImportId", ["ImportId"])]
    [TableIndex("UX_EntityAnalysisModelListValue_Live", ["EntityAnalysisModelListId", "ListValue"], Unique = true,
        Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class EntityAnalysisModelListValue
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
        public int? EntityAnalysisModelListId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string ListValue { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(5)]
        public byte? Deleted { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string DeletedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? InheritedId { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? Version { get; set; }

        [Association(ThisKey = "EntityAnalysisModelListId", OtherKey = "Id", CanBeNull = true)]
        [Key(10)]
        public EntityAnalysisModelList EntityAnalysisModelList { get; set; }

        [Column(Order = 11)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(11)]
        public Guid Guid { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string UpdatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? ImportId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeleteExpiryDate { get; set; }
    }
}