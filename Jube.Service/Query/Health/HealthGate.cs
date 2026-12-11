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
using Jube.Data.Context;
using Jube.Dto.Query.Health;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Query.Health.Models;
using log4net;

namespace Jube.Service.Query.Health
{
    public sealed class HealthGate : IDisposable
    {
        public static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(10);

        private readonly Dictionary<string, HealthCacheEntry> cache = new(StringComparer.Ordinal);
        private readonly Func<DbContext> contextFactory;
        private readonly Dictionary<string, Task<HealthDto>> inFlight = new(StringComparer.Ordinal);
        private readonly ILog log;
        private readonly SemaphoreSlim requests;
        private readonly SemaphoreSlim slots;
        private readonly IReadOnlyList<IFirstResponderCheckSource> sources;
        private readonly CancellationToken stopping;
        private readonly Lock sync = new();

        public HealthGate(HealthOptions options, Func<DbContext> contextFactory, ILog log, CancellationToken stopping,
            IReadOnlyList<IFirstResponderCheckSource>? sources = null)
        {
            Options = options;
            this.contextFactory = contextFactory;
            this.log = log;
            this.stopping = stopping;
            this.sources = sources ?? FirstResponderCatalogue.Sources;
            slots = new SemaphoreSlim(options.MaxConcurrentSources, options.MaxConcurrentSources);
            requests = new SemaphoreSlim(options.MaxConcurrentRequests, options.MaxConcurrentRequests);
        }

        public HealthOptions Options { get; }

        public void Dispose()
        {
            slots.Dispose();
            requests.Dispose();
        }

        public async Task<HealthDto?> EvaluateAsync(int windowMinutes, IReadOnlyCollection<int> families,
            CancellationToken token)
        {
            var key = Key(windowMinutes, families);
            Task<HealthDto>? running;

            lock (sync)
            {
                if (TryCached(key, out var cached))
                {
                    return cached;
                }

                running = inFlight.GetValueOrDefault(key);
            }

            if (running is not null)
            {
                return await running.WaitAsync(token).ConfigureAwait(false);
            }

            if (!await requests.WaitAsync(Options.GateWait, token).ConfigureAwait(false))
            {
                return null;
            }

            TaskCompletionSource<HealthDto>? owned = null;

            lock (sync)
            {
                if (TryCached(key, out var cached))
                {
                    requests.Release();

                    return cached;
                }

                running = inFlight.GetValueOrDefault(key);

                if (running is null)
                {
                    owned = new TaskCompletionSource<HealthDto>(TaskCreationOptions.RunContinuationsAsynchronously);
                    running = owned.Task;
                    inFlight[key] = running;
                }
            }

            if (owned is null)
            {
                requests.Release();
            }
            else
            {
                _ = CompleteAsync(owned, key, windowMinutes, families);
            }

            return await running.WaitAsync(token).ConfigureAwait(false);
        }

        private async Task CompleteAsync(TaskCompletionSource<HealthDto> owned, string key, int windowMinutes,
            IReadOnlyCollection<int> families)
        {
            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stopping);
                deadline.CancelAfter(Options.Timeout);

                var result = await RunAsync(windowMinutes, families, deadline.Token).ConfigureAwait(false);

                lock (sync)
                {
                    if (Options.Cache > TimeSpan.Zero)
                    {
                        Prune();
                        cache[key] = new HealthCacheEntry(result, DateTime.UtcNow);
                    }

                    inFlight.Remove(key);
                }

                owned.TrySetResult(result);
            }
            catch (OperationCanceledException ex)
            {
                lock (sync)
                {
                    inFlight.Remove(key);
                }

                owned.TrySetCanceled(ex.CancellationToken);
            }
            catch (Exception ex)
            {
                lock (sync)
                {
                    inFlight.Remove(key);
                }

                log.Error("HealthGate: the evaluation failed.", ex);

                owned.TrySetException(ex);
            }
            finally
            {
                requests.Release();
            }
        }

        private async Task<HealthDto> RunAsync(int windowMinutes, IReadOnlyCollection<int> families,
            CancellationToken deadline)
        {
            var started = Stopwatch.GetTimestamp();
            var now = DateTime.UtcNow;
            var window = new FirstResponderWindow(now.AddMinutes(-windowMinutes), now);

            IReadOnlyList<IFirstResponderCheckSource> selected = families.Count == 0
                ? sources
                : [.. sources.Where(w => w.Checks.Any(c => families.Contains((int)c.Family)))];

            var thresholds = await LoadThresholdsAsync(deadline).ConfigureAwait(false);

            var outcomes = await HealthFanOut.RunAsync(selected, contextFactory, window,
                thresholds ?? FirstResponderThresholdSet.Empty, Options.SourceTimeout, slots, log, deadline,
                stopping).ConfigureAwait(false);

            return HealthMapper.ToDto(window, selected, outcomes, families, thresholds,
                Stopwatch.GetElapsedTime(started));
        }

        private async Task<FirstResponderThresholdSet?> LoadThresholdsAsync(CancellationToken deadline)
        {
            try
            {
                await using var dbContext = contextFactory();

                return await FirstResponderThresholdLoader.LoadAsync(dbContext, log, deadline).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!stopping.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error("HealthGate: the threshold overrides could not be read, so every check uses its default.",
                    ex);

                return null;
            }
        }

        private bool TryCached(string key, out HealthDto cached)
        {
            if (Options.Cache > TimeSpan.Zero && cache.TryGetValue(key, out var entry)
                                              && DateTime.UtcNow - entry.CreatedDate < Options.Cache)
            {
                cached = HealthMapper.AsCached(entry.Result);

                return true;
            }

            cached = null!;

            return false;
        }

        private void Prune()
        {
            var now = DateTime.UtcNow;

            foreach (var stale in cache.Where(w => now - w.Value.CreatedDate >= Options.Cache).Select(s => s.Key)
                         .ToList())
            {
                cache.Remove(stale);
            }
        }

        private static string Key(int windowMinutes, IReadOnlyCollection<int> families)
        {
            return $"{windowMinutes}|{string.Join(',', families.Order())}";
        }
    }
}
