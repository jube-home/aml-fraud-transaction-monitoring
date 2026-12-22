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
        "The earlier state of an EntityAnalysisModelHoldDecision recorded each time it is resubmitted or retracted; the live row is in EntityAnalysisModelHoldDecision.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelHoldDecisionVersion")]
    [TableIndex("IX_EntityAnalysisModelHoldDecisionVersion_ParentId", ["EntityAnalysisModelHoldDecisionId"])]
    public class EntityAnalysisModelHoldDecisionVersion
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
        [ColumnComment("The row this earlier state belongs to, matching EntityAnalysisModelHoldDecision.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelHoldDecisionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The model of the held transaction, matching EntityAnalysisModel.Id.")]
        [Key(3)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The held transaction the request is about, matching Archive.EntityAnalysisModelInstanceEntryGuid.")]
        [Key(4)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The entry key value of the held transaction when the request was made.")]
        [Key(5)]
        public string EntryKeyValue { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("What is asked for: 1 Release, 2 Refuse.")]
        [Key(6)]
        public byte? ActionId { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment(
            "Why the maker asks for the payment to be released or refused; recorded with the decision when it is applied.")]
        [Key(7)]
        public string Reason { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Name of the response elevation range that held the transaction, as it stood when the request was made.")]
        [Key(8)]
        public string RangeName { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The response elevation of the transaction when the request was made.")]
        [Key(9)]
        public int? Elevation { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The maker of the request.")]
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
        [ColumnComment("1 once the request is retracted.")]
        [Key(14)]
        public byte? Deleted { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string DeletedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The version approvals are recorded against; a resubmission raises it.")]
        [Key(17)]
        public int? Version { get; set; }
    }
}