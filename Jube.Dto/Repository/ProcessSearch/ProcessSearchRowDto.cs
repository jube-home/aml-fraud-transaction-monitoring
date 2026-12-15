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

namespace Jube.Dto.Repository.ProcessSearch
{
    [MessagePackObject]
    public class ProcessSearchRowDto
    {
        [Description("The Jube id of the process instance. Read-only.")]
        [Key(0)]
        public long InstanceId { get; set; }

        [Description("The process key. Read-only.")]
        [Key(1)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("The process name. Read-only.")]
        [Key(2)]
        public string DefinitionName { get; set; } = string.Empty;

        [Description("What the instance is about, usually a case id. Read-only.")]
        [Key(3)]
        public string BusinessKey { get; set; } = string.Empty;

        [Description("The case the business key names, when it is a case of the caller's tenant. Read-only.")]
        [Key(4)]
        public int? CaseId { get; set; }

        [Description("The case key value of that case. Read-only.")]
        [Key(5)]
        public string? CaseKeyValue { get; set; }

        [Description("The state of the instance as an integer: 1 Running, 2 Completed, 3 Cancelled. Read-only.")]
        [Key(6)]
        public int StateId { get; set; }

        [Description("The step the instance is at, as of the last refresh. Read-only.")]
        [Key(7)]
        public string? StepName { get; set; }

        [Description(
            "What it waits for as an integer: 1 Role, 2 Person, 3 Timer, 4 Message, 5 Nothing. Empty when it is not waiting. Read-only.")]
        [Key(8)]
        public int? WaitingOnKindId { get; set; }

        [Description("The role or person waited on. Read-only.")]
        [Key(9)]
        public string? WaitingOnName { get; set; }

        [Description("When the current wait began. Read-only.")]
        [Key(10)]
        public DateTime? WaitingSince { get; set; }

        [Description("When the open task falls due. Read-only.")]
        [Key(11)]
        public DateTime? DueDate { get; set; }

        [Description("True when the open task is past due. Read-only.")]
        [Key(12)]
        public bool Overdue { get; set; }

        [Description("True when a step failed and is not put right. Read-only.")]
        [Key(13)]
        public bool HasIncident { get; set; }

        [Description("Who started the instance. Read-only.")]
        [Key(14)]
        public string StartedUser { get; set; } = string.Empty;

        [Description("When the instance started. Read-only.")]
        [Key(15)]
        public DateTime CreatedDate { get; set; }

        [Description("When the instance ended. Read-only.")]
        [Key(16)]
        public DateTime? EndedDate { get; set; }

        [Description("The outcome variable when the instance ended. Read-only.")]
        [Key(17)]
        public string? Outcome { get; set; }

        [Description("When this row was last refreshed from the engine. Read-only.")]
        [Key(18)]
        public DateTime? MirroredDate { get; set; }

        [Description(
            "How a person started the instance: ui, api or ask-jooby, or null when a hook, a binding or a seed started it. Read-only.")]
        [Key(19)]
        public string? StartedVia { get; set; }
    }
}