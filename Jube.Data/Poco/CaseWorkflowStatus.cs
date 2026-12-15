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
        "A status a case in this workflow may hold, with the colours it is painted in and its ordering priority, optionally calling an HTTP endpoint and sending a notification when a case moves into it.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowStatus")]
    [ForeignKeyConstraint("FK_CaseWorkflowStatus_CaseWorkflowId_CaseWorkflow_Id", ["CaseWorkflowId"], "CaseWorkflow",
        ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflowStatus_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_CaseWorkflowStatus_CaseWorkflowId_Deleted", ["CaseWorkflowId", "Deleted"])]
    [TableIndex("IX_CaseWorkflowStatus_Guid", ["Guid"])]
    [TableIndex("IX_CaseWorkflowStatus_ImportId", ["ImportId"])]
    public class CaseWorkflowStatus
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

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(4)]
        public byte? Locked { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(9)]
        public byte? Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? Version { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string ForeColor { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string BackColor { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? EnableHttpEndpoint { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string HttpEndpoint { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(17)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(18)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.")]
        [Key(19)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public string NotificationDestination { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public string NotificationSubject { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string NotificationBody { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(23)]
        public byte? Priority { get; set; }

        [Association(ThisKey = "CaseWorkflowId", OtherKey = "Id", CanBeNull = true)]
        [Key(24)]
        public CaseWorkflow CaseWorkflow { get; set; }

        [Column(Order = 26)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(25)]
        public Guid Guid { get; set; }

        [Column(Order = 27)]
        [ColumnType("integer")]
        [Nullable]
        [Key(26)]
        public int? ImportId { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "What closing a case in this status says about the alert. 0 Not an outcome (the case is still in progress or the status says nothing about the alert), 1 Confirmed (the alert was real, a true positive), 2 Not confirmed (a false positive). Closed cases in a Confirmed or Not confirmed status are the outcomes the case risk likelihood is calibrated against; suspend-bypass closures are never counted.")]
        [Key(29)]
        public byte OutcomeId { get; set; }

        [Column(Order = 29)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from MaxDwellInterval and MaxDwellValue on every write; kept for queries. Service level: the most minutes a case may stay in this status before it counts as overdue there. Null means no target.")]
        [Key(30)]
        public int? MaxDwellMinutes { get; set; }

        [Column(Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Escalation automation: what makes an open case in this status move on by itself. 1 Time in status reaches EscalationThreshold minutes, 2 Case is older than the workflow resolution target, 3 Case lane is at or more urgent than lane EscalationThreshold (1 Live money, 2 Mandatory, 3 Deadline near), 4 Case Priority is at or above EscalationThreshold, 5 The case diary deadline has passed. Null means no automatic escalation.")]
        [Key(31)]
        public byte? EscalationTriggerId { get; set; }

        [Column(Order = 31)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Escalation automation: the minutes, lane or Priority that EscalationTriggerId compares against. Unused by triggers 2 and 5.")]
        [Key(32)]
        public int? EscalationThreshold { get; set; }

        [Column(Order = 32)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "Escalation automation: the status of the same workflow the case moves to. Its priority must be stronger than this status (a lower Priority number), so that automatic escalation can never loop.")]
        [Key(33)]
        public Guid? EscalationTargetCaseWorkflowStatusGuid { get; set; }

        [Column(Order = 33)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Escalation automation: 1 releases the lock held on the case when it moves, so that another analyst may take it. 0 leaves the lock as it is.")]
        [Key(34)]
        public byte EscalationReleaseLock { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "CaseWorkflowStatusGuid", CanBeNull = false)]
        [Key(28)]
        public CaseWorkflowStatusRole CaseWorkflowStatusRole { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.")]
        [Key(35)]
        public string Sql { get; set; }

        [Column(Order = 35)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow Status is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(36)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [IgnoreMember]
        public int? InheritedId { get; set; }

        [Column(Order = 36)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the longest stay in the status: n minutes, h hours, d days. Read with MaxDwellValue.")]
        [Key(37)]
        public string MaxDwellInterval { get; set; }

        [Column(Order = 37)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many MaxDwellInterval units the longest stay in the status lasts. Null means no target.")]
        [Key(38)]
        public int? MaxDwellValue { get; set; }
    }
}