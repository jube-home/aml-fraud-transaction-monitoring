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

namespace Jube.Dto.Repository.AskJoobyBenchmarkInstance
{
    [MessagePackObject]
    public class AskJoobyBenchmarkInstanceViabilityDto
    {
        [Description(
            "Capability relative to the baseline run, 100 being the baseline. Null when there is no baseline run to compare with. Zero when a blocking compatibility probe failed.")]
        [Key(0)]
        public double? Score { get; set; }

        [Description("The lower end of the confidence band of the score.")]
        [Key(1)]
        public double? Low { get; set; }

        [Description("The upper end of the confidence band of the score.")]
        [Key(2)]
        public double? High { get; set; }

        [Description("True when there is no baseline run, so no score is given.")]
        [Key(3)]
        public bool NoBaseline { get; set; }

        [Description("True when too few asks were scored for the band to mean much.")]
        [Key(4)]
        public bool TooFewAsks { get; set; }

        [Description("The names of the blocking compatibility probes that failed, which hold the score at zero.")]
        [Key(5)]
        public List<string> GateFailures { get; set; } = [];

        [Description("The components of the score with their weights.")]
        [Key(6)]
        public List<AskJoobyBenchmarkInstanceViabilityComponentDto> Components { get; set; } = [];

        [Description("The version of the weights the score was computed with.")]
        [Key(7)]
        public int Version { get; set; }

        [Description(
            "True when the baseline run scored no passes or did not finish all its asks, so the components were taken as absolute values of the candidate and the score is not a ratio to the baseline.")]
        [Key(8)]
        public bool BaselineWeak { get; set; }

        [Description(
            "True when the run was stopped before every planned ask was scored, so the score covers only the asks it finished.")]
        [Key(9)]
        public bool Partial { get; set; }
    }
}