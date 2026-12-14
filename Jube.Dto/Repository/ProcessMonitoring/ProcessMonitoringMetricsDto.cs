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
    public class ProcessMonitoringMetricsDto
    {
        [Description("When this node started counting. Counters are per node and reset on restart. Read-only.")]
        [Key(0)]
        public DateTime Since { get; set; }

        [Description("Instances this node started. Read-only.")]
        [Key(1)]
        public long InstancesStarted { get; set; }

        [Description("Steps this node completed. Read-only.")]
        [Key(2)]
        public long StepsCompleted { get; set; }

        [Description("Steps this node ended with a modelled error. Read-only.")]
        [Key(3)]
        public long StepsModelledError { get; set; }

        [Description("Steps this node failed. Read-only.")]
        [Key(4)]
        public long StepsFailed { get; set; }

        [Description("Events this node fully handled. Read-only.")]
        [Key(5)]
        public long EventsDone { get; set; }

        [Description("Events this node held back for capacity. Read-only.")]
        [Key(6)]
        public long EventsDeferred { get; set; }

        [Description("Events this node scheduled for another attempt. Read-only.")]
        [Key(7)]
        public long EventsRetried { get; set; }

        [Description("Events this node declared dead. Read-only.")]
        [Key(8)]
        public long EventsDead { get; set; }
    }
}