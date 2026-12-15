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
    [TableComment("One key and value pair in a dictionary, optionally expiring at DeleteExpiryDate.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelDictionaryKvp")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictiona",
        ["EntityAnalysisModelDictionaryId"], "EntityAnalysisModelDictionary", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelDictionaryKvp_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictiona",
        ["EntityAnalysisModelDictionaryId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelDictionaryKvp_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModelDictionaryKvp_ImportId", ["ImportId"])]
    [TableIndex("UX_EntityAnalysisModelDictionaryKvp_Live", ["EntityAnalysisModelDictionaryId", "KvpKey"],
        Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class EntityAnalysisModelDictionaryKvp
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
        public int? EntityAnalysisModelDictionaryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string KvpKey { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? KvpValue { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column("CreatedUser", Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(6)]
        public byte? Deleted { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? InheritedId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? Version { get; set; }

        [Association(ThisKey = "EntityAnalysisModelDictionaryId", OtherKey = "Id",
            CanBeNull = true)]
        [Key(11)]
        public EntityAnalysisModelDictionary EntityAnalysisModelDictionary { get; set; }

        [Column(Order = 14)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(12)]
        public Guid Guid { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string UpdatedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? ImportId { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? DeleteExpiryDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [IgnoreMember]
        public byte? Locked { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [IgnoreMember]
        public byte? Active { get; set; }
    }
}