/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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

namespace Jube.Dto.Repository.ProcessInstance
{
    [MessagePackObject]
    public class ProcessInstanceStepDto
    {
        [Description("The topic the step ran under. Read-only.")]
        [Key(0)]
        public string Topic { get; set; } = string.Empty;

        [Description("The activity in the diagram. Read-only.")]
        [Key(1)]
        public string? ActivityId { get; set; }

        [Description("1 running, 2 completed, 3 modelled error, 4 failed. Read-only.")]
        [Key(2)]
        public int Status { get; set; }

        [Description("How many times the step has been tried. Read-only.")]
        [Key(3)]
        public int Attempts { get; set; }

        [Description("The error code raised or a short failure code. Read-only.")]
        [Key(4)]
        public string? ErrorCode { get; set; }

        [Description("When the step started. Read-only.")]
        [Key(5)]
        public DateTime StartedDate { get; set; }

        [Description("When it finished. Read-only.")]
        [Key(6)]
        public DateTime? FinishedDate { get; set; }

        [Description("When the engine accepted the outcome; empty means it has not yet. Read-only.")]
        [Key(7)]
        public DateTime? AcknowledgedDate { get; set; }

        [Description("For an agent step, the key that ties it to the AskJooby run audit. Read-only.")]
        [Key(8)]
        public string? CorrelationId { get; set; }
    }
}