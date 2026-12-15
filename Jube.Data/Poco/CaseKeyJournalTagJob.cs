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
        "A request to add Tags to, and remove Tags from, every transaction that matches a view of the Case Key Journal, which is more than the journal shows at once. The jobs server works through the matching transactions in batches as the user who asked, so tenant, workflow, case lock and allowed Tag checks all apply, and records progress here so that the journal can show it. An undo is a job of its own that restores the Tags each changed transaction had, recorded in CaseKeyJournalTagJobRow.")]
    [PrimaryKeyConstraint("PK_CaseKeyJournalTagJob")]
    [TableIndex("IX_CaseKeyJournalTagJob_FinishedDate", ["FinishedDate"])]
    [TableIndex("IX_CaseKeyJournalTagJob_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_CaseKeyJournalTagJob_State", ["StateId", "Id"])]
    [TableIndex("IX_CaseKeyJournalTagJob_UndoOfGuid", ["UndoOfGuid"], Predicate = "\"UndoOfGuid\" IS NOT NULL")]
    [TableIndex("IX_CaseKeyJournalTagJob_User_Workflow", ["RequestedUser", "CaseWorkflowGuid", "Id DESC"])]
    public class CaseKeyJournalTagJob
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the job.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("Public identity of the job, used to follow its progress.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The Case Workflow whose model scored the transactions.")]
        [Key(2)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who asked, and as whom the job runs.")]
        [Key(3)]
        public string RequestedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 Tag (apply the Tags to add and remove), 2 Undo (restore the Tags recorded by the job named in UndoOfGuid).")]
        [Key(4)]
        public byte KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("1 Queued, 2 Running, 3 Done, 4 Failed (see Error), 5 Cancelled.")]
        [Key(5)]
        public byte StateId { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The payload field of the journal view the job was started from, such as AccountId.")]
        [Key(6)]
        public string CaseKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The value of that field the view was for.")]
        [Key(7)]
        public string KeyValue { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("Start of the window of the view (UTC).")]
        [Key(8)]
        public DateTime FromDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("End of the window of the view (UTC).")]
        [Key(9)]
        public DateTime ToDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the view showed only transactions that raised an activation.")]
        [Key(10)]
        public byte ActivationsOnly { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The least response elevation the view showed.")]
        [Key(11)]
        public double ResponseElevation { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The extra merged keys of the view, as a JSON array of objects with a key and a value, or null.")]
        [Key(12)]
        public string MergeJson { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The Tag names to add, as a JSON array, or null.")]
        [Key(13)]
        public string AddJson { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The Tag names to remove, as a JSON array, or null.")]
        [Key(14)]
        public string RemoveJson { get; set; }

        [Column(Order = 16)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("For an undo, the job whose changes it reverses.")]
        [Key(15)]
        public Guid? UndoOfGuid { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many transactions matched when the job started.")]
        [Key(16)]
        public int Total { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of them have been handled so far.")]
        [Key(17)]
        public int Processed { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many had their Tags changed.")]
        [Key(18)]
        public int Changed { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many were left alone because they are not in the workflow's model any more.")]
        [Key(19)]
        public int Skipped { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many were left alone because their case is locked to another user.")]
        [Key(20)]
        public int Locked { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 once the user has asked for the job to stop; it stops at the end of the batch in hand.")]
        [Key(21)]
        public byte CancelRequested { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Why a failed job failed, null otherwise.")]
        [Key(22)]
        public string Error { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the job was asked for (UTC).")]
        [Key(23)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the jobs server took the job up (UTC).")]
        [Key(24)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 26)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the jobs server last reported progress (UTC). A running job that has not for ten minutes is taken up again by another node.")]
        [Key(25)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 27)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the job reached Done, Failed or Cancelled (UTC).")]
        [Key(26)]
        public DateTime? FinishedDate { get; set; }

        [Column(Order = 28)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The filter on the Archive the user had on when they asked to tag everything matching, as a JSON object of an AND or OR condition and rules, each rule a field of the model, an operator and a value, or a nested group. It is compiled again against the model's fields when the job runs. Null when there was no filter. Only transactions that match it are tagged.")]
        [Key(27)]
        public string FilterJson { get; set; }
    }
}