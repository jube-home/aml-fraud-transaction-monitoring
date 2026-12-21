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
        "A named checklist carried by one CaseWorkflowStatus; different statuses carry different checklists. Every item that is shown on a case in that status must be ticked before the case can leave the status or be closed. Joins CaseWorkflowStatus by CaseWorkflowStatusGuid on Guid rather than on Id so that a configuration export carries the checklist with the status.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowChecklist")]
    [TableIndex("IX_CaseWorkflowChecklist_CaseWorkflowStatusGuid_Deleted", ["CaseWorkflowStatusGuid", "Deleted"])]
    [TableIndex("IX_CaseWorkflowChecklist_Guid", ["Guid"])]
    public class CaseWorkflowChecklist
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
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Guid of the Case Workflow Status that carries the checklist.")]
        [Key(2)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Ordering of the checklist among the checklists of its status; a lower number is listed first, as for CaseWorkflowStatus. Ties are broken by Name.")]
        [Key(4)]
        public int? Priority { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(5)]
        public byte? Active { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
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

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Version { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(14)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "CaseWorkflowStatusGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(15)]
        public CaseWorkflowStatus CaseWorkflowStatus { get; set; }

        [NotColumn] [IgnoreMember] public int CaseWorkflowId { get; set; }

        [NotColumn] [IgnoreMember] public int CaseWorkflowStatusId { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow Checklist is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(16)]
        public string Description { get; set; }
    }
}