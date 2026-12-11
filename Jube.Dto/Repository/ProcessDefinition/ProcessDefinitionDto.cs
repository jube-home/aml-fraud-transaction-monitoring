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
    public class ProcessDefinitionDto
    {
        [Description("Server-assigned identifier of the definition. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("The BPMN process id or DMN decision id the definition is known by. Read-only.")]
        [Key(1)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("1 for a BPMN process, 2 for a DMN decision table. Read-only.")]
        [Key(2)]
        public int Kind { get; set; }

        [Description("The name the definition was first uploaded under. Read-only.")]
        [Key(3)]
        public string Name { get; set; } = string.Empty;

        [Description("The newest version number, whatever its state. Read-only.")]
        [Key(4)]
        public int LatestVersionNumber { get; set; }

        [Description("State of the newest version: 1 draft, 2 pending approval, 3 approved, 4 rejected, " +
                     "5 deleted, 6 superseded. Read-only.")]
        [Key(5)]
        public int LatestStatus { get; set; }

        [Description("The version number currently approved and deployed, or null when none is. Read-only.")]
        [Key(6)]
        public int? ApprovedVersionNumber { get; set; }

        [Description("User who first uploaded the definition. Read-only.")]
        [Key(7)]
        public string? CreatedUser { get; set; }

        [Description("When the definition was first uploaded. Read-only.")]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Description("What the process is for: 1 case, 2 approval, 3 Ask Jooby, 4 transaction; null when the process " +
                     "has no type. Fixed once set.")]
        [Key(9)]
        public int? ProcessTypeId { get; set; }
    }
}
