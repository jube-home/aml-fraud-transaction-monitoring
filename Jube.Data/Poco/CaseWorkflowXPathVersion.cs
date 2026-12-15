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
        "Audit history for CaseWorkflowXPath. On update the superseded CaseWorkflowXPath row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowXPathId points back at the live row. See CaseWorkflowXPath for what the columns mean.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowXPathVersion")]
    [ForeignKeyConstraint("FK_CaseWorkflowXPathVersion_CaseWorkflowXPathId_CaseWorkflowXPa", ["CaseWorkflowXPathId"],
        "CaseWorkflowXPath", ["Id"])]
    [TableIndex("IX_CaseWorkflowXPathVersion_CaseWorkflowXPathId", ["CaseWorkflowXPathId"])]
    public class CaseWorkflowXPathVersion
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
        public int? CaseWorkflowXPathId { get; set; }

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

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string XPath { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(5)]
        public byte? Active { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(6)]
        public byte? Locked { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string UpdatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string DeletedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? InheritedId { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? Version { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? ConditionalRegularExpressionFormatting { get; set; }

        [Column(Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string ConditionalFormatForeColor { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string ConditionalFormatBackColor { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string RegularExpression { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public byte? ForeRowColorScope { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public byte? BackRowColorScope { get; set; }

        [Column(Order = 23)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(22)]
        public byte? Drill { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string BoldLineFormatForeColor { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(24)]
        public string BoldLineFormatBackColor { get; set; }

        [Column(Order = 26)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(25)]
        public byte? BoldLineMatched { get; set; }

        [Column(Order = 27)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(26)]
        public Guid Guid { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Version history copy of CaseWorkflowXPath.RoleId.")]
        [Key(27)]
        public byte RoleId { get; set; }

        [Column(Order = 29)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Version history copy of CaseWorkflowXPath.Segment.")]
        [Key(28)]
        public byte Segment { get; set; }

        [Column(Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The SourceKindId of the earlier version.")]
        [Key(29)]
        public byte? SourceKindId { get; set; }

        [Column(Order = 31)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("The SourceGuid of the earlier version.")]
        [Key(30)]
        public Guid? SourceGuid { get; set; }

        [Column(Order = 35)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Case Workflow X Path carried at the moment this superseded version was copied out of the live row in CaseWorkflowXPath.")]
        [Key(31)]
        public string Description { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The SourceMemberId of the earlier version.")]
        [Key(32)]
        public byte SourceMemberId { get; set; }

        [Column(Order = 33)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The CompositionKindId of the earlier version.")]
        [Key(33)]
        public byte CompositionKindId { get; set; }

        [Column(Order = 34)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [ColumnComment("The Composition of the earlier version.")]
        [Key(34)]
        public string Composition { get; set; }
    }
}