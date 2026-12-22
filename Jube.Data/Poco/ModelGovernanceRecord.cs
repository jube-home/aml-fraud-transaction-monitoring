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
        "The governance statement for one model: who owns it, what it is for, how risky it is and how a person oversees it. Append only: each save is a new version and the highest is current. Feeds the model inventory.")]
    [PrimaryKeyConstraint("PK_ModelGovernanceRecord")]
    [TableIndex("IX_ModelGovernanceRecord_Version", ["TenantRegistryId", "KindId", "ModelGuid", "Version"],
        Unique = true)]
    public class ModelGovernanceRecord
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the model belongs to.")]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ModelGovernanceKind): 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation.")]
        [Key(2)]
        public short KindId { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The Guid of the model the statement is about. Joins EntityAnalysisModel, ExhaustiveSearchInstance, AskJoobyAnalyticsTrainedModel or EntityAnalysisModelHttpAdaptation on Guid according to KindId.")]
        [Key(3)]
        public Guid ModelGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("Starts at 1 and rises with each save; the highest is current.")]
        [Key(4)]
        public int Version { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "The name of the user accountable for the model, chosen from the users of the tenant who hold Read Write Model.")]
        [Key(5)]
        public string OwnerUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(2000)")]
        [NotNull]
        [ColumnComment("What the model is for and the decisions it informs.")]
        [Key(6)]
        public string IntendedPurpose { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (ModelRiskTier): 1 Low, 2 Medium, 3 High.")]
        [Key(7)]
        public short RiskTierId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(2000)")]
        [NotNull]
        [ColumnComment("How a person reviews or can override what the model does.")]
        [Key(8)]
        public string HumanOversight { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the model is next due a governance review.")]
        [Key(9)]
        public DateTime? NextReviewDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("Who saved this version.")]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When this version was saved.")]
        [Key(11)]
        public DateTime CreatedDate { get; set; }
    }
}