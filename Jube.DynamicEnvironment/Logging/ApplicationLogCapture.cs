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

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Jube.DynamicEnvironment.Logging.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;

namespace Jube.DynamicEnvironment.Logging
{
    public static class ApplicationLogCapture
    {
        private const int MaxQueueLength = 20000;
        private static readonly ConcurrentQueue<ApplicationLogCaptureRecord> queue = new();
        private static long droppedCount;
        private static long dequeued;
        private static long droppedReported;
        private static long enqueued;
        private static long maximumDepth;
        public static long DroppedCount => Interlocked.Read(ref droppedCount);

        public static void RegisterBackgroundQueue(IBackgroundQueueRegistry queues)
        {
            queues.Register("ApplicationLogCapture", Sample);
        }

        public static BackgroundQueueSample Sample()
        {
            var depth = queue.Count;
            var maximum = Interlocked.Exchange(ref maximumDepth, depth);
            var droppedTotal = Interlocked.Read(ref droppedCount);
            var droppedSinceLast = droppedTotal - Interlocked.Exchange(ref droppedReported, droppedTotal);

            return new BackgroundQueueSample(depth, Math.Max(maximum, depth), Interlocked.Exchange(ref enqueued, 0),
                Interlocked.Exchange(ref dequeued, 0), droppedSinceLast);
        }

        public static void Enqueue(ApplicationLogCaptureRecord record)
        {
            if (queue.Count >= MaxQueueLength)
            {
                Interlocked.Increment(ref droppedCount);

                return;
            }

            queue.Enqueue(record);
            Interlocked.Increment(ref enqueued);

            var depth = queue.Count;
            long current;

            do
            {
                current = Interlocked.Read(ref maximumDepth);
            } while (depth > current && Interlocked.CompareExchange(ref maximumDepth, depth, current) != current);
        }

        public static List<ApplicationLogCaptureRecord> DrainAll()
        {
            var drained = new List<ApplicationLogCaptureRecord>();

            while (queue.TryDequeue(out var record))
            {
                drained.Add(record);
            }

            if (drained.Count > 0)
            {
                Interlocked.Add(ref dequeued, drained.Count);
            }

            return drained;
        }
    }
}