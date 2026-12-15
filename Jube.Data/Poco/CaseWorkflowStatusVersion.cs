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
        "Audit history for CaseWorkflowStatus. On update the superseded CaseWorkflowStatus row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowStatusId points back at the live row. See CaseWorkflowStatus for what the columns mean.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowStatusVersion")]
    [TableIndex("IX_CaseWorkflowStatusVersion_CaseWorkflowStatusId", ["CaseWorkflowStatusId"])]
    public class CaseWorkflowStatusVersion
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
        public int? CaseWorkflowStatusId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? CaseWorkflowId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Version { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string ForeColor { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string BackColor { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? EnableHttpEndpoint { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string HttpEndpoint { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(18)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(19)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.")]
        [Key(20)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public string NotificationDestination { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string NotificationSubject { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string NotificationBody { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(24)]
        public byte? Priority { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Version history copy of CaseWorkflowStatus.OutcomeId. 0 Not an outcome, 1 Confirmed, 2 Not confirmed.")]
        [Key(25)]
        public byte OutcomeId { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowStatus.MaxDwellMinutes.")]
        [Key(26)]
        public int? MaxDwellMinutes { get; set; }

        [Column(Order = 29)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowStatus.EscalationTriggerId.")]
        [Key(27)]
        public byte? EscalationTriggerId { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowStatus.EscalationThreshold.")]
        [Key(28)]
        public int? EscalationThreshold { get; set; }

        [Column(Order = 31)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowStatus.EscalationTargetCaseWorkflowStatusGuid.")]
        [Key(29)]
        public Guid? EscalationTargetCaseWorkflowStatusGuid { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Version history copy of CaseWorkflowStatus.EscalationReleaseLock.")]
        [Key(30)]
        public byte EscalationReleaseLock { get; set; }

        [Column(Order = 33)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The value of Sql at the time the version was recorded.")]
        [Key(31)]
        public string Sql { get; set; }

        [Column(Order = 34)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Case Workflow Status carried at the moment this superseded version was copied out of the live row in CaseWorkflowStatus.")]
        [Key(32)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 26)]
        [ColumnType("uuid")]
        [Nullable]
        [IgnoreMember]
        public Guid? Guid { get; set; }

        [Column(Order = 35)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowStatus.MaxDwellInterval.")]
        [Key(33)]
        public string MaxDwellInterval { get; set; }

        [Column(Order = 36)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflowStatus.MaxDwellValue.")]
        [Key(34)]
        public int? MaxDwellValue { get; set; }
    }
}