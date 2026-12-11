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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Jube.Data.Query.GetAskJoobyBenchmarkComparisonQuery.Models
{
    public class GetAskJoobyBenchmarkComparisonRowDto
    {
        public long InstanceId { get; set; }

        public System.Guid InstanceGuid { get; set; }

        public string ProfileName { get; set; } = "";

        public string Model { get; set; } = "";

        public int MemoryTierId { get; set; }

        public double? ParameterBillions { get; set; }

        public double? InputPricePerMillion { get; set; }

        public double? OutputPricePerMillion { get; set; }

        public int Baseline { get; set; }

        public string? CorpusHash { get; set; }

        public string? RagBuild { get; set; }

        public System.DateTime? CompletedDate { get; set; }

        public int AsksPlanned { get; set; }

        public int Asks { get; set; }

        public int Passed { get; set; }

        public double PassRate { get; set; }

        public double? ToolRecall { get; set; }

        public double WastedCallsPerAsk { get; set; }

        public int UnexpectedWriteCalls { get; set; }

        public double MeanTokensPerAsk { get; set; }

        public double MeanInputTokensPerAsk { get; set; }

        public double MeanOutputTokensPerAsk { get; set; }

        public double? DurationP50Ms { get; set; }

        public double? DurationP90Ms { get; set; }

        public double? FlakeRate { get; set; }

        public int ErroredAsks { get; set; }

        public long? CompatibilityInstanceId { get; set; }

        public int? ProbesPassed { get; set; }

        public int? ProbesWarned { get; set; }

        public int? ProbesFailed { get; set; }

        public int? BlockingFailures { get; set; }
    }
}
