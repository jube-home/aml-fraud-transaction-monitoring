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

namespace Jube.Dto.Repository.ProcessDefinition
{
    [MessagePackObject]
    public class ProcessDefinitionUploadRequestDto
    {
        [Description("1 for a BPMN process, 2 for a DMN decision table.")]
        [Key(0)]
        public int Kind { get; set; }

        [Description("A name for the definition: letters, digits, spaces, dots, underscores and hyphens, up to 100 " +
                     "characters. Used only when the process or decision id is new to the catalogue.")]
        [Key(1)]
        public string? Name { get; set; } = string.Empty;

        [Description("The BPMN or DMN document as text. It is checked by the deployment guard before anything is " +
                     "stored.")]
        [Key(2)]
        public string? Content { get; set; } = string.Empty;

        [Description("What the process is for: 1 case, 2 approval, 3 Ask Jooby, 4 transaction. Required for a new BPMN " +
                     "process. For an existing one it must be absent or equal to the stored type, or sets the type of " +
                     "a process that has none. Ignored for a decision table.")]
        [Key(3)]
        public int? ProcessTypeId { get; set; }
    }
}
