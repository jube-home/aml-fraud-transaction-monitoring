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
    public class ProcessMonitoringOutboxSummaryDto
    {
        [Description("Events waiting to be matched to hooks. Read-only.")]
        [Key(0)]
        public int Pending { get; set; }

        [Description("Events a starter holds now. Read-only.")]
        [Key(1)]
        public int Processing { get; set; }

        [Description("Events fully handled. Read-only.")]
        [Key(2)]
        public int Done { get; set; }

        [Description("Events that failed repeatedly and are dead. Read-only.")]
        [Key(3)]
        public int Dead { get; set; }

        [Description("Seconds the oldest pending event has waited, or null when none waits. Read-only.")]
        [Key(4)]
        public long? OldestPendingSeconds { get; set; }
    }
}