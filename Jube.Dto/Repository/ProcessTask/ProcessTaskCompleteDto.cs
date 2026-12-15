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
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessTask
{
    [MessagePackObject]
    public class ProcessTaskCompleteDto
    {
        [Description("The case form submission, for a task that asks for a form. Null for a task with no form.")]
        [Key(0)]
        public CaseWorkflowFormEntryDto? Entry { get; set; }

        [Description(
            "How the person decided, as a short lower-case word such as approve or reject. It reaches the process as the variable <task id>_outcome, where a gateway can route on it.")]
        [Key(1)]
        public string? Outcome { get; set; }

        [Description(
            "Why, up to 1000 characters. It reaches the process as <task id>_reason, and a reject or expire step uses it as the reason when it has none of its own.")]
        [Key(2)]
        public string? Reason { get; set; }
    }
}