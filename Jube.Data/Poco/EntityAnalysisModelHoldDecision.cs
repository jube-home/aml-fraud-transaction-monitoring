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
        "A request to release or refuse a held payment outside a case. It moves nothing on its own: it is approved in EntityApproval and the approval calls the release hook of the model. Whether it was applied is read from the Hold block of the archived transaction, whose decision carries the id of the request.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelHoldDecision")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelHoldDecision_EntityAnalysisModelId", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelHoldDecision_ModelId_Deleted", ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("UX_EntityAnalysisModelHoldDecision_Open", ["EntityAnalysisModelInstanceEntryGuid"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class EntityAnalysisModelHoldDecision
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
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The model of the held transaction, matching EntityAnalysisModel.Id.")]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The held transaction the request is about, matching Archive.EntityAnalysisModelInstanceEntryGuid.")]
        [Key(3)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The entry key value of the held transaction when the request was made.")]
        [Key(4)]
        public string EntryKeyValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("What is asked for: 1 Release, 2 Refuse.")]
        [Key(5)]
        public byte? ActionId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment(
            "Why the maker asks for the payment to be released or refused; recorded with the decision when it is applied.")]
        [Key(6)]
        public string Reason { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Name of the response elevation range that held the transaction, as it stood when the request was made.")]
        [Key(7)]
        public string RangeName { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The response elevation of the transaction when the request was made.")]
        [Key(8)]
        public int? Elevation { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The maker of the request.")]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string UpdatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 once the request is retracted.")]
        [Key(13)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string DeletedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The version approvals are recorded against; a resubmission raises it.")]
        [Key(16)]
        public int? Version { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(17)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}