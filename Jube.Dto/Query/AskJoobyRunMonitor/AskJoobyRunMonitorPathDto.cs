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
    public class AskJoobyRunMonitorPathDto
    {
        [Description("False when the turn wrote no plan.")]
        [Key(0)]
        public bool HasPlan { get; set; }

        [Description("Each time a plan was written, oldest first.")]
        [Key(1)]
        public List<AskJoobyRunMonitorPathRevisionDto> Revisions { get; set; } = [];

        [Description("The steps of the last accepted plan with what became of each.")]
        [Key(2)]
        public List<AskJoobyRunMonitorPathStepDto> Steps { get; set; } = [];

        [Description("What the top level run did, in time order: plans, tool calls and specialists sent out.")]
        [Key(3)]
        public List<AskJoobyRunMonitorPathItemDto> Items { get; set; } = [];

        [Description("Where the turn left the plan, or null when it never did.")]
        [Key(4)]
        public AskJoobyRunMonitorPathMarkerDto? Marker { get; set; }

        [Description("True when each step's status is the status the main agent recorded in the plan, written as " +
                     "the turn ran, and false when it was reconstructed afterwards from the delegations.")]
        [Key(5)]
        public bool StepStatusFromEvents { get; set; }
    }
}
