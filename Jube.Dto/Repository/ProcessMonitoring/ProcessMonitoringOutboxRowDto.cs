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
    public class ProcessMonitoringOutboxRowDto
    {
        [Description("The event id. Read-only.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The event kind: 1 case created, 2 case status changed, 3 case closed. Read-only.")]
        [Key(1)]
        public int EventKind { get; set; }

        [Description("The business key, such as the case id. Read-only.")]
        [Key(2)]
        public string BusinessKey { get; set; } = string.Empty;

        [Description("1 pending, 2 processing, 3 done, 4 dead. Read-only.")]
        [Key(3)]
        public int Status { get; set; }

        [Description("How many times handling has been attempted. Read-only.")]
        [Key(4)]
        public int Attempts { get; set; }

        [Description("Why it is dead or last failed, as a code. Read-only.")]
        [Key(5)]
        public string? ReasonCode { get; set; }

        [Description("When the event was written. Read-only.")]
        [Key(6)]
        public DateTime CreatedDate { get; set; }

        [Description("When it will next be tried. Read-only.")]
        [Key(7)]
        public DateTime NextAttemptDate { get; set; }

        [Description("How many hooks matched it, when handled. Read-only.")]
        [Key(8)]
        public int? HooksMatched { get; set; }

        [Description("How many of them started or correlated a process. Read-only.")]
        [Key(9)]
        public int? HooksFired { get; set; }
    }
}