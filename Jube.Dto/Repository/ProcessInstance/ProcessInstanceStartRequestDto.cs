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
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessInstance
{
    [MessagePackObject]
    public class ProcessInstanceStartRequestDto
    {
        [Description("The BPMN process id of an approved process to start.")]
        [Key(0)]
        public string? DefinitionKey { get; set; } = string.Empty;

        [Description("What the instance is about, such as a case id; instances are found by it. Generated when " +
                     "left empty. At most 100 characters.")]
        [Key(1)]
        public string? BusinessKey { get; set; }

        [Description("Names the request so that repeating it starts nothing new. Generated when left empty, in " +
                     "which case every call starts one instance.")]
        [Key(2)]
        public Guid? RequestId { get; set; }

        [Description("Text variables handed to the process at start, by name. At most 40 of up to 2000 " +
                     "characters each.")]
        [Key(3)]
        public Dictionary<string, string>? Variables { get; set; } = [];

        [Description(
            "The case form submission for a process that names a start form, for the case it is started on. Null starts the process with the variables alone.")]
        [Key(4)]
        public CaseWorkflowFormEntryDto? Entry { get; set; }
    }
}