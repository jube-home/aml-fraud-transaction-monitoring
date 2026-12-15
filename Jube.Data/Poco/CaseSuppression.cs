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
        "A request, made from a case, to suppress or force an override key and value on models and activation rules. Nothing reaches the engine until enough different people have approved it; approval applies it through the override services in one transaction. The override tables are untouched until then. Not a kind of note and not an extension of the override tables.")]
    [PrimaryKeyConstraint("PK_CaseSuppression")]
    [ForeignKeyConstraint("FK_CaseSuppression_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [TableIndex("IX_CaseSuppression_CaseId", ["CaseId"])]
    [TableIndex("IX_CaseSuppression_CaseKey_CaseKeyValue", ["CaseKey", "CaseKeyValue"])]
    [TableIndex("IX_CaseSuppression_StateId_CreatedDate", ["StateId", "CreatedDate"])]
    public class CaseSuppression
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
        [ColumnComment("The case the request was made from; tenant and role visibility follow the case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Copied from the case.")]
        [Key(2)]
        public string CaseKey { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Copied from the case.")]
        [Key(3)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The name of the request XPath (flagged Enable Override) the suppression matches on, for example an IP address field.")]
        [Key(4)]
        public string OverrideKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The value of the override key, resolved by the server from the case journal, never supplied freely by the browser.")]
        [Key(5)]
        public string OverrideKeyValue { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "How the key was chosen. 1 CaseKey (the case key and value of the case itself), 2 Transaction (a value picked from the distinct values of the case key journal).")]
        [Key(6)]
        public int PathId { get; set; } = 1;

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Why, required. Pre-filled by the interface from facts, editable.")]
        [Key(7)]
        public string Reason { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment(
            "When the override created on approval is removed by the engine. Required and in the future when requested. Requests do not lapse.")]
        [Key(8)]
        public DateTime ExpiryDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Where the request is. 1 Pending (awaiting approval, no engine effect), 2 Approved (applied), 3 Rejected (a version ended by a rejection), 4 Retracted (withdrawn by the maker). Whether an approved request has since expired or been removed is resolved against the override rows, not stored.")]
        [Key(9)]
        public int StateId { get; set; } = 1;

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Who raised it. 1 User (a person through the Decide Suppress lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.")]
        [Key(10)]
        public int SourceId { get; set; } = 1;

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("Increases each time the maker resubmits; each version has its own approvals.")]
        [Key(11)]
        public int Version { get; set; } = 1;

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Transactions in the case key journal (and merged lanes) that carried the value when the request was made.")]
        [Key(12)]
        public int CountInCase { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("Earliest of those transactions.")]
        [Key(13)]
        public DateTime? FirstSeenDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("Latest of those transactions.")]
        [Key(14)]
        public DateTime? LastSeenDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("2")]
        [ColumnComment(
            "Whether the wider count could be made. 1 Counted, 2 NotIndexed (the archive index for the key was not ready, the wider impact was unknown).")]
        [Key(15)]
        public int WiderCountStateId { get; set; } = 2;

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Transactions in the model archive carrying the value, capped; null when not counted.")]
        [Key(16)]
        public int? WiderTransactions { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Distinct case keys among those transactions, capped; null when not counted.")]
        [Key(17)]
        public int? WiderKeys { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the wider count stopped at its cap and the true figure is higher.")]
        [Key(18)]
        public byte WiderCapped { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The maker. For AskJooby, the user it acted for.")]
        [Key(20)]
        public string CreatedUser { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(21)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string UpdatedUser { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the request was approved or rejected (UTC). Null while it is undecided.")]
        [Key(23)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The user whose decision last moved the request: the approver, the rejecter or the retracting maker.")]
        [Key(24)]
        public string DecidedUser { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(25)]
        public Case Case { get; set; }
    }
}