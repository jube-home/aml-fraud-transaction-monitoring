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

namespace Jube.Dto.Query.Health
{
    [Description(
        "The health of the platform now: every First Responder check evaluated over a window ending now, with one breach flag.")]
    [MessagePackObject]
    public class HealthDto
    {
        [Description(
            "True when any Alert check crossed its active threshold. Timed out and errored sources never set it.")]
        [Key(0)]
        public bool Breach { get; set; }

        [Description("When the evaluation ran, in UTC.")]
        [Key(1)]
        public DateTime EvaluatedDate { get; set; }

        [Description("The start of the window, in UTC.")]
        [Key(2)]
        public DateTime WindowFromDate { get; set; }

        [Description("The end of the window, in UTC.")]
        [Key(3)]
        public DateTime WindowToDate { get; set; }

        [Description("True when the answer is a recent evaluation reused rather than a new one.")]
        [Key(4)]
        public bool Cached { get; set; }

        [Description(
            "A hash of the check catalogue, so a change of checks can be told apart from a change in the platform.")]
        [Key(5)]
        public string CatalogueHash { get; set; } = string.Empty;

        [Description("A hash of the threshold overrides in force. Empty when every check uses its default.")]
        [Key(6)]
        public string? ThresholdHash { get; set; }

        [Description("True when the threshold overrides could not be read, so every check used its default.")]
        [Key(7)]
        public bool ThresholdsUnavailable { get; set; }

        [Description("How many checks returned a value.")]
        [Key(8)]
        public int ChecksEvaluated { get; set; }

        [Description("How many Alert checks crossed their threshold.")]
        [Key(9)]
        public int AlertsBreached { get; set; }

        [Description("How many Note checks crossed their threshold.")]
        [Key(10)]
        public int NotesBreached { get; set; }

        [Description("How many sources did not answer in time.")]
        [Key(11)]
        public int SourcesTimedOut { get; set; }

        [Description("How many sources failed for another reason.")]
        [Key(12)]
        public int SourcesErrored { get; set; }

        [Description("How long the evaluation took, in milliseconds.")]
        [Key(13)]
        public long ElapsedMilliseconds { get; set; }

        [Description("Every check evaluated, in catalogue order.")]
        [Key(14)]
        public List<HealthCheckDto> Checks { get; set; } = [];
    }
}