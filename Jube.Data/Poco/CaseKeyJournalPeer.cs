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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "How the case keys of a Case Workflow compare with one another on each numeric field of the Case Key Journal, so that a key can be read against its peers as well as against its own history. One row per workflow, case key, field and segment, holding the distribution of the median of the field for each case key in the window. It is rebuilt by the jobs server from the Archive; until it has been, the journal says peers are not available. Each rebuild updates the row for a workflow, case key, field and segment in place, or adds it, and marks as deleted any row it did not rebuild, so that a distribution that no longer qualifies stops being used without being removed. Rows are never edited by hand.")]
    [PrimaryKeyConstraint("PK_CaseKeyJournalPeer")]
    [TableIndex("IX_CaseKeyJournalPeer_Workflow_Field_Segment",
        ["CaseWorkflowGuid", "CaseKey", "Field", "(COALESCE(\"Segment\", ''))"], Unique = true)]
    public class CaseKeyJournalPeer
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the peer distribution.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The Case Workflow whose model scored the transactions, matching Guid on CaseWorkflow.")]
        [Key(1)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The payload field whose values are the case keys being compared, such as AccountId. A workflow can have several, and each is compared only with the others of its own kind.")]
        [Key(2)]
        public string CaseKey { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The journal column the distribution is of, named as the Case Key Journal names it, such as Amount or abstraction:Volume.")]
        [Key(3)]
        public string Field { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The value of the workflow's segment field (a Case Workflow XPath with Segment set) that the peers share, such as a customer tier. Null for all keys of the workflow.")]
        [Key(4)]
        public string Segment { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "How many case keys the distribution is of. A distribution is only stored for at least 20 keys.")]
        [Key(5)]
        public int KeyCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How many transactions those keys had in the window.")]
        [Key(6)]
        public int RowCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Median, across the keys, of each key's median value of the field.")]
        [Key(7)]
        public double Median { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment(
            "Robust spread of the key medians: the scaled median absolute deviation, falling back to the interquartile range and then the standard deviation. A key is scored against it as a robust z-score.")]
        [Key(8)]
        public double Scale { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("First quartile of the key medians.")]
        [Key(9)]
        public double Q1 { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Third quartile of the key medians.")]
        [Key(10)]
        public double Q3 { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Smallest key median.")]
        [Key(11)]
        public double Minimum { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Largest key median.")]
        [Key(12)]
        public double Maximum { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Mean of the key medians.")]
        [Key(13)]
        public double Mean { get; set; }

        [Column(Order = 15)]
        [ColumnType("jsonb")]
        [NotNull]
        [ColumnComment(
            "Histogram of the key medians as a JSON array of objects with From, To and Count, used to place a key as a percentile of its peers.")]
        [DataType(DataType.BinaryJson)]
        [Key(14)]
        public string Bins { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How many days of transactions the distribution was built from.")]
        [Key(15)]
        public int WindowDays { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the distribution was built (UTC).")]
        [Key(16)]
        public DateTime ComputedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the last rebuild did not produce this distribution, for example because fewer than 20 keys now have the field; the journal ignores it. A later rebuild that produces it again sets this back to 0.")]
        [Key(17)]
        public byte Deleted { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the distribution was marked deleted (UTC), null while it is in use.")]
        [Key(18)]
        public DateTime? DeletedDate { get; set; }
    }
}