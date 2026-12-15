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
        "A saved filter over the cases of one workflow, held both as the builder's JSON and as the SQL compiled from it, optionally with a visualisation attached.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowFilter")]
    [ForeignKeyConstraint("FK_CaseWorkflowFilter_CaseWorkflowId_CaseWorkflow_Id", ["CaseWorkflowId"], "CaseWorkflow",
        ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflowFilter_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_CaseWorkflowFilter_CaseWorkflowId_Deleted", ["CaseWorkflowId", "Deleted"])]
    [TableIndex("IX_CaseWorkflowFilter_Guid", ["Guid"])]
    [TableIndex("IX_CaseWorkflowFilter_ImportId", ["ImportId"])]
    [TableIndex("UX_CaseWorkflowFilter_CaseWorkflowId_Name", ["CaseWorkflowId", "(lower(\"Name\"))"], Unique = true,
        Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class CaseWorkflowFilter
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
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
        public int? CaseWorkflowId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(3)]
        public string FilterJson { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string FilterSql { get; set; }

        [Column(Order = 6)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(5)]
        public string SelectJson { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string FilterTokens { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(7)]
        public byte? Active { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(8)]
        public byte? Locked { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string UpdatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(13)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? InheritedId { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? Version { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? VisualisationRegistryId { get; set; }

        [Association(ThisKey = "CaseWorkflowId", OtherKey = "Id", CanBeNull = true)]
        [Key(19)]
        public CaseWorkflow CaseWorkflow { get; set; }

        [Column(Order = 20)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(20)]
        public Guid Guid { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "CaseWorkflowFilterGuid", CanBeNull = false)]
        [Key(22)]
        public CaseWorkflowFilterRole CaseWorkflowFilterRole { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow Filter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(23)]
        public string Description { get; set; }
    }
}