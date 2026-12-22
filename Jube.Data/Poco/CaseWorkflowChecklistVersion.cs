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
        "The earlier state of a CaseWorkflowChecklist recorded each time it is updated; the live row is in CaseWorkflowChecklist.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowChecklistVersion")]
    [TableIndex("IX_CaseWorkflowChecklistVersion_CaseWorkflowChecklistId", ["CaseWorkflowChecklistId"])]
    public class CaseWorkflowChecklistVersion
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
        [ColumnComment("The row this earlier state belongs to, matching CaseWorkflowChecklist.Id.")]
        [Key(1)]
        public int? CaseWorkflowChecklistId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Guid of the Case Workflow Status that carries the checklist.")]
        [Key(3)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Ordering of the checklist among the checklists of its status; a lower number is listed first, as for CaseWorkflowStatus. Ties are broken by Name.")]
        [Key(5)]
        public int? Priority { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(6)]
        public byte? Active { get; set; }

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
        public int? Version { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(15)]
        public int? ImportId { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Case Workflow Checklist carried at the moment this superseded version was copied out of the live row in CaseWorkflowChecklist.")]
        [Key(16)]
        public string Description { get; set; }
    }
}