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
    public class ProcessInstanceIncidentDto
    {
        [Description("The engine incident id. Read-only.")]
        [Key(0)]
        public string Id { get; set; } = string.Empty;

        [Description("The incident type, for example failedExternalTask. Read-only.")]
        [Key(1)]
        public string Type { get; set; } = string.Empty;

        [Description(
            "A short description; never raw engine or database text beyond what the engine reports. Read-only.")]
        [Key(2)]
        public string? Message { get; set; }

        [Description("The activity the incident is on. Read-only.")]
        [Key(3)]
        public string? ActivityId { get; set; }

        [Description("When it was raised. Read-only.")]
        [Key(4)]
        public DateTimeOffset? Timestamp { get; set; }

        [Description("True while it is unresolved. Read-only.")]
        [Key(5)]
        public bool Open { get; set; }

        [Description("True when the caller may retry it and it is a failed step. Read-only.")]
        [Key(6)]
        public bool CanRetry { get; set; }
    }
}