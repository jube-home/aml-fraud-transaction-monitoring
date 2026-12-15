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
        "An immutable record of one computed risk assessment of a Case: how likely it is to be confirmed a true positive, how bad it would be if real, how urgent it is, and the Priority those three produce. A new row is written each time the risk is recomputed and no row is ever changed, so the latest row is what the Cases page shows and the earlier rows are the case risk history. Likelihood, impact and urgency are stored separately and Priority is never meaningful without them.")]
    [PrimaryKeyConstraint("PK_CaseRiskAssessment")]
    [ForeignKeyConstraint("FK_CaseRiskAssessment_CaseId_Case_Id", ["CaseId"], "Case", ["Id"],
        OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseRiskAssessment_CaseId_Sequence_Desc", ["CaseId", "Sequence DESC"], Unique = true)]
    [TableIndex("IX_CaseRiskAssessment_CreatedDate", ["CreatedDate"])]
    public class CaseRiskAssessment
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the assessment.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The Case assessed; the assessments are removed with the case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "One-based position of this assessment in the case's history. The highest sequence for a case is its current assessment.")]
        [Key(2)]
        public int Sequence { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the assessment was computed (UTC).")]
        [Key(3)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "What caused the recompute. 1 Initial, 2 Activation attached, 3 Linked key changed, 4 Neighbour tagged, 5 Diary or lane threshold, 6 Payment hold, 7 Finding recorded, 8 Typology changed, 9 Risk model changed, 10 Scheduled sweep, 11 Entity rating changed.")]
        [Key(4)]
        public byte TriggerId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "How the likelihood was produced. 1 Cold start (calibrated evidence combination, not yet verified against outcomes), 2 Learned (a trained and promoted combiner).")]
        [Key(5)]
        public byte MethodId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version of the learned combiner that produced the likelihood; null for cold start.")]
        [Key(6)]
        public int? MethodVersion { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Share of closed cases in this Case Workflow confirmed true positive, the starting point the evidence moved the likelihood away from; null when the workflow has no closed cases yet.")]
        [Key(7)]
        public double? BaseRate { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Probability, between 0 and 1, that the case will be confirmed a true positive.")]
        [Key(8)]
        public double LikelihoodProbability { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Band of the likelihood. 1 Unlikely (below 25 percent), 2 Possible (25 to below 50), 3 Likely (50 to below 75), 4 Very likely (75 percent or more).")]
        [Key(9)]
        public byte LikelihoodBandId { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many comparable closed cases stand behind the likelihood; zero means the figure is a cold-start estimate that has not been checked against outcomes.")]
        [Key(10)]
        public int EvidenceCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "Every piece of evidence that moved the likelihood, as a list with family, label, source, log-odds contribution after shrinkage and whether it was discounted for sharing inputs. The contributions sum exactly to the log-odds distance from the base rate.")]
        [DataType(DataType.BinaryJson)]
        [Key(11)]
        public string ContributionsJson { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Severity if the case is real. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe. Never depends on the likelihood.")]
        [Key(12)]
        public byte ImpactId { get; set; }

        [Column(Order = 14)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The components that produced the impact: typology severity, money band, exposure uplift and breadth uplift, each with its value and source.")]
        [DataType(DataType.BinaryJson)]
        [Key(13)]
        public string ImpactComponentsJson { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Urgency lane, which orders cases before Priority does. 1 Live money, 2 Mandatory, 3 Deadline near, 4 Standard.")]
        [Key(14)]
        public byte LaneId { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Plain statement of why the case is in its lane, for example which diary or rule put it there.")]
        [Key(15)]
        public string LaneReason { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "The next obligation the case must meet (UTC), such as a regulatory diary; null when there is none.")]
        [Key(16)]
        public DateTime? NextDeadlineDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the next deadline has already passed, which keeps the case in the Deadline near lane; otherwise 0.")]
        [Key(17)]
        public byte DeadlineBreached { get; set; }

        [Column(Order = 19)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Likelihood multiplied by the weight of the impact band; the quantity Priority is scaled from.")]
        [Key(18)]
        public double ExpectedHarm { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "Expected harm scaled to 0 to 100 for display and sorting within a lane. Always shown with its likelihood, impact and lane.")]
        [Key(19)]
        public int Priority { get; set; }
    }
}