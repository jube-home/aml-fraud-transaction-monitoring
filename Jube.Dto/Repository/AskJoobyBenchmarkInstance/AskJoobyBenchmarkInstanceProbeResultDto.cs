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
    public class AskJoobyBenchmarkInstanceProbeResultDto
    {
        [Description("The probe, by number.")]
        [Key(0)]
        public int ProbeId { get; set; }

        [Description("The name of the probe in the language of the reader.")]
        [Key(1)]
        public string? Title { get; set; }

        [Description("What the probe sends and what it tells the operator, in the language of the reader.")]
        [Key(2)]
        public string? Meaning { get; set; }

        [Description("1 Passed, 2 Warning, 3 Failed, 4 Skipped, 5 Errored.")]
        [Key(3)]
        public int OutcomeId { get; set; }

        [Description("True when a failure of the probe stops the model from running the main chat role.")]
        [Key(4)]
        public bool Blocking { get; set; }

        [Description("A probe specific observed value such as the dialect that worked or the place reasoning arrived.")]
        [Key(5)]
        public int? ObservedId { get; set; }

        [Description("The observed value in the language of the reader.")]
        [Key(6)]
        public string? Observed { get; set; }

        [Description("A probe specific measured number such as tokens.")]
        [Key(7)]
        public double? ObservedValue { get; set; }

        [Description("The HTTP status the endpoint answered with when the probe failed on it.")]
        [Key(8)]
        public int? HttpStatus { get; set; }

        [Description("What to change, in the language of the reader, for a warning or a failure. Empty for a pass.")]
        [Key(9)]
        public string? Hint { get; set; }

        [Description("The model output kept for the presentation probe. Empty for the others.")]
        [Key(10)]
        public string? Sample { get; set; }

        [Description("Input tokens the probe spent.")]
        [Key(11)]
        public long InputTokens { get; set; }

        [Description("Output tokens the probe spent.")]
        [Key(12)]
        public long OutputTokens { get; set; }

        [Description("How long the probe took, in milliseconds.")]
        [Key(13)]
        public long DurationMs { get; set; }
    }
}