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

using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.TaskCancellation.Interfaces;
using Jube.TaskCancellation.Models;
using log4net;

namespace Jube.TaskCancellation
{
    public class TaskCoordinator(
        ICancellationTokenProvider cancellationProvider,
        ILog? log = null,
        IBackgroundJobRegistry? backgroundJobs = null) : ITaskCoordinator
    {
        private readonly CancellationTokenSource stopping = new();

        private readonly ConcurrentBag<NamedTask> tasks =
        [
        ];

        private readonly ConcurrentBag<NamedTask> yielding =
        [
        ];

        public IBackgroundJobRegistry BackgroundJobs { get; } = backgroundJobs ?? new BackgroundJobRegistry();

        public CancellationToken CancellationToken => cancellationProvider.Token;

        public CancellationToken StoppingToken => stopping.Token;

        public Task RunAsync(string name, Func<CancellationToken, Task> work, CancellationToken? token = null)
        {
            var effectiveToken = token ?? cancellationProvider.Token;

            // ReSharper disable once InlineTemporaryVariable
            var registry = BackgroundJobs;
            var job = registry.Register(name);
            job.Started();

            var task = Task.Run(async () =>
            {
                Exception? ended = null;

                try
                {
                    await work(effectiveToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    ended = ex;

                    var message = $"Task '{name}' threw an exception and will not be restarted: {ex}";

                    if (log != null)
                    {
                        log.Error(message);
                    }
                    else
                    {
                        Console.WriteLine(message);
                    }
                }
                catch (OperationCanceledException ex)
                {
                    ended = ex;

                    throw;
                }
                finally
                {
                    job.Ended(ended, effectiveToken.IsCancellationRequested);
                }
            }, effectiveToken);

            tasks.Add(new NamedTask(name, task));

            return task;
        }

        public Task RunUntilStoppingAsync(string name, Func<CancellationToken, Task> work)
        {
            var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationProvider.Token, stopping.Token);
            var task = RunAsync(name, work, linked.Token);
            yielding.Add(new NamedTask(name, task));

            return task;
        }

        public Task<IReadOnlyList<string>> RaiseStoppingAsync(TimeSpan budget, CancellationToken token)
        {
            var raised = new NamedTask("StoppingSignal", stopping.CancelAsync());

            return WaitForCompletionAsync(() => yielding.Append(raised), budget, token);
        }

        public IEnumerator<NamedTask> GetEnumerator()
        {
            return tasks.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public Task WaitForAllAsync()
        {
            return Task.WhenAll(tasks.Select(t => t.Task));
        }

        public Task<IReadOnlyList<string>> StillRunningAsync(TimeSpan budget, IReadOnlyCollection<NamedTask> others,
            CancellationToken token)
        {
            return WaitForCompletionAsync(() => tasks.Concat(others), budget, token);
        }

        private static async Task<IReadOnlyList<string>> WaitForCompletionAsync(Func<IEnumerable<NamedTask>> watched,
            TimeSpan budget, CancellationToken token)
        {
            var stopwatch = Stopwatch.StartNew();

            while (true)
            {
                var running = watched().Where(w => !w.Task.IsCompleted).ToList();

                if (running.Count == 0 || stopwatch.Elapsed >= budget)
                {
                    return [.. running.Select(s => s.Name).Order(StringComparer.Ordinal)];
                }

                var pause = budget - stopwatch.Elapsed;

                await Task.WhenAny(Task.WhenAll(running.Select(s => s.Task)),
                    Task.Delay(pause < TimeSpan.FromMilliseconds(100) ? pause : TimeSpan.FromMilliseconds(100),
                        token)).ConfigureAwait(false);

                token.ThrowIfCancellationRequested();
            }
        }
    }
}