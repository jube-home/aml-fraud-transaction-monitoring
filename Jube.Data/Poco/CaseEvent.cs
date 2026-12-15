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
        "The audit trail of a case: one row per thing that happened to it, with the before and after values where the event records a change. CaseEventTypeId says what happened.")]
    [PrimaryKeyConstraint("PK_CaseEvent")]
    [ForeignKeyConstraint("FK_CaseEvent_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [TableIndex("IX_CaseEvent_CaseId_Id", ["CaseId", "Id"])]
    [TableIndex("IX_CaseEvent_CaseKey_CaseKeyValue", ["CaseKey", "CaseKeyValue"])]
    [TableIndex("IX_CaseEvent_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_CaseEvent_Type_CreatedDate", ["CaseEventTypeId", "CreatedDate"],
        Include = ["CaseId", "CreatedUser"])]
    public class CaseEvent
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
        [ColumnComment(
            "What happened to the case. 1=Automatic Unlock, 2=Skim Case, 3=Automatic Lock, 4=Full Case Fetch, 5=Closed, 6=Manual Lock, 7=Diary (set, or its type changed; After holds the diary type), 8=Workflow Change, 9=Status Change, 10=Diary Date Change, 11=Rating Change, 12=Suspend Closed, 13=Suspend Open, 14=Allocate Lock, 15=Process Expired Case, 16=Peek (the case summary was read without taking the lock), 17=Automatic Escalation (the escalation rule of the status moved the case on), 18=Lock Broken (a supervisor released the lock; Before holds the user who held it and After the reason when one was given), 19=Diary Cleared (Before holds the diary type that was cleared), 20=QA Sampled (the case was picked at random for a quality review; After holds the sample rate), 21=Checklist Item Shown, 22=Checklist Item Hidden, 23=Checklist Item Checked, 24=Checklist Item Unchecked, 25=Checklist Gate Blocked, 26=Checklist Gate Overridden, 27=Checklist Gate Bypassed, 28=Checklist Item SLA Breached (for 21 to 28 Before holds the item name and After the Id of the CaseChecklistEvent row with the detail)., 29=Triage Recommended (the triage agent recommended an outcome; After holds the CaseStatusOutcome id, 0 being inconclusive), 30=Triage Accepted (an analyst accepted the recommendation; Before holds the outcome id), 31=Triage Overridden (an analyst overrode it; Before holds the outcome id and After the reason)., 32=Legal Hold Placed (a supervisor placed the case under legal hold; After holds the reason), 33=Legal Hold Lifted (a supervisor lifted it)., 34=Analyst Assessment Recorded (an analyst recorded their own view of the likelihood; Before holds the CaseAnalystLikelihood id of the view that stood, After the new one), 35=Analyst Assessment Withdrawn (its author withdrew it; Before holds its CaseAnalystLikelihood id)., 36=Case Linked (the case was linked to another case; After holds the other case and the reason), 37=Case Unlinked (the link to another case was removed; Before holds the other case). Anything else renders as Unknown. Before and After carry the old and new values for the change the event records. The time to first view of a case is measured from creation to the first event of type 2, 4 or 16, and the time to ownership to the first event of type 2, 3, 6 or 14.")]
        [Key(1)]
        public int? CaseEventTypeId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Before { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string CreatedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string CaseKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? CaseId { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string After { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string CaseKeyValue { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(9)]
        public Case Case { get; set; }
    }
}