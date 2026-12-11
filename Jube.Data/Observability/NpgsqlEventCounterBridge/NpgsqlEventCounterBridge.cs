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
using System.Diagnostics.Metrics;
using System.Diagnostics.Tracing;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading;
using Jube.Data.Observability.NpgsqlEventCounterBridge.Models;

namespace Jube.Data.Observability.NpgsqlEventCounterBridge
{
    public static class NpgsqlEventCounterBridge
    {
        private static readonly HashSet<string> incrementingCounterNames =
            new(StringComparer.Ordinal) { "bytes-written-per-second", "bytes-read-per-second", "commands-per-second" };

        private static readonly string[] pooledCounterNames = ["busy-connections", "idle-connections"];

        private static readonly Dictionary<string, Counter<double>> counters = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, Histogram<double>> histograms = new(StringComparer.Ordinal);
        private static readonly Lock instrumentLock = new();
        private static readonly Lock startLock = new();
        private static readonly ConcurrentDictionary<string, double> poolGauges = new(StringComparer.Ordinal);
        private static readonly Regex maximumPoolSize = new(@"Maximum\s+Pool\s+Size\s*=\s*(\d+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        private const int DefaultMaximumPoolSize = 100;
        private static EventListener listener;

        public static NpgsqlPoolUsage PoolUsage()
        {
            double busy = 0, idle = 0;
            long maximum = 0;
            var pools = new HashSet<string>(StringComparer.Ordinal);
            var seen = false;

            foreach (var gauge in poolGauges)
            {
                var isBusy = gauge.Key.StartsWith("busy-connections", StringComparison.Ordinal);
                var isIdle = gauge.Key.StartsWith("idle-connections", StringComparison.Ordinal);

                if (!isBusy && !isIdle)
                {
                    continue;
                }

                seen = true;

                if (isBusy)
                {
                    busy += gauge.Value;
                }
                else
                {
                    idle += gauge.Value;
                }

                var pool = gauge.Key[(isBusy ? "busy-connections".Length : "idle-connections".Length)..];

                if (!pools.Add(pool))
                {
                    continue;
                }

                maximum += MaximumFor(pool);
            }

            return seen ? new NpgsqlPoolUsage((long)Math.Round(busy), (long)Math.Round(idle), maximum, pools.Count) : null;
        }

        private static long MaximumFor(string pool)
        {
            try
            {
                var match = maximumPoolSize.Match(pool);

                return match.Success && long.TryParse(match.Groups[1].Value, out var value)
                    ? value
                    : DefaultMaximumPoolSize;
            }
            catch (RegexMatchTimeoutException)
            {
                return DefaultMaximumPoolSize;
            }
        }

        public static void Start()
        {
            lock (startLock)
            {
                listener?.Dispose();
                listener = new Listener();
            }
        }

        internal static void Record(string counterName, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return;
            }

            if (counterName.StartsWith("busy-connections", StringComparison.Ordinal) ||
                counterName.StartsWith("idle-connections", StringComparison.Ordinal))
            {
                poolGauges[counterName] = value;
            }

            var metricName = MetricNameFor(counterName);

            if (incrementingCounterNames.Contains(counterName))
            {
                GetCounter(metricName).Add(value);
            }
            else
            {
                GetHistogram(metricName).Record(value);
            }
        }

        public static string MetricNameFor(string counterName)
        {
            var pooled = pooledCounterNames.FirstOrDefault(name =>
                counterName.StartsWith(name, StringComparison.Ordinal));

            return "jube.postgres.client." + (pooled ?? counterName).Replace('-', '_');
        }

        private static Counter<double> GetCounter(string metricName)
        {
            lock (instrumentLock)
            {
                if (counters.TryGetValue(metricName, out var counter))
                {
                    return counter;
                }

                counter = DataDiagnostics.Meter.CreateCounter<double>(metricName);
                counters[metricName] = counter;

                return counter;
            }
        }

        private static Histogram<double> GetHistogram(string metricName)
        {
            lock (instrumentLock)
            {
                if (histograms.TryGetValue(metricName, out var histogram))
                {
                    return histogram;
                }

                histogram = DataDiagnostics.Meter.CreateHistogram<double>(metricName);
                histograms[metricName] = histogram;

                return histogram;
            }
        }
    }

}
