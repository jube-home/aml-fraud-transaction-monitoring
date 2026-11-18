/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Diagnostics.Metrics;
using Jube.Service.Process.Models;

namespace Jube.Service.Process
{
    public static class ProcessMetrics
    {
        public const string Name = "Jube.Process";

        private static readonly Meter meter = new(Name);
        private static readonly Counter<long> instances = meter.CreateCounter<long>("jube.process.instances.started");
        private static readonly Counter<long> steps = meter.CreateCounter<long>("jube.process.steps");
        private static readonly Counter<long> events = meter.CreateCounter<long>("jube.process.events");

        private static readonly DateTime since = DateTime.UtcNow;
        private static long instancesStarted;
        private static long stepsCompleted;
        private static long stepsBpmnError;
        private static long stepsFailed;
        private static long eventsDone;
        private static long eventsDeferred;
        private static long eventsRetried;
        private static long eventsDead;

        public static void InstanceStarted()
        {
            Interlocked.Increment(ref instancesStarted);
            instances.Add(1);
        }

        public static void Step(string outcome)
        {
            switch (outcome)
            {
                case "completed":
                    Interlocked.Increment(ref stepsCompleted);
                    break;
                case "bpmn_error":
                    Interlocked.Increment(ref stepsBpmnError);
                    break;
                default:
                    Interlocked.Increment(ref stepsFailed);
                    break;
            }

            steps.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
        }

        public static void Event(string result)
        {
            switch (result)
            {
                case "done":
                    Interlocked.Increment(ref eventsDone);
                    break;
                case "deferred":
                    Interlocked.Increment(ref eventsDeferred);
                    break;
                case "retried":
                    Interlocked.Increment(ref eventsRetried);
                    break;
                default:
                    Interlocked.Increment(ref eventsDead);
                    break;
            }

            events.Add(1, new KeyValuePair<string, object?>("result", result));
        }

        public static ProcessMetricsSnapshot Snapshot()
        {
            return new ProcessMetricsSnapshot(since, Interlocked.Read(ref instancesStarted),
                Interlocked.Read(ref stepsCompleted), Interlocked.Read(ref stepsBpmnError),
                Interlocked.Read(ref stepsFailed), Interlocked.Read(ref eventsDone),
                Interlocked.Read(ref eventsDeferred), Interlocked.Read(ref eventsRetried),
                Interlocked.Read(ref eventsDead));
        }
    }
}
