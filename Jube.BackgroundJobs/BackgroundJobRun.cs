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
using System.Diagnostics;

namespace Jube.BackgroundJobs
{
    public sealed class BackgroundJobRun : IDisposable
    {
        private readonly BackgroundJob job;
        private Exception? failure;
        private long items;
        private int completed;
        private bool skipped;

        internal BackgroundJobRun(BackgroundJob job)
        {
            this.job = job;
            StartTimestamp = Stopwatch.GetTimestamp();
        }

        internal long StartTimestamp { get; }

        public long ItemCount => Interlocked.Read(ref items);

        public void Items(long count)
        {
            Interlocked.Add(ref items, count);
        }

        public void Skipped()
        {
            skipped = true;
        }

        public void Failed(Exception exception)
        {
            failure = exception;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref completed, 1) == 1)
            {
                return;
            }

            job.Complete(this, StartTimestamp, Interlocked.Read(ref items), skipped, failure);
        }
    }
}
