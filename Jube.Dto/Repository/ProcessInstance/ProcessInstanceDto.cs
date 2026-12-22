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
    public class ProcessInstanceDto
    {
        [Description("Jube's identifier for the instance record. Read-only.")]
        [Key(0)]
        public long InstanceId { get; set; }

        [Description("The BPMN process id the instance runs. Read-only.")]
        [Key(1)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("What the instance is about, such as a case id. Read-only.")]
        [Key(2)]
        public string BusinessKey { get; set; } = string.Empty;

        [Description("Who started it: a user for a manual start, or the run-as account for a hook. Read-only.")]
        [Key(3)]
        public string StartedUser { get; set; } = string.Empty;

        [Description("The hook that started it, or null for a manual start. Read-only.")]
        [Key(4)]
        public int? HookId { get; set; }

        [Description("When Jube recorded the start. Read-only.")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Description("The engine's state for it: ACTIVE, COMPLETED, EXTERNALLY_TERMINATED, INTERNALLY_TERMINATED, " +
                     "or UNKNOWN when the engine could not be asked. Read-only.")]
        [Key(6)]
        public string State { get; set; } = "UNKNOWN";

        [Description("When the engine says it ended, or null while it runs. Read-only.")]
        [Key(7)]
        public DateTimeOffset? EndTime { get; set; }

        [Description(
            "The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(8)]
        public string? DefinitionName { get; set; }

        [Description(
            "How a person started it: ui, api or ask-jooby, or null when a hook, a binding or a seed started it. Read-only.")]
        [Key(9)]
        public string? StartedVia { get; set; }
    }
}