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
        "Audit history for CaseWorkflowFilter. On update the superseded CaseWorkflowFilter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowFilterId points back at the live row. See CaseWorkflowFilter for what the columns mean.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowFilterVersion")]
    [ForeignKeyConstraint("FK_CaseWorkflowFilterVersion_CaseWorkflowFilterId_CaseWorkflowF", ["CaseWorkflowFilterId"],
        "CaseWorkflowFilter", ["Id"])]
    [TableIndex("IX_CaseWorkflowFilterVersion_CaseWorkflowFilterId", ["CaseWorkflowFilterId"])]
    public class CaseWorkflowFilterVersion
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
        public int? CaseWorkflowFilterId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? CaseWorkflowId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string FilterJson { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string FilterSql { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string SelectJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string FilterTokens { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(8)]
        public byte? Active { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(9)]
        public byte? Locked { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }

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

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(14)]
        public byte? Deleted { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string DeletedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? InheritedId { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? Version { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [Key(19)]
        public int? VisualisationRegistryId { get; set; }

        [Column(Order = 21)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(20)]
        public Guid Guid { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Case Workflow Filter carried at the moment this superseded version was copied out of the live row in CaseWorkflowFilter.")]
        [Key(21)]
        public string Description { get; set; }
    }
}