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
    [TableComment("Files attached to a case, with the bytes in Object.")]
    [PrimaryKeyConstraint("PK_CaseFile")]
    [ForeignKeyConstraint("FK_CaseFile_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [ForeignKeyConstraint("FK_CaseFile_CaseNoteId_CaseNote_Id", ["CaseNoteId"], "CaseNote", ["Id"])]
    [ForeignKeyConstraint("FK_CaseFile_CaseResearchId_CaseResearch_Id", ["CaseResearchId"], "CaseResearch", ["Id"])]
    [CheckConstraint("CK_CaseFile_ExactlyOneParent", "num_nonnulls(\"CaseNoteId\", \"CaseResearchId\") = 1")]
    [TableIndex("IX_CaseFile_CaseId", ["CaseId"])]
    [TableIndex("IX_CaseFile_CaseKey_CaseKeyValue", ["CaseKey", "CaseKeyValue"])]
    [TableIndex("IX_CaseFile_CaseNoteId", ["CaseNoteId"])]
    [TableIndex("IX_CaseFile_CaseResearchId", ["CaseResearchId"])]
    public class CaseFile
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 9)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(1)]
        public byte[] Object { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string ContentType { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Extension { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long Size { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CaseKey { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [Key(10)]
        public int? CaseId { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string DeletedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(13)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The CaseNote the file is attached to. Exactly one of CaseNoteId and CaseResearchId is set, enforced by a check constraint.")]
        [Key(15)]
        public int? CaseNoteId { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The CaseResearch the file is attached to. Exactly one of CaseNoteId and CaseResearchId is set, enforced by a check constraint.")]
        [Key(16)]
        public int? CaseResearchId { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Lower-case hex SHA-256 of Object, set on upload from the graph capture change onwards; null for older files.")]
        [Key(17)]
        public string Hash { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(14)]
        public Case Case { get; set; }
    }
}