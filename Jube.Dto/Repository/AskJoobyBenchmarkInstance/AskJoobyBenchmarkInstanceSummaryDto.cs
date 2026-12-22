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
    public class AskJoobyBenchmarkInstanceSummaryDto
    {
        [Description("The figures over every counted ask.")]
        [Key(0)]
        public AskJoobyBenchmarkInstanceSummaryRowDto? Overall { get; set; }

        [Description("The figures per capability area.")]
        [Key(1)]
        public List<AskJoobyBenchmarkInstanceSummaryRowDto> Areas { get; set; } = [];

        [Description("The asks that ended in a provider error, by kind.")]
        [Key(2)]
        public List<AskJoobyBenchmarkInstanceErrorCountDto> ErroredByKind { get; set; } = [];

        [Description("For a compatibility run, which roles the model can fill.")]
        [Key(3)]
        public AskJoobyBenchmarkInstanceRoleVerdictDto? Verdict { get; set; }

        [Description("Tokens times the prices on the profile, when both prices are set.")]
        [Key(4)]
        public double? Cost { get; set; }

        [Description("Capability relative to the baseline run, with its confidence band and components.")]
        [Key(5)]
        public AskJoobyBenchmarkInstanceViabilityDto? Viability { get; set; }

        [Description("For a load sweep, one entry per concurrency level; empty otherwise.")]
        [Key(6)]
        public List<AskJoobyBenchmarkInstanceLoadResultDto>? Load { get; set; }
    }
}