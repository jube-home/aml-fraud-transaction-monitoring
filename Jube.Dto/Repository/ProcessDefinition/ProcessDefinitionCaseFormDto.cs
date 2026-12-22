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
    public class ProcessDefinitionCaseFormDto
    {
        [Description("The stable guid of the case form, which is what a user task or a start form names. Read-only.")]
        [Key(0)]
        public Guid FormGuid { get; set; }

        [Description("The display name of the case form. Read-only.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("The name of the case workflow that owns the form. Read-only.")]
        [Key(2)]
        public string WorkflowName { get; set; } = string.Empty;

        [Description(
            "The names of the fields the form collects, in the order the form declares them, which a process can map to variables. Read-only.")]
        [Key(3)]
        public List<string> Fields { get; set; } = [];
    }
}