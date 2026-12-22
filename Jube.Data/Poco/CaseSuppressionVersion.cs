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
        "The earlier state of a CaseSuppression recorded each time it is updated; the live row is in CaseSuppression.")]
    [PrimaryKeyConstraint("PK_CaseSuppressionVersion")]
    [ForeignKeyConstraint("FK_CaseSuppressionVersion_CaseSuppressionId_CaseSuppression_Id", ["CaseSuppressionId"],
        "CaseSuppression", ["Id"])]
    [TableIndex("IX_CaseSuppressionVersion_CaseSuppressionId", ["CaseSuppressionId"])]
    public class CaseSuppressionVersion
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
        [NotNull]
        [ColumnComment("The request this earlier state belongs to.")]
        [Key(1)]
        public int CaseSuppressionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case the request was made from; tenant and role visibility follow the case.")]
        [Key(2)]
        public int CaseId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Copied from the case.")]
        [Key(3)]
        public string CaseKey { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Copied from the case.")]
        [Key(4)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The name of the request XPath (flagged Enable Override) the suppression matches on, for example an IP address field.")]
        [Key(5)]
        public string OverrideKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The value of the override key, resolved by the server from the case journal, never supplied freely by the browser.")]
        [Key(6)]
        public string OverrideKeyValue { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "How the key was chosen. 1 CaseKey (the case key and value of the case itself), 2 Transaction (a value picked from the distinct values of the case key journal).")]
        [Key(7)]
        public int PathId { get; set; } = 1;

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Why, required. Pre-filled by the interface from facts, editable.")]
        [Key(8)]
        public string Reason { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment(
            "When the override created on approval is removed by the engine. Required and in the future when requested. Requests do not lapse.")]
        [Key(9)]
        public DateTime ExpiryDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Where the request is. 1 Pending (awaiting approval, no engine effect), 2 Approved (applied), 3 Rejected (a version ended by a rejection), 4 Retracted (withdrawn by the maker). Whether an approved request has since expired or been removed is resolved against the override rows, not stored.")]
        [Key(10)]
        public int StateId { get; set; } = 1;

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Who raised it. 1 User (a person through the Decide Suppress lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.")]
        [Key(11)]
        public int SourceId { get; set; } = 1;

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("Increases each time the maker resubmits; each version has its own approvals.")]
        [Key(12)]
        public int Version { get; set; } = 1;

        [Column(Order = 14)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Transactions in the case key journal (and merged lanes) that carried the value when the request was made.")]
        [Key(13)]
        public int CountInCase { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("Earliest of those transactions.")]
        [Key(14)]
        public DateTime? FirstSeenDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("Latest of those transactions.")]
        [Key(15)]
        public DateTime? LastSeenDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("2")]
        [ColumnComment(
            "Whether the wider count could be made. 1 Counted, 2 NotIndexed (the archive index for the key was not ready, the wider impact was unknown).")]
        [Key(16)]
        public int WiderCountStateId { get; set; } = 2;

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Transactions in the model archive carrying the value, capped; null when not counted.")]
        [Key(17)]
        public int? WiderTransactions { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Distinct case keys among those transactions, capped; null when not counted.")]
        [Key(18)]
        public int? WiderKeys { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the wider count stopped at its cap and the true figure is higher.")]
        [Key(19)]
        public byte WiderCapped { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(20)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The maker. For AskJooby, the user it acted for.")]
        [Key(21)]
        public string CreatedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(22)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string UpdatedUser { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the request was approved or rejected (UTC). Null while it is undecided.")]
        [Key(24)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The user whose decision last moved the request: the approver, the rejecter or the retracting maker.")]
        [Key(25)]
        public string DecidedUser { get; set; }
    }
}