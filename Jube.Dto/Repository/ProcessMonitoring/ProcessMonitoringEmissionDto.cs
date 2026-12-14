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
    public class ProcessMonitoringEmissionDto
    {
        [Description("The emission id. Read-only.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The event kind id. Read-only.")]
        [Key(1)]
        public int EventKind { get; set; }

        [Description("The business key, such as the case id. Read-only.")]
        [Key(2)]
        public string? BusinessKey { get; set; }

        [Description("1 recorded, 2 failed to be recorded, 3 skipped. Read-only.")]
        [Key(3)]
        public int Status { get; set; }

        [Description("The process outbox row it became, when recorded. Read-only.")]
        [Key(4)]
        public long? OutboxId { get; set; }

        [Description("Why it failed or was skipped, as a code. Read-only.")]
        [Key(5)]
        public string? ReasonCode { get; set; }

        [Description("The event as it was, for searching and diagnosis. Read-only.")]
        [Key(6)]
        public string EventJson { get; set; } = string.Empty;

        [Description("When it happened. Read-only.")]
        [Key(7)]
        public DateTime CreatedDate { get; set; }
    }
}