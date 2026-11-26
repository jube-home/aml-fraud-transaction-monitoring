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

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorNodeDto
    {
        [Description("The run.")]
        [Key(0)]
        public int RunId { get; set; }

        [Description("The run that started it, or null for the top level run.")]
        [Key(1)]
        public int? ParentRunId { get; set; }

        [Description("The agent type that ran.")]
        [Key(2)]
        public string? Agent { get; set; }

        [Description("How many levels below the top level run.")]
        [Key(3)]
        public int Depth { get; set; }

        [Description("The state of the run as an integer: 1 Running, 2 Completed, 3 Failed, 4 Cancelled.")]
        [Key(4)]
        public int StateId { get; set; }

        [Description("How long the run took, in milliseconds.")]
        [Key(5)]
        public long? DurationMs { get; set; }

        [Description("When the run started, in UTC.")]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Description("Input tokens across this run's model calls.")]
        [Key(7)]
        public long InputTokens { get; set; }

        [Description("Output tokens across this run's model calls.")]
        [Key(8)]
        public long OutputTokens { get; set; }

        [Description("Cached input tokens across this run's model calls.")]
        [Key(9)]
        public long CachedInputTokens { get; set; }

        [Description("How many tool calls this run made.")]
        [Key(10)]
        public int ToolCalls { get; set; }

        [Description("How many model calls this run made.")]
        [Key(11)]
        public int ModelCalls { get; set; }

        [Description("What the run was asked, cut to the payload limit unless the caller can see full payloads.")]
        [Key(12)]
        public string? Task { get; set; }

        [Description("What the run returned, cut to the payload limit unless the caller can see full payloads.")]
        [Key(13)]
        public string? Result { get; set; }

        [Description("True when the task or result was cut.")]
        [Key(14)]
        public bool Truncated { get; set; }

        [Description("None, OnPlan, OffPlan or Repeat, against the plan in force when the run started.")]
        [Key(15)]
        public string Alignment { get; set; } = string.Empty;

        [Description("The plan step the run served, when it was on the plan.")]
        [Key(16)]
        public int? PlanStepNumber { get; set; }
    }
}
