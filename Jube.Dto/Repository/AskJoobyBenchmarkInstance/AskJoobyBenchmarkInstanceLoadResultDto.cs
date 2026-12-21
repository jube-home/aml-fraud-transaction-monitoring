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
    public class AskJoobyBenchmarkInstanceLoadResultDto
    {
        [Description("The requests held in flight at once.")]
        [Key(0)]
        public int Concurrency { get; set; }

        [Description("The requests sent at this level.")]
        [Key(1)]
        public int Requests { get; set; }

        [Description("The requests that failed or timed out; they are left out of the timings.")]
        [Key(2)]
        public int Errored { get; set; }

        [Description("Median milliseconds to the first token.")]
        [Key(3)]
        public long FirstTokenP50Ms { get; set; }

        [Description("95th percentile milliseconds to the first token.")]
        [Key(4)]
        public long FirstTokenP95Ms { get; set; }

        [Description("Median milliseconds to the whole reply.")]
        [Key(5)]
        public long DurationP50Ms { get; set; }

        [Description("95th percentile milliseconds to the whole reply.")]
        [Key(6)]
        public long DurationP95Ms { get; set; }

        [Description("Output tokens per second across every request of the level.")]
        [Key(7)]
        public double OutputTokensPerSecond { get; set; }

        [Description("Input tokens of the level.")]
        [Key(8)]
        public long InputTokens { get; set; }

        [Description("Output tokens of the level.")]
        [Key(9)]
        public long OutputTokens { get; set; }
    }
}
