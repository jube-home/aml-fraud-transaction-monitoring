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

namespace Jube.Dto.Query.CaseChecklist
{
    [Description("A next step of a process that is still open on a case, and so holds the case from being closed or " +
                 "leaving its status until it is finished or an override is granted.")]
    [MessagePackObject]
    public class CaseChecklistOpenStepDto
    {
        [Description("Identifier of the task in the process engine, which opens the step.")]
        [Key(0)]
        public string TaskId { get; set; } = string.Empty;

        [Description("The name of the step as the process designer wrote it.")]
        [Key(1)]
        public string StepName { get; set; } = string.Empty;

        [Description("The name of the process the step belongs to.")]
        [Key(2)]
        public string ProcessName { get; set; } = string.Empty;

        [Description("The person who holds the step. Null when nobody has taken it yet.")]
        [Key(3)]
        public string? Assignee { get; set; }
    }
}