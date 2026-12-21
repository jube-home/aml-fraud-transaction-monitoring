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
        "One item of a CaseWorkflowChecklist. ShowSql, ValidateSql and SlaMinutes are each optional. Joins CaseWorkflowChecklist by CaseWorkflowChecklistGuid on Guid.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowChecklistItem")]
    [TableIndex("IX_CaseWorkflowChecklistItem_CaseWorkflowChecklistGuid_Deleted",
        ["CaseWorkflowChecklistGuid", "Deleted"])]
    [TableIndex("IX_CaseWorkflowChecklistItem_Guid", ["Guid"])]
    public class CaseWorkflowChecklistItem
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
        [ColumnComment("Guid of the checklist that carries the item.")]
        [Key(2)]
        public Guid CaseWorkflowChecklistGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Ordering of the item within its checklist; a lower number is listed first. Ties are broken by Name.")]
        [Key(4)]
        public int? Priority { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A single SELECT that returns one boolean; the item is shown on the case only while it is true. It applies only while EnableShow is 1 and is retained when EnableShow is 0. It may use the bound parameters @Id, the case id, and @CaseKeyValue. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as not shown.")]
        [Key(5)]
        public string ShowSql { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A single SELECT that returns one boolean; the item can be ticked only while it is true. It applies only while EnableValidation is 1 and is retained when EnableValidation is 0. Same parameters and limits as ShowSql; any failure counts as a failed validation.")]
        [Key(6)]
        public string ValidateSql { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional text shown to the investigator when ValidateSql fails, in place of the standard message. Applies only while EnableValidation is 1 and is retained when it is 0.")]
        [Key(7)]
        public string ValidateMessage { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from SlaInterval and SlaValue on every write; kept for queries. Optional. Minutes allowed from the moment the item is shown on a case to its being ticked; the item is shown in red once breached. Blank means no SLA.")]
        [Key(8)]
        public int? SlaMinutes { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(9)]
        public byte? Active { get; set; }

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
        public int? Version { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(18)]
        public int? ImportId { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Switch for the show condition: 1 evaluates ShowSql to decide whether the item is shown on a case, 0 means the item is always shown and ShowSql is not run. Turning it off retains ShowSql so it can be switched back on.")]
        [Key(20)]
        public byte? EnableShow { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Switch for the validation condition: 1 runs ValidateSql when the item is ticked, 0 means the item can always be ticked and ValidateSql is not run. Turning it off retains ValidateSql and ValidateMessage so they can be switched back on.")]
        [Key(21)]
        public byte? EnableValidation { get; set; }

        [Association(ThisKey = "CaseWorkflowChecklistGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(19)]
        public CaseWorkflowChecklist CaseWorkflowChecklist { get; set; }

        [NotColumn] [IgnoreMember] public int CaseWorkflowId { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow Checklist Item is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(22)]
        public string Description { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the checklist item SLA: n minutes, h hours, d days. Read with SlaValue.")]
        [Key(23)]
        public string SlaInterval { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many SlaInterval units the checklist item SLA lasts. Null means no SLA.")]
        [Key(24)]
        public int? SlaValue { get; set; }
    }
}