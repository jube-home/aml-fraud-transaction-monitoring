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

using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery.Models;
using Jube.Data.Query.GetFirstResponderRuntimeObservationsQuery;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public sealed class RuntimeCheckSource : IFirstResponderCheckSource
    {
        public const string Source = "Runtime";
        public const string QueueLengthMean = "Runtime.ThreadPoolQueueLengthMean";
        public const string QueueLengthMaximum = "Runtime.ThreadPoolQueueLengthMaximum";
        public const string WorkersBusyPerCore = "Runtime.ThreadPoolWorkersBusyPerCore";
        public const string ThrottledPeriods = "Runtime.ContainerCpuThrottledPeriods";
        public const string GcPauseShare = "Runtime.GcPauseShare";
        public const string CpuShare = "Runtime.CpuShare";
        public const string MemoryShare = "Runtime.ContainerMemoryShare";
        public const string LockContentionsPerSecond = "Runtime.LockContentionsPerSecond";

        private static readonly IReadOnlyList<FirstResponderCheck> checks =
        [
            Alert(QueueLengthMean, FirstResponderComparison.Above, 1, "count",
                "Work is queueing for a thread pool thread",
                "The mean number of work items waiting in the .NET thread pool queue of a node over the window. A healthy node keeps this at zero; a mean above one means requests and timers are waiting for a thread, which delays responses and makes timeouts fire late."),
            Alert(QueueLengthMaximum, FirstResponderComparison.Above, 100, "count",
                "The thread pool queue spiked",
                "The largest number of work items seen waiting in the .NET thread pool queue of a node in the window. A burst this deep means the node was starved of threads for at least one sample."),
            Alert(WorkersBusyPerCore, FirstResponderComparison.Above, 8, "threads per core",
                "Many more busy threads than cores",
                "The most thread pool workers busy at once on a node, divided by its processor count. Well above the core count means threads are blocked rather than working."),
            Alert(ThrottledPeriods, FirstResponderComparison.Above, 0, "count",
                "The container was throttled for CPU",
                "The number of scheduler periods in the window in which the container of a node used its whole CPU quota and was paused until the next period. Any throttling adds pauses of up to a period to every request."),
            Alert(GcPauseShare, FirstResponderComparison.Above, 5, "percent",
                "Garbage collection is pausing the node",
                "The share of the window a node spent paused for garbage collection."),
            Alert(CpuShare, FirstResponderComparison.Above, 85, "percent",
                "The node is close to all of its CPU",
                "The CPU time a node used over the window as a share of what its cores, or its container limit, allow."),
            Alert(MemoryShare, FirstResponderComparison.Above, 90, "percent",
                "The container is close to its memory limit",
                "The highest memory use of the container of a node in the window as a share of its limit. At the limit the container is killed."),
            Alert(LockContentionsPerSecond, FirstResponderComparison.Above, 500, "per second",
                "Threads are contending for locks",
                "The number of times per second a thread on a node had to wait for a lock held by another."),
            FirstResponderSourceChecks.Freshness(Source, FirstResponderFamily.Runtime, ".NET runtime metrics"),
            FirstResponderSourceChecks.Failed(Source, FirstResponderFamily.Runtime, "the .NET runtime")
        ];

        public string Name => Source;

        public IReadOnlyList<FirstResponderCheck> Checks => checks;

        public static IReadOnlyList<FirstResponderObservation> Observe(
            IEnumerable<GetFirstResponderRuntimeObservationsQueryDto> rows)
        {
            var observations = new List<FirstResponderObservation>();

            foreach (var row in rows)
            {
                Add(observations, QueueLengthMean, row, row.QueueLengthMean);
                Add(observations, QueueLengthMaximum, row, row.QueueLengthMaximum);

                Add(observations, WorkersBusyPerCore, row,
                    row.WorkersBusyMaximum is null || row.ProcessorCount is null or <= 0
                        ? null
                        : row.WorkersBusyMaximum / row.ProcessorCount);

                Add(observations, MemoryShare, row, row.MemoryShareMaximum * 100d);

                if (row.SpanSeconds is not > 0)
                {
                    continue;
                }

                var cores = row.ContainerCpuLimitCores is > 0 ? row.ContainerCpuLimitCores : row.ProcessorCount;

                Add(observations, ThrottledPeriods, row, row.ThrottledPeriods);
                Add(observations, GcPauseShare, row, row.GcPauseMicroseconds / (row.SpanSeconds * 1_000_000d) * 100d);

                Add(observations, CpuShare, row,
                    cores is > 0 ? row.CpuMicroseconds / (row.SpanSeconds * 1_000_000d * cores) * 100d : null);

                Add(observations, LockContentionsPerSecond, row, row.LockContentions / row.SpanSeconds);
            }

            return observations;
        }

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            var rows = await new GetFirstResponderRuntimeObservationsQuery(dbContext)
                .ExecuteAsync(window.From, window.To, token).ConfigureAwait(false);

            var last = await new GetFirstResponderLastSampleDateQuery(dbContext)
                .ExecuteAsync(FirstResponderSampledTable.DotNetRuntimeMetric, window.To, token).ConfigureAwait(false);

            var observations = new List<FirstResponderObservation>(Observe(rows));
            var freshness = FirstResponderSourceChecks.FreshnessObservation(Source, last.LastSampleDate, window, true);

            if (freshness is not null)
            {
                observations.Add(freshness);
            }

            return observations;
        }

        private static FirstResponderCheck Alert(string key, FirstResponderComparison comparison, double threshold,
            string unit, string title, string meaning)
        {
            return new FirstResponderCheck(key, FirstResponderFamily.Runtime, FirstResponderSeverity.Alert, comparison,
                threshold, unit, title, meaning);
        }

        private static void Add(List<FirstResponderObservation> observations, string key,
            GetFirstResponderRuntimeObservationsQueryDto row, double? value)
        {
            if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            {
                return;
            }

            observations.Add(new FirstResponderObservation(key, row.Instance, value.Value, row.Samples));
        }
    }
}
