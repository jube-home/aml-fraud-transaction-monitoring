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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.Health
{
    [Description(
        "One check evaluated by the health endpoint: its value, the threshold it was compared with and its status.")]
    [MessagePackObject]
    public class HealthCheckDto
    {
        [Description("The stable key of the check.")]
        [Key(0)]
        public string Check { get; set; } = string.Empty;

        [Description(
            "The family of the check: 1 Runtime, 2 Engine, 3 Engine nodes, 4 Http, 5 Background jobs, 6 Queues, 7 Postgres, 8 Resp, 9 Proxy and network, 10 Etcd and Patroni, 11 Docker, 12 Archiver and case creation, 13 Logs, 14 Security, 15 Process, 16 Ask Jooby, 17 Baseline.")]
        [Key(1)]
        public int FamilyId { get; set; }

        [Description("The severity of the check: 1 Alert, 2 Note. Only a breached Alert sets breach.")]
        [Key(2)]
        public int SeverityId { get; set; }

        [Description(
            "What the value is about: a node, a model, a queue, a job, a server or a container. Empty when it is about the platform as a whole, or when the node does not report subjects.")]
        [Key(3)]
        public string? Subject { get; set; }

        [Description(
            "The single value the check reduced to over the window. Empty when there was no data or the source could not be read.")]
        [Key(4)]
        public double? Value { get; set; }

        [Description("How the value is compared with the threshold: 1 Above, 2 Below, 3 At or above, 4 At or below.")]
        [Key(5)]
        public int ComparisonId { get; set; }

        [Description("The threshold the value was compared with.")]
        [Key(6)]
        public double Threshold { get; set; }

        [Description("Where the threshold came from: 1 Default, 2 Override.")]
        [Key(7)]
        public int ThresholdSourceId { get; set; }

        [Description("The unit of the value and the threshold.")]
        [Key(8)]
        public string? Unit { get; set; }

        [Description("How many stored samples the value was reduced from.")]
        [Key(9)]
        public long? SampleCount { get; set; }

        [Description("The status of the check: 1 Ok, 2 Breached, 3 No data, 4 Timed out, 5 Errored, 6 Muted.")]
        [Key(10)]
        public int StatusId { get; set; }

        [Description("True when the value crossed an active threshold.")]
        [Key(11)]
        public bool Breached { get; set; }

        [Description("True when the source of the check did not answer in time. A timed out check never sets breach.")]
        [Key(12)]
        public bool Timeout { get; set; }

        [Description(
            "True when the source of the check failed for another reason. An errored check never sets breach.")]
        [Key(13)]
        public bool Errored { get; set; }
    }
}