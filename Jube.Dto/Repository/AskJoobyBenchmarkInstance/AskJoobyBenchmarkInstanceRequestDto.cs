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
    public class AskJoobyBenchmarkInstanceRequestDto
    {
        [Description("The guid of the model profile to check or benchmark.")]
        [Key(0)]
        public Guid ProfileGuid { get; set; }

        [Description(
            "What to run: 1 Compatibility, a set of probes against the endpoint; 2 Benchmark, the golden asks against the demonstration data; 3 Load sweep, synthetic requests of one size at rising concurrency to measure how the endpoint holds up. A benchmark needs a compatibility check of the same profile that has completed with no blocking probe failed.")]
        [Key(1)]
        public int KindId { get; set; }

        [Description(
            "For a benchmark, how many times each ask is run, from 1 to the platform maximum. Ignored for a compatibility check.")]
        [Key(2)]
        public int Repeats { get; set; }

        [Description("For a benchmark, the capability areas to run, by number. Omit or leave empty for every area.")]
        [Key(3)]
        public List<int>? AreaIds { get; set; } = [];

        [Description(
            "For a benchmark, the golden ask ids to run. Omit or leave empty for every ask of the chosen areas.")]
        [Key(4)]
        public List<string>? AskIds { get; set; } = [];

        [Description(
            "Must be true. Confirms that the prompts, tool definitions, documentation excerpts and demonstration data of the run are sent to the endpoint of the profile, and that tokens are spent up to the run caps. The confirming user and time are recorded.")]
        [Key(5)]
        public bool ConfirmExternalEgress { get; set; }

        [Description(
            "For a load sweep, the most requests held in flight at once, from 1 to 64. The sweep steps up through 1, 4, 8, 16, 32 and 64 to this number. Omit for 16.")]
        [Key(6)]
        public int? LoadMaxConcurrency { get; set; }

        [Description(
            "For a load sweep, the approximate prompt size of each request in tokens, from 1000 to 100000. Omit for 20000.")]
        [Key(7)]
        public int? LoadPromptTokens { get; set; }
    }
}