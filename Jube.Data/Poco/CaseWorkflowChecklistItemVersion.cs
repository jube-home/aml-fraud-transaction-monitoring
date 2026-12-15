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
        "The earlier state of a CaseWorkflowChecklistItem recorded each time it is updated; the live row is in CaseWorkflowChecklistItem.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowChecklistItemVersion")]
    [TableIndex("IX_CaseWorkflowChecklistItemVersion_CaseWorkflowChecklistItemId", ["CaseWorkflowChecklistItemId"])]
    public class CaseWorkflowChecklistItemVersion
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
        [ColumnComment("The row this earlier state belongs to, matching CaseWorkflowChecklistItem.Id.")]
        [Key(1)]
        public int? CaseWorkflowChecklistItemId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Guid of the checklist that carries the item.")]
        [Key(3)]
        public Guid CaseWorkflowChecklistGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Ordering of the item within its checklist; a lower number is listed first. Ties are broken by Name.")]
        [Key(5)]
        public int? Priority { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A single SELECT that returns one boolean; the item is shown on the case only while it is true. It applies only while EnableShow is 1 and is retained when EnableShow is 0. It may use the bound parameters @Id, the case id, and @CaseKeyValue. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as not shown.")]
        [Key(6)]
        public string ShowSql { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A single SELECT that returns one boolean; the item can be ticked only while it is true. It applies only while EnableValidation is 1 and is retained when EnableValidation is 0. Same parameters and limits as ShowSql; any failure counts as a failed validation.")]
        [Key(7)]
        public string ValidateSql { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional text shown to the investigator when ValidateSql fails, in place of the standard message. Applies only while EnableValidation is 1 and is retained when it is 0.")]
        [Key(8)]
        public string ValidateMessage { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Optional. Minutes allowed from the moment the item is shown on a case to its being ticked; the item is shown in red once breached. Blank means no SLA.")]
        [Key(9)]
        public int? SlaMinutes { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(10)]
        public byte? Active { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string UpdatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? Deleted { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string DeletedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? Version { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(19)]
        public int? ImportId { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The EnableShow switch of the earlier version of the item.")]
        [Key(20)]
        public byte? EnableShow { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The EnableValidation switch of the earlier version of the item.")]
        [Key(21)]
        public byte? EnableValidation { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Case Workflow Checklist Item carried at the moment this superseded version was copied out of the live row in CaseWorkflowChecklistItem.")]
        [Key(22)]
        public string Description { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowChecklistItem.SlaInterval.")]
        [Key(23)]
        public string SlaInterval { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowChecklistItem.SlaValue.")]
        [Key(24)]
        public int? SlaValue { get; set; }
    }
}