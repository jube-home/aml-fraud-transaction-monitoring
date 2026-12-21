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

namespace Jube.Dto.Repository.ProcessMonitoring
{
    [MessagePackObject]
    public class ProcessMonitoringDefinitionSummaryDto
    {
        [Description("The process id. Read-only.")]
        [Key(0)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("The approved version number, or null when none is approved. Read-only.")]
        [Key(1)]
        public int? ApprovedVersion { get; set; }

        [Description("How many instances Jube has started. Read-only.")]
        [Key(2)]
        public int InstancesStarted { get; set; }

        [Description("When the latest instance was started. Read-only.")]
        [Key(3)]
        public DateTime? LastStarted { get; set; }

        [Description(
            "The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(4)]
        public string? DefinitionName { get; set; }
    }
}