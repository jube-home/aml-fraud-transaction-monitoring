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

namespace Jube.Engine.Graph
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;
    using Helpers;
    using Jube.BackgroundJobs;
    using Jube.BackgroundJobs.Interfaces;
    using Jube.BackgroundJobs.Models;
    using log4net;

    public static class GraphBuildQueue
    {
        public const int Capacity = 200000;

        private static readonly ILog log = LogManager.GetLogger(typeof(GraphBuildQueue));
        private static readonly TimeSpan dropWarnInterval = TimeSpan.FromMinutes(1);
        private static readonly ConcurrentQueue<Guid> queue = new();
        private static long dropped;
        private static long enqueued;
        private static long dequeued;
        private static long maximumDepth;
        private static long droppedReported;

        public static int Count => queue.Count;

        public static long Dropped => Interlocked.Read(ref dropped);

        public static void RegisterBackgroundQueue(IBackgroundQueueRegistry queues)
        {
            queues.Register("GraphBuildQueue", Sample);
        }

        public static BackgroundQueueSample Sample()
        {
            var depth = queue.Count;
            var maximum = Interlocked.Exchange(ref maximumDepth, depth);
            var droppedTotal = Interlocked.Read(ref dropped);
            var droppedSinceLast = droppedTotal - Interlocked.Exchange(ref droppedReported, droppedTotal);

            return new BackgroundQueueSample(depth, Math.Max(maximum, depth), Interlocked.Exchange(ref enqueued, 0),
                Interlocked.Exchange(ref dequeued, 0), droppedSinceLast);
        }

        public static void Enqueue(IEnumerable<Guid> entryGuids)
        {
            foreach (var guid in entryGuids)
            {
                if (queue.Count >= Capacity)
                {
                    var total = Interlocked.Increment(ref dropped);

                    ThrottledLogger.Warn(log, "GraphBuildQueue.Dropped", dropWarnInterval,
                        $"GraphBuildQueue: the queue is full at {queue.Count} of {Capacity}, so new entries are dropped and are not graphed until a rebuild. {total} entries have been dropped since start.");

                    continue;
                }

                queue.Enqueue(guid);
                Interlocked.Increment(ref enqueued);
                RaiseMaximum(queue.Count);
            }
        }

        public static List<Guid> Drain(int maximum)
        {
            var taken = new List<Guid>();

            while (taken.Count < maximum && queue.TryDequeue(out var guid))
            {
                taken.Add(guid);
            }

            if (taken.Count > 0)
            {
                Interlocked.Add(ref dequeued, taken.Count);
            }

            return taken;
        }

        private static void RaiseMaximum(long depth)
        {
            long current;

            do
            {
                current = Interlocked.Read(ref maximumDepth);
            } while (depth > current && Interlocked.CompareExchange(ref maximumDepth, depth, current) != current);
        }
    }
}
