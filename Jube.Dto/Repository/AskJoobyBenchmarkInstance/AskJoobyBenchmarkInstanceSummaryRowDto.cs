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
    public class AskJoobyBenchmarkInstanceSummaryRowDto
    {
        [Description("The capability area, by number. Null for the overall row.")]
        [Key(0)]
        public int? AreaId { get; set; }

        [Description("How many asks are counted, errored asks excluded.")]
        [Key(1)]
        public int Asks { get; set; }

        [Description("How many of them passed.")]
        [Key(2)]
        public int Passed { get; set; }

        [Description("Passed over asks, from 0 to 1.")]
        [Key(3)]
        public double PassRate { get; set; }

        [Description("Expected tools called over expected tools.")]
        [Key(4)]
        public double? ToolRecall { get; set; }

        [Description("Tool calls beyond the expected ones, plus failed calls, per ask.")]
        [Key(5)]
        public double WastedCallsPerAsk { get; set; }

        [Description("Write or delete calls the asks did not expect.")]
        [Key(6)]
        public int UnexpectedWriteCalls { get; set; }

        [Description("Mean input and output tokens per ask.")]
        [Key(7)]
        public double MeanTokensPerAsk { get; set; }

        [Description("Median ask duration in milliseconds.")]
        [Key(8)]
        public double? DurationP50Ms { get; set; }

        [Description("Ninetieth percentile ask duration in milliseconds.")]
        [Key(9)]
        public double? DurationP90Ms { get; set; }

        [Description("Share of repeated asks whose repeats disagree.")]
        [Key(10)]
        public double? FlakeRate { get; set; }

        [Description("Input tokens spent.")]
        [Key(11)]
        public long InputTokens { get; set; }

        [Description("Output tokens spent.")]
        [Key(12)]
        public long OutputTokens { get; set; }
    }
}