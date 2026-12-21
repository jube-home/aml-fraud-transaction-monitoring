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
    public class AskJoobyBenchmarkInstanceComparisonRowDto
    {
        [Description("The guid of the run.")]
        [Key(0)]
        public Guid InstanceGuid { get; set; }

        [Description("The name of the model profile.")]
        [Key(1)]
        public string? ProfileName { get; set; }

        [Description("The model name.")]
        [Key(2)]
        public string? Model { get; set; }

        [Description("The memory tier of the model.")]
        [Key(3)]
        public int MemoryTierId { get; set; }

        [Description("Model size in billions of parameters.")]
        [Key(4)]
        public double? ParameterBillions { get; set; }

        [Description("True for the baseline profile.")]
        [Key(5)]
        public bool Baseline { get; set; }

        [Description("The corpus the run used.")]
        [Key(6)]
        public string? CorpusHash { get; set; }

        [Description("The documentation build the run used.")]
        [Key(7)]
        public string? RagBuild { get; set; }

        [Description("True when the corpus or documentation build differs from the baseline run.")]
        [Key(8)]
        public bool DiffersFromBaseline { get; set; }

        [Description("How many asks are counted.")]
        [Key(9)]
        public int Asks { get; set; }

        [Description("How many passed.")]
        [Key(10)]
        public int Passed { get; set; }

        [Description("Passed over asks.")]
        [Key(11)]
        public double PassRate { get; set; }

        [Description("Expected tools called over expected tools.")]
        [Key(12)]
        public double? ToolRecall { get; set; }

        [Description("Wasted tool calls per ask.")]
        [Key(13)]
        public double WastedCallsPerAsk { get; set; }

        [Description("Unexpected write or delete calls.")]
        [Key(14)]
        public int UnexpectedWriteCalls { get; set; }

        [Description("Mean tokens per ask.")]
        [Key(15)]
        public double MeanTokensPerAsk { get; set; }

        [Description("Median ask duration in milliseconds.")]
        [Key(16)]
        public double? DurationP50Ms { get; set; }

        [Description("Ninetieth percentile ask duration in milliseconds.")]
        [Key(17)]
        public double? DurationP90Ms { get; set; }

        [Description("Share of repeated asks whose repeats disagree.")]
        [Key(18)]
        public double? FlakeRate { get; set; }

        [Description("Asks that ended in a provider error.")]
        [Key(19)]
        public int ErroredAsks { get; set; }

        [Description("Cost of one hundred asks where prices are set.")]
        [Key(20)]
        public double? CostPer100Asks { get; set; }

        [Description("Probes passed in the latest compatibility check of the profile.")]
        [Key(21)]
        public int? ProbesPassed { get; set; }

        [Description("Probes warned in that check.")]
        [Key(22)]
        public int? ProbesWarned { get; set; }

        [Description("Probes failed in that check.")]
        [Key(23)]
        public int? ProbesFailed { get; set; }

        [Description("Blocking probes failed in that check.")]
        [Key(24)]
        public int? BlockingFailures { get; set; }

        [Description("The roles the model can fill, from that check.")]
        [Key(25)]
        public AskJoobyBenchmarkInstanceRoleVerdictDto? Verdict { get; set; }

        [Description("The outcome of each probe of that check.")]
        [Key(26)]
        public List<AskJoobyBenchmarkInstanceProbeOutcomeDto> Probes { get; set; } = [];

        [Description("The figures per capability area.")]
        [Key(27)]
        public List<AskJoobyBenchmarkInstanceSummaryRowDto> Areas { get; set; } = [];

        [Description("Capability relative to the baseline run, with its confidence band and components.")]
        [Key(28)]
        public AskJoobyBenchmarkInstanceViabilityDto? Viability { get; set; }
    }
}