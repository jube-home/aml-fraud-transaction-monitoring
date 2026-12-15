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
        "One drift check of one live score of one model: how far the distribution of the score in the recent window has moved from the distribution in the baseline window before it, measured as the population stability index (PSI).")]
    [PrimaryKeyConstraint("PK_ModelDriftObservation")]
    [TableIndex("IX_ModelDriftObservation_ObservedDate", ["ObservedDate"])]
    [TableIndex("IX_ModelDriftObservation_ModelGuid", ["ModelGuid", "SourceId", "ObservedDate DESC"])]
    [TableIndex("IX_ModelDriftObservation_Score",
        ["EntityAnalysisModelId", "SourceId", "ScoreName", "ObservedDate DESC"])]
    public class ModelDriftObservation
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
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The model whose score was checked, matching EntityAnalysisModel.Id.")]
        [Key(2)]
        public int EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ModelDriftSource): 1 Exhaustive adaptation score, 2 Advanced Analytics adaptation score, 3 HTTP Adaptation score, 4 Response elevation, 5 Activation rule fired, where the score is 1 for a transaction that matched the rule and 0 for one that did not.")]
        [Key(3)]
        public short SourceId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The name of the model score as archived with each transaction.")]
        [Key(4)]
        public string ScoreName { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the drift check ran (UTC).")]
        [Key(5)]
        public DateTime ObservedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How many archived scores made up the baseline window.")]
        [Key(6)]
        public int BaselineCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How many archived scores made up the recent window.")]
        [Key(7)]
        public int CurrentCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment(
            "Population stability index of the recent window against the baseline, over equal-frequency bins of the baseline. Under 0.1 is stable, 0.1 to 0.25 moderate drift, over 0.25 significant drift.")]
        [Key(8)]
        public double Psi { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (ModelDriftStatus): 1 Stable, 2 Moderate, 3 Significant.")]
        [Key(9)]
        public short StatusId { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (ScoringModelKind): 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation. The kind of model that produced the score; null when it could not be identified.")]
        [Key(10)]
        public short? ModelKindId { get; set; }

        [Column(Order = 12)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Guid of the model that produced the score, so that a renamed model keeps its history.")]
        [Key(11)]
        public Guid? ModelGuid { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The live version of that model when the check ran.")]
        [Key(12)]
        public int? ModelVersion { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. Start of the fixed baseline, being the approval of the live version. The fixed baseline runs for the length of the baseline window from here.")]
        [Key(13)]
        public DateTime? FixedBaselineFromDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many archived scores made up the fixed baseline. Null until a full window has passed since approval.")]
        [Key(14)]
        public int? FixedBaselineCount { get; set; }

        [Column(Order = 16)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Population stability index of the recent window against the fixed baseline of the live version.")]
        [Key(15)]
        public double? FixedPsi { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Enumeration (ModelDriftStatus) of FixedPsi: 1 Stable, 2 Moderate, 3 Significant.")]
        [Key(16)]
        public short? FixedStatusId { get; set; }
    }
}