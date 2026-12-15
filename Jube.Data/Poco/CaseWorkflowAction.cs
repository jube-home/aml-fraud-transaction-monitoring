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
        "An action a user may record against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it is used.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowAction")]
    [ForeignKeyConstraint("FK_CaseWorkflowAction_CaseWorkflowId_CaseWorkflow_Id", ["CaseWorkflowId"], "CaseWorkflow",
        ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflowAction_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_CaseWorkflowAction_CaseWorkflowId_Deleted", ["CaseWorkflowId", "Deleted"])]
    [TableIndex("IX_CaseWorkflowAction_Guid", ["Guid"])]
    [TableIndex("IX_CaseWorkflowAction_ImportId", ["ImportId"])]
    [TableIndex("UX_CaseWorkflowAction_CaseWorkflowId_Name", ["CaseWorkflowId", "(lower(\"Name\"))"], Unique = true,
        Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class CaseWorkflowAction
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column("CaseWorkflowId", Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? CaseWorkflowId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public byte? Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(4)]
        public byte? Locked { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string UpdatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(9)]
        public byte? Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? InheritedId { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Version { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(14)]
        public byte? EnableHttpEndpoint { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string HttpEndpoint { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.")]
        [Key(16)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(17)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.")]
        [Key(18)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string NotificationDestination { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public string NotificationSubject { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public string NotificationBody { get; set; }

        [Association(ThisKey = "CaseWorkflowId", OtherKey = "Id", CanBeNull = true)]
        [Key(22)]
        public CaseWorkflow CaseWorkflow { get; set; }

        [Column(Order = 23)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(23)]
        public Guid Guid { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "CaseWorkflowActionGuid", CanBeNull = false)]
        [Key(25)]
        public CaseWorkflowActionRole CaseWorkflowActionRole { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.")]
        [Key(26)]
        public string Sql { get; set; }

        [Column(Order = 26)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow Action is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(27)]
        public string Description { get; set; }
    }
}