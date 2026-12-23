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

using System.Diagnostics;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;

namespace Jube.BackgroundJobs
{
    public sealed class BackgroundJob
    {
        private readonly IBackgroundJobRegistry registry;
        private readonly Dictionary<BackgroundJobErrorCategory, (string Reference, DateTime LoggedDate)> logged = new();
        private readonly Lock loggedGate = new();
        private readonly Lock gate = new();
        private readonly HashSet<BackgroundJobRun> inFlight = [];
        private int consecutiveFailures;
        private long failures;
        private long items;
        private DateTime? lastCompletedDate;
        private DateTime? lastFailedDate;
        private string? lastError;
        private DateTime? lastStartedDate;
        private bool lifecycleTracked;
        private long maximumTicks;
        private long runs;
        private long skipped;
        private long totalTicks;
        private long unexpectedEnds;
        private int workers;

        internal BackgroundJob(string name, TimeSpan? runningWarnAfter, bool oneShot, IBackgroundJobRegistry registry)
        {
            this.registry = registry;
            Name = name;
            RunningWarnAfter = runningWarnAfter;
            OneShot = oneShot;
        }

        public string Name { get; }

        public TimeSpan? RunningWarnAfter { get; }

        public bool OneShot { get; }

        public int RunsInFlight
        {
            get
            {
                lock (gate)
                {
                    return inFlight.Count;
                }
            }
        }

        public void Started()
        {
            lock (gate)
            {
                lifecycleTracked = true;
                workers++;
            }
        }

        public void Ended(Exception? exception = null, bool graceful = false)
        {
            try
            {
                var cancelled = exception is OperationCanceledException;
                var unexpected = !graceful && !cancelled && (exception != null || !OneShot);
                string? describedError = null;

                if (exception != null && !cancelled)
                {
                    describedError = Record(exception, null);
                }
                else if (unexpected)
                {
                    describedError = Record(
                        new InvalidOperationException(
                            "The job ended without being cancelled and will not be restarted."),
                        BackgroundJobErrorCategory.EndedUnexpectedly);
                }

                lock (gate)
                {
                    lifecycleTracked = true;

                    if (workers > 0)
                    {
                        workers--;
                    }

                    if (unexpected)
                    {
                        unexpectedEnds++;
                    }

                    if ((exception == null || cancelled) && !unexpected)
                    {
                        return;
                    }

                    lastFailedDate = DateTime.UtcNow;
                    lastError = describedError;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                registry.ReportInstrumentationFailure(
                    $"Background job {Name} instrumentation failed while ending the job.", ex);
            }
        }

        public BackgroundJobRun Start()
        {
            var run = new BackgroundJobRun(this);

            try
            {
                lock (gate)
                {
                    lastStartedDate = DateTime.UtcNow;
                    inFlight.Add(run);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                registry.ReportInstrumentationFailure(
                    $"Background job {Name} instrumentation failed while starting a run of the job.", ex);
            }

            return run;
        }

        public BackgroundJobSample Sample()
        {
            lock (gate)
            {
                var now = Stopwatch.GetTimestamp();
                var runningTicks = inFlight.Select(run => now - run.StartTimestamp).Prepend(0L).Max();

                var sample = new BackgroundJobSample(Name, !lifecycleTracked || workers > 0, workers, runs, failures,
                    skipped, items, ToMilliseconds(totalTicks), ToMilliseconds(maximumTicks),
                    ToMilliseconds(runningTicks), consecutiveFailures, lastStartedDate, lastCompletedDate,
                    lastFailedDate, lastError, unexpectedEnds > 0, RunningWarnAfter, OneShot);

                runs = 0;
                failures = 0;
                skipped = 0;
                items = 0;
                totalTicks = 0;
                maximumTicks = 0;

                return sample;
            }
        }

        internal void Complete(BackgroundJobRun run, long startTimestamp, long itemCount, bool wasSkipped,
            Exception? failure)
        {
            try
            {
                var ticks = Stopwatch.GetTimestamp() - startTimestamp;
                var describedError = failure != null ? Record(failure, null) : null;

                lock (gate)
                {
                    inFlight.Remove(run);
                    runs++;
                    items += itemCount;
                    totalTicks += ticks;

                    if (ticks > maximumTicks)
                    {
                        maximumTicks = ticks;
                    }

                    lastCompletedDate = DateTime.UtcNow;

                    if (failure != null)
                    {
                        failures++;
                        consecutiveFailures++;
                        lastFailedDate = lastCompletedDate;
                        lastError = describedError;
                    }
                    else
                    {
                        if (wasSkipped)
                        {
                            skipped++;
                        }

                        consecutiveFailures = 0;
                    }
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                registry.ReportInstrumentationFailure(
                    $"Background job {Name} instrumentation failed while completing a run of the job.", ex);
            }
        }

        private static long ToMilliseconds(long ticks)
        {
            return (long)Math.Round(ticks * 1000.0 / Stopwatch.Frequency);
        }

        private string Record(Exception exception, BackgroundJobErrorCategory? categoryOverride)
        {
            var category = categoryOverride ?? BackgroundJobErrors.Classify(exception, registry.Options.SqlStateReader);
            var reference = BackgroundJobErrors.NewReference();
            var write = false;

            try
            {
                var now = DateTime.UtcNow;

                lock (loggedGate)
                {
                    if (logged.TryGetValue(category, out var previous) &&
                        now - previous.LoggedDate < registry.Options.ErrorLogInterval)
                    {
                        reference = previous.Reference;
                    }
                    else
                    {
                        logged[category] = (reference, now);
                        write = true;
                    }
                }

                if (write)
                {
                    registry.Options.ErrorSink?.Invoke(
                        $"Background job {Name} failed (ref {reference}), category {category}.", exception);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                registry.ReportInstrumentationFailure(
                    $"Background job {Name} instrumentation failed while recording an error.", ex);
            }

            return BackgroundJobErrors.Format(category, reference);
        }
    }
}