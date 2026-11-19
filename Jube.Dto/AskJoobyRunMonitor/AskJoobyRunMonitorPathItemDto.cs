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

namespace Jube.Dto.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorPathItemDto
    {
        [Description("The position in time order, from 1.")]
        [Key(0)]
        public int Sequence { get; set; }

        [Description("Plan, ToolCall or Delegation.")]
        [Key(1)]
        public string Kind { get; set; } = string.Empty;

        [Description("The tool name, the agent type sent out, or the plan revision.")]
        [Key(2)]
        public string? Name { get; set; }

        [Description("The run of the delegation, when it is one.")]
        [Key(3)]
        public int? RunId { get; set; }

        [Description("The tool call, when it is one.")]
        [Key(4)]
        public int? ToolCallId { get; set; }

        [Description("Completed, Failed, Running, Cancelled or Refused.")]
        [Key(5)]
        public string Status { get; set; } = string.Empty;

        [Description("How long it took, in milliseconds.")]
        [Key(6)]
        public long? DurationMs { get; set; }

        [Description("When it started, in UTC.")]
        [Key(7)]
        public DateTime? StartedDate { get; set; }

        [Description("None, OnPlan, OffPlan or Repeat.")]
        [Key(8)]
        public string Alignment { get; set; } = string.Empty;

        [Description("The plan step it served.")]
        [Key(9)]
        public int? PlanStepNumber { get; set; }

        [Description("How many runs sit beneath a delegation.")]
        [Key(10)]
        public int Descendants { get; set; }
    }
}
