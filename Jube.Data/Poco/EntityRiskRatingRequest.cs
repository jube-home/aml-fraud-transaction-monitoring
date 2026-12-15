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
        "A proposed manual change to an entity risk rating. A second person approves it, and only then is a new EntityRiskRating version written. Imports and computed ratings do not need approval.")]
    [PrimaryKeyConstraint("PK_EntityRiskRatingRequest")]
    [TableIndex("IX_EntityRiskRatingRequest_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_EntityRiskRatingRequest_State", ["TenantRegistryId", "StateId"])]
    public class EntityRiskRatingRequest
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the rating belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(128)")]
        [NotNull]
        [ColumnComment("The key field name of the entity, joins EntityRiskRating on KeyName.")]
        [Key(3)]
        public string KeyName { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment("The key value of the entity, joins EntityRiskRating on KeyValue.")]
        [Key(4)]
        public string KeyValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (EntityRiskTier) proposed: 1 Low, 2 Medium, 3 High.")]
        [Key(5)]
        public short TierId { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The score proposed alongside the tier.")]
        [Key(6)]
        public double? Score { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. The review date proposed.")]
        [Key(7)]
        public DateTime? ReviewByDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("Why the change is proposed. Required.")]
        [Key(8)]
        public string Reason { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The current rating version when the change was proposed, 0 when none. Approval is refused if the rating has changed since.")]
        [Key(9)]
        public int BasedOnVersion { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (EntityRiskRequestState): 1 Pending, 2 Approved, 3 Rejected, 4 Retracted.")]
        [Key(10)]
        public short StateId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The EntityRiskRating version written on approval.")]
        [Key(11)]
        public int? ResultingVersion { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("Who proposed it. Never the approver.")]
        [Key(12)]
        public string RequestedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When it was proposed.")]
        [Key(13)]
        public DateTime RequestedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Who approved, rejected or retracted it.")]
        [Key(14)]
        public string DecidedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When it was decided.")]
        [Key(15)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The reason given with the decision.")]
        [Key(16)]
        public string DecisionNote { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (EntityRiskTier): 1 Low, 2 Medium, 3 High. The tier the evidence suggested when the change was proposed. Null when nothing was known about the key.")]
        [Key(17)]
        public short? SuggestedTierId { get; set; }

        [Column(Order = 19)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The evidence held about the key when the change was proposed, with the factors behind the suggested tier, as shown to the approver.")]
        [DataType(DataType.BinaryJson)]
        [Key(18)]
        public string EvidenceJson { get; set; }
    }
}