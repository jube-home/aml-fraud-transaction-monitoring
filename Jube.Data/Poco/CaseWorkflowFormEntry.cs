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
        "One completed form against one case, with the submitted payload. The individual field values are broken out into CaseWorkflowFormEntryValue.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowFormEntry")]
    [ForeignKeyConstraint("FK_CaseWorkflowFormEntry_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [TableIndex("IX_CaseWorkflowFormEntry_CaseId", ["CaseId"])]
    [TableIndex("IX_CaseWorkflowFormEntry_CaseKey_CaseKeyValue", ["CaseKey", "CaseKeyValue"])]
    public class CaseWorkflowFormEntry
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string CreatedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string CaseKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? CaseId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? CaseWorkflowFormId { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CaseKeyValue { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(8)]
        public Case Case { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The SQL of the form as it was when the entry was completed, or null for an entry completed before forms were drawn from SQL.")]
        [Key(20)]
        public string Sql { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The template text of the form as it was when the entry was completed, so the entry can be drawn exactly as it was completed.")]
        [Key(21)]
        public string Template { get; set; }

        [Column(Order = 11)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The rows the form's SQL returned for the case at the moment the entry was completed, as a JSON array of objects keyed by column name. The submitted values are in CaseWorkflowFormEntryValue.")]
        [DataType(DataType.BinaryJson)]
        [Key(22)]
        public string Rows { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string Payload { get; set; }
    }
}