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
using System.Collections.Concurrent;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;
using log4net;

namespace Jube.BackgroundJobs
{
    public sealed class BackgroundQueueRegistry : IBackgroundQueueRegistry
    {
        private readonly ConcurrentDictionary<string, Func<BackgroundQueueSample>> samplers =
            new(StringComparer.Ordinal);

        private readonly TimeSpan samplerFailureWarnInterval = TimeSpan.FromMinutes(15);

        public IReadOnlyCollection<string> Names => [.. samplers.Keys.OrderBy(name => name, StringComparer.Ordinal)];

        public void Register(string name, Func<BackgroundQueueSample> sampler)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(sampler);

            samplers[name] = sampler;
        }

        public bool Unregister(string name)
        {
            return samplers.TryRemove(name, out _);
        }

        public IReadOnlyList<(string Name, BackgroundQueueSample Sample)> SampleAll(ILog? log = null)
        {
            var results = new List<(string, BackgroundQueueSample)>();

            foreach (var pair in samplers.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                try
                {
                    var sample = pair.Value();

                    if (sample != null)
                    {
                        results.Add((pair.Key, sample));
                    }
                }
                catch (Exception ex)
                {
                    try
                    {
                        if (log != null)
                        {
                            ThrottledLogger.Warn(log, "BackgroundQueue.SamplerFailed:" + pair.Key,
                                samplerFailureWarnInterval,
                                $"Background queue sampler {pair.Key} threw {ex.GetType().Name}: {ex.Message.ReplaceLineEndings(" ")}. " +
                                "Its row is skipped for this minute; the queue itself is unaffected.");
                        }
                    }
                    catch (Exception logFailure)
                    {
                        Trace.TraceError(
                            $"Background queue sampler {pair.Key} failure could not be logged: {logFailure.GetType().Name}.");
                    }
                }
            }

            return results;
        }
    }
}