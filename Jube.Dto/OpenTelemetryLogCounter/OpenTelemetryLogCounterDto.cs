/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Interfaces;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.OpenTelemetryLogCounter
{
    [FormEndpoint("OpenTelemetryLogCounter")]
    [FormKeys(Id = nameof(Id), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Audit", Order = 90, Collapsed = true)]
    [MessagePackObject]
    public class OpenTelemetryLogCounterDto : IUpdated, IActivatable, ILockable
    {
        [Description("The OpenTelemetry counter name incremented on a match, e.g. " +
                     "\"jube.logcounter.postgres_deadlock\". Unique among active rows, ignoring case. Letters, digits, '.', '_' and '-' only, " +
                     "matching OpenTelemetry instrument-name conventions.")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "jube.logcounter.postgres_deadlock")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(0)]
        public string? Name { get; set; }

        [Description("Optional free-text description of what this Open Telemetry Log Counter is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(12)]
        public string? Description { get; set; }

        [Description("A .NET regular expression checked against every unstructured log line/message reaching " +
                     "this instance (ApplicationLogEntry, PostgresLogEntry, ContainerLogEntry, " +
                     "RespSlowOperation, EtcdClusterEvent, PatroniClusterEvent). Every match increments Name " +
                     "by one. Must compile -- validated at save time, not at match time. Matching runs in linear time where the pattern allows it; patterns using lookarounds, backreferences or atomic groups fall back to a backtracking matcher capped at 100 ms per line, and a rule that times out five lines in a row is suspended until the next one-minute refresh.")]
        [FormField(Group = "Identity", Order = 20, Widget = "textarea", Placeholder = "deadlock detected")]
        [ListColumn(Order = 20, Title = "Regex")]
        [Key(1)]
        public string? Regex { get; set; }

        [Description("When true, this rule is checked against incoming log lines. When false, it is ignored " +
                     "(and its counter simply stops incrementing -- the row is not deleted).")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [ListColumn(Order = 30, Title = "Active")]
        [Key(2)]
        public bool Active { get; set; }

        [Description("When true, this row is locked and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 40, Widget = "switch")]
        [NewDefault(false)]
        [Key(3)]
        public bool Locked { get; set; }

        [Description("Server-assigned row identifier. Read-only.")]
        [Key(4)]
        public int Id { get; set; }

        [Description("User who created this row. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 10)]
        [Key(5)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) this row was created. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20)]
        [Key(6)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("User who last updated this row. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30)]
        [Key(7)]
        public string? UpdatedUser { get; set; }

        [Description("Timestamp (UTC) this row was last updated. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 40)]
        [Key(8)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned optimistic-concurrency version number. Read-only.")]
        [FormField(Group = "Audit", Order = 50)]
        [Key(9)]
        public int Version { get; set; }

        [Description("User who removed this row, if soft-deleted. Server-assigned. Read-only.")]
        [Key(10)]
        public string? DeletedUser { get; set; }

        [Description("Timestamp (UTC) this row was removed, if applicable. Server-assigned. Read-only.")]
        [Key(11)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}