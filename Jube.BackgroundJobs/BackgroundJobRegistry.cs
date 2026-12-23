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
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;

namespace Jube.BackgroundJobs
{
    public sealed class BackgroundJobRegistry(
        BackgroundJobOptions? options = null,
        IBackgroundQueueRegistry? queues = null) : IBackgroundJobRegistry
    {
        private readonly ConcurrentDictionary<string, BackgroundJob> jobs = new(StringComparer.Ordinal);

        public BackgroundJobOptions Options { get; } = options ?? new BackgroundJobOptions();

        public IBackgroundQueueRegistry Queues { get; } = queues ?? new BackgroundQueueRegistry();

        public IReadOnlyCollection<BackgroundJob> All => [.. jobs.Values];

        public BackgroundJob Register(string name, TimeSpan? runningWarnAfter = null, bool oneShot = false)
        {
            return jobs.GetOrAdd(name, n => new BackgroundJob(n, runningWarnAfter, oneShot, this));
        }

        public BackgroundJob? Find(string name)
        {
            return jobs.GetValueOrDefault(name);
        }

        public void ReportInstrumentationFailure(string message, Exception exception)
        {
            try
            {
                Options.ErrorSink?.Invoke(message, exception);
            }
            catch (Exception sinkFailure) when (sinkFailure is not OutOfMemoryException)
            {
                Trace.TraceError($"{message} The error sink then failed with {sinkFailure.GetType().Name}.");
            }
        }
    }
}