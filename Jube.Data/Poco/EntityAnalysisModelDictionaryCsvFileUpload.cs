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
    [TableComment("One upload of a CSV file into a dictionary, recording how many records and errors it produced.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelDictionaryCsvFileUpload")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelDictionaryCsvFileUpload_EntityAnalysisMod",
        ["EntityAnalysisModelDictionaryId"], "EntityAnalysisModelDictionary", ["Id"])]
    public class EntityAnalysisModelDictionaryCsvFileUpload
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
        public string FileName { get; set; }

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
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int Records { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int Errors { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long Length { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int Version { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int InheritedId { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Association(ThisKey = "EntityAnalysisModelDictionaryId", OtherKey = "Id",
            CanBeNull = true)]
        [Key(13)]
        public EntityAnalysisModelDictionary EntityAnalysisModelDictionary { get; set; }
    }
}