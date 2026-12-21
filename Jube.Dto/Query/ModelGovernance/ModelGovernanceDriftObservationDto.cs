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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.ModelGovernance
{
    [Description("One drift check of one score of a model.")]
    [MessagePackObject]
    public class ModelGovernanceDriftObservationDto
    {
        [Description(
            "1 Exhaustive adaptation score, 2 Advanced Analytics adaptation score, 3 HTTP Adaptation score, 4 Response elevation, 5 Activation rule fired (the score is 1 when the rule matched and 0 when it did not).")]
        [Key(0)]
        public int SourceId { get; set; }

        [Description("The name of the score.")]
        [Key(1)]
        public string ScoreName { get; set; } = string.Empty;

        [Description("UTC. When the check ran.")]
        [Key(2)]
        public DateTime ObservedDate { get; set; }

        [Description(
            "1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation.")]
        [Key(3)]
        public int? ModelKindId { get; set; }

        [Description("Guid of the model that produced the score.")]
        [Key(4)]
        public Guid? ModelGuid { get; set; }

        [Description("Its live version at the check.")]
        [Key(5)]
        public int? ModelVersion { get; set; }

        [Description("Scores in the baseline window.")]
        [Key(6)]
        public int BaselineCount { get; set; }

        [Description("Scores in the recent window.")]
        [Key(7)]
        public int CurrentCount { get; set; }

        [Description("Population stability index against the sliding baseline.")]
        [Key(8)]
        public double Psi { get; set; }

        [Description("1 Stable, 2 Moderate, 3 Significant.")]
        [Key(9)]
        public int StatusId { get; set; }

        [Description("UTC. Start of the fixed baseline of the live version.")]
        [Key(10)]
        public DateTime? FixedBaselineFromDate { get; set; }

        [Description(
            "Population stability index against the fixed baseline; empty until a full window has passed since approval.")]
        [Key(11)]
        public double? FixedPsi { get; set; }

        [Description("Status of FixedPsi.")]
        [Key(12)]
        public int? FixedStatusId { get; set; }
    }
}