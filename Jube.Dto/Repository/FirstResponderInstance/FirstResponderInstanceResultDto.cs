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

namespace Jube.Dto.Repository.FirstResponderInstance
{
    [Description(
        "One check that matched in a run of the first responder report: the value it reduced to and the threshold it was compared with.")]
    [MessagePackObject]
    public class FirstResponderInstanceResultDto
    {
        [Description("The identity of the result.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The stable key of the check.")]
        [Key(1)]
        public string CheckKey { get; set; } = string.Empty;

        [Description("What the match means, in a few words.")]
        [Key(2)]
        public string Title { get; set; } = string.Empty;

        [Description("How the value is worked out and why crossing the threshold matters.")]
        [Key(3)]
        public string Meaning { get; set; } = string.Empty;

        [Description(
            "The family of the check: 1 Runtime, 2 Engine, 3 Engine nodes, 4 Http, 5 Background jobs, 6 Queues, 7 Postgres, 8 Resp, 9 Proxy and network, 10 Etcd and Patroni, 11 Docker, 12 Archiver and case creation, 13 Logs, 14 Security, 15 Process, 16 Ask Jooby, 17 Baseline.")]
        [Key(4)]
        public int FamilyId { get; set; }

        [Description("The severity of the match: 1 Alert, 2 Note.")]
        [Key(5)]
        public int SeverityId { get; set; }

        [Description(
            "What the value is about: a node, a model, a queue, a job, a server or a container. Empty when it is about the platform as a whole.")]
        [Key(6)]
        public string? Subject { get; set; }

        [Description("The single value the check reduced to over the window.")]
        [Key(7)]
        public double Value { get; set; }

        [Description("The threshold the value was compared with.")]
        [Key(8)]
        public double Threshold { get; set; }

        [Description("How the value was compared with the threshold: 1 Above, 2 Below, 3 At or above, 4 At or below.")]
        [Key(9)]
        public int ComparisonId { get; set; }

        [Description("Where the threshold came from: 1 Default, 2 Override.")]
        [Key(10)]
        public int ThresholdSourceId { get; set; }

        [Description("The unit of the value and the threshold.")]
        [Key(11)]
        public string? Unit { get; set; }

        [Description("How many stored samples the value was reduced from.")]
        [Key(12)]
        public long SampleCount { get; set; }

        [Description("For a baseline check, the mean of the retained history before the window.")]
        [Key(13)]
        public double? BaselineMean { get; set; }

        [Description("For a baseline check, the standard deviation of the retained history before the window.")]
        [Key(14)]
        public double? BaselineStandardDeviation { get; set; }

        [Description("When the result was written, in UTC.")]
        [Key(15)]
        public DateTime CreatedDate { get; set; }

        [Description(
            "The value the same check reduced to for the same subject over the contrast window. Empty when there was nothing to evaluate there.")]
        [Key(16)]
        public double? ContrastValue { get; set; }

        [Description(
            "True when the contrast value also crossed the threshold, so the match is ongoing; false when it did not, so the match is new; empty when there is no contrast value.")]
        [Key(17)]
        public bool? ContrastMatched { get; set; }
    }
}