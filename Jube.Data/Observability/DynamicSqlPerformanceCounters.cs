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
using Jube.Data.Observability.Models;
using log4net;

namespace Jube.Data.Observability
{
    public static class DynamicSqlPerformanceCounters
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(DynamicSqlPerformanceCounters));

        private static readonly ConcurrentDictionary<string, DynamicSqlAccumulator> consumers =
            new(StringComparer.Ordinal);

        public static void Record(string consumer, DynamicSqlOutcome outcome, long milliseconds, long rows,
            bool rowLimitHit)
        {
            try
            {
                var accumulator = consumers.GetOrAdd(consumer, _ => new DynamicSqlAccumulator());

                Interlocked.Increment(ref accumulator.Executions);
                Interlocked.Add(ref accumulator.Rows, rows);
                Interlocked.Add(ref accumulator.TotalMilliseconds, milliseconds);

                switch (outcome)
                {
                    case DynamicSqlOutcome.Failed:
                        Interlocked.Increment(ref accumulator.Failures);
                        break;
                    case DynamicSqlOutcome.TimedOut:
                        Interlocked.Increment(ref accumulator.Timeouts);
                        break;
                    case DynamicSqlOutcome.Cancelled:
                        Interlocked.Increment(ref accumulator.Cancellations);
                        break;
                    case DynamicSqlOutcome.Succeeded:
                    default:
                        break;
                }

                if (rowLimitHit)
                {
                    Interlocked.Increment(ref accumulator.RowLimitHits);
                }

                long current;

                while (milliseconds > (current = Interlocked.Read(ref accumulator.MaximumMilliseconds)))
                {
                    if (Interlocked.CompareExchange(ref accumulator.MaximumMilliseconds, milliseconds, current) ==
                        current)
                    {
                        break;
                    }
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error("DynamicSqlPerformanceCounters: a dynamic SQL sample could not be recorded.", ex);
            }
        }

        public static List<DynamicSqlSample> Drain()
        {
            var samples = new List<DynamicSqlSample>();

            foreach (var (consumer, accumulator) in consumers)
            {
                var executions = Interlocked.Exchange(ref accumulator.Executions, 0);

                if (executions == 0)
                {
                    continue;
                }

                samples.Add(new DynamicSqlSample(consumer, executions,
                    Interlocked.Exchange(ref accumulator.Failures, 0),
                    Interlocked.Exchange(ref accumulator.Timeouts, 0),
                    Interlocked.Exchange(ref accumulator.Cancellations, 0),
                    Interlocked.Exchange(ref accumulator.RowLimitHits, 0),
                    Interlocked.Exchange(ref accumulator.Rows, 0),
                    Interlocked.Exchange(ref accumulator.TotalMilliseconds, 0),
                    Interlocked.Exchange(ref accumulator.MaximumMilliseconds, 0)));
            }

            return samples;
        }
    }
}