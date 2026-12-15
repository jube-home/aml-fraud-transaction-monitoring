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
        "One row for each stay of a case in a Case Workflow Status: when it entered the status, why, who moved it, and when and why it left, with the time spent. The row still open (no exit) is the status the case is in now; at most one row per case is open. It is what makes service levels measurable, as the time taken to move between statuses cannot be recovered from the case itself, and it feeds the cumulative flow, bottleneck and status dwell analysis. Written when a case is created, changes status, is escalated, is closed or is reopened.")]
    [PrimaryKeyConstraint("PK_CaseStatusTransition")]
    [ForeignKeyConstraint("FK_CaseStatusTransition_CaseId_Case_Id", ["CaseId"], "Case", ["Id"],
        OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseStatusTransition_CaseId_EnteredDate", ["CaseId", "EnteredDate"])]
    [TableIndex("IX_CaseStatusTransition_CaseId_Open", ["CaseId"], Unique = true, Predicate = "\"ExitedDate\" IS NULL")]
    [TableIndex("IX_CaseStatusTransition_ExitedDate", ["ExitedDate"], Predicate = "\"ExitedDate\" IS NOT NULL")]
    [TableIndex("IX_CaseStatusTransition_Workflow_Status_Entered",
        ["CaseWorkflowGuid", "CaseWorkflowStatusGuid", "EnteredDate"])]
    public class CaseStatusTransition
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the stay.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case; the stays are removed with the case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The Case Workflow of the case, repeated here so stays can be analysed per workflow without joining the case.")]
        [Key(2)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The Case Workflow Status the case entered and stayed in.")]
        [Key(3)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("The status the case came from; null when the case was created in this status.")]
        [Key(4)]
        public Guid? PreviousCaseWorkflowStatusGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Why the case entered the status. 1 Created, 2 Status changed (by a person or an agent), 3 Reopened (a closed case was reopened into this status), 4 Escalated (the engine moved it to a higher priority status when another activation fired).")]
        [Key(5)]
        public byte EnterReasonId { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the case entered the status (UTC).")]
        [Key(6)]
        public DateTime EnteredDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user who moved the case into the status; null when the engine did.")]
        [Key(7)]
        public string EnteredUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Why the case left the status. 1 Moved to another status, 2 Closed. Null while the case is still in the status.")]
        [Key(8)]
        public byte? ExitReasonId { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the case left the status (UTC); null while it is still there.")]
        [Key(9)]
        public DateTime? ExitedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The user who moved or closed the case out of the status; null when the engine did or the case is still there.")]
        [Key(10)]
        public string ExitedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Seconds spent in the status, set when the case leaves it; null while the case is still there.")]
        [Key(11)]
        public int? DurationSeconds { get; set; }
    }
}