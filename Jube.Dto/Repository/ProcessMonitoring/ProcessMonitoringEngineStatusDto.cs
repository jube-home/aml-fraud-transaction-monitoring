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
    public class ProcessMonitoringEngineStatusDto
    {
        [Description("Whether the engine answered at all. Read-only.")]
        [Key(0)]
        public bool Reachable { get; set; }

        [Description("Whether it accepted the service credentials. Read-only.")]
        [Key(1)]
        public bool Authenticated { get; set; }

        [Description("The engine version it reported, when it answered. Read-only.")]
        [Key(2)]
        public string? Version { get; set; }

        [Description("How long the health call took, in milliseconds. Read-only.")]
        [Key(3)]
        public long RoundTripMilliseconds { get; set; }

        [Description("A short reason in words when it is not healthy; never raw error text. Read-only.")]
        [Key(4)]
        public string? Problem { get; set; }
    }
}