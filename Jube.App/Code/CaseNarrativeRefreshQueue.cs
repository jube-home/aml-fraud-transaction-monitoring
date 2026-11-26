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
using System.Collections.Concurrent;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;
using log4net;

namespace Jube.App.Code
{
    public sealed class CaseNarrativeRefreshQueue
    {
        private const int Capacity = 200;
        private static readonly ILog log = LogManager.GetLogger(typeof(CaseNarrativeRefreshQueue));
        private static readonly System.TimeSpan rejectWarnInterval = System.TimeSpan.FromMinutes(1);

        private readonly Channel<int> channel = Channel.CreateBounded<int>(
            new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

        private readonly ConcurrentDictionary<int, byte> pending = new();
        private long dequeued;
        private long dropped;
        private long enqueued;
        private long maximumDepth;

        public CaseNarrativeRefreshQueue(IBackgroundJobRegistry backgroundJobs)
        {
            backgroundJobs.Queues.Register("CaseNarrativeRefreshQueue", Sample);
        }

        public BackgroundQueueSample Sample()
        {
            var depth = channel.Reader.Count;
            var maximum = Interlocked.Exchange(ref maximumDepth, depth);

            return new BackgroundQueueSample(depth, Math.Max(maximum, depth), Interlocked.Exchange(ref enqueued, 0),
                Interlocked.Exchange(ref dequeued, 0), Interlocked.Exchange(ref dropped, 0));
        }

        public bool TryEnqueue(int caseId)
        {
            if (!pending.TryAdd(caseId, 0))
            {
                return false;
            }

            if (channel.Writer.TryWrite(caseId))
            {
                Interlocked.Increment(ref enqueued);
                RaiseMaximum(channel.Reader.Count);

                return true;
            }

            pending.TryRemove(caseId, out _);
            Interlocked.Increment(ref dropped);

            ThrottledLogger.Warn(log, "CaseNarrativeRefreshQueue.Rejected", rejectWarnInterval,
                $"CaseNarrativeRefreshQueue: the queue is full at {Capacity} cases, so a narrative refresh request was rejected (case {caseId}) and the case narrative will not refresh until it is asked for again.");

            return false;
        }

        public void Complete(int caseId)
        {
            pending.TryRemove(caseId, out _);
        }

        public async IAsyncEnumerable<int> ReadAllAsync([EnumeratorCancellation] CancellationToken token)
        {
            await foreach (var caseId in channel.Reader.ReadAllAsync(token))
            {
                Interlocked.Increment(ref dequeued);

                yield return caseId;
            }
        }

        private void RaiseMaximum(long depth)
        {
            long current;

            do
            {
                current = Interlocked.Read(ref maximumDepth);
            } while (depth > current && Interlocked.CompareExchange(ref maximumDepth, depth, current) != current);
        }
    }
}
