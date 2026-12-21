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
    public class ProcessInstanceActivityDto
    {
        [Description("The activity id in the diagram. Read-only.")]
        [Key(0)]
        public string ActivityId { get; set; } = string.Empty;

        [Description("The activity name, when it has one. Read-only.")]
        [Key(1)]
        public string? Name { get; set; }

        [Description("The BPMN element type, such as serviceTask or userTask. Read-only.")]
        [Key(2)]
        public string Type { get; set; } = string.Empty;

        [Description("True when the activity was cancelled rather than completed. Read-only.")]
        [Key(3)]
        public bool Cancelled { get; set; }

        [Description("When the activity started. Read-only.")]
        [Key(4)]
        public DateTimeOffset? StartTime { get; set; }

        [Description("When it ended, or null while it is still active. Read-only.")]
        [Key(5)]
        public DateTimeOffset? EndTime { get; set; }
    }
}