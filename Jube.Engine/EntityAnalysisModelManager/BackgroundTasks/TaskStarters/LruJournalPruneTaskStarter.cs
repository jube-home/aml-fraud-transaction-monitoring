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
using System.Globalization;
using System.Threading.Tasks;
using Jube.BackgroundJobs.PlatformHold;

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters
{
    public class LruJournalPruneTaskStarter(Context.Context context)
    {
        internal static TimeSpan ComputeMaxAge(string interval, string value)
        {
            if (!double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture,
                    out var parsedValue))
            {
                parsedValue = 1;
            }

            return interval switch
            {
                "n" => TimeSpan.FromMinutes(parsedValue),
                "h" => TimeSpan.FromHours(parsedValue),
                _ => TimeSpan.FromDays(parsedValue)
            };
        }

        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("LruJournalPruneTask");

            try
            {
                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Lru Journal Prune: Starting task.");
                }

                var lruJournalMaxAgeInterval =
                    context.Services.DynamicEnvironment.AppSettings("LruJournalMaxAgeInterval");
                var lruJournalMaxAgeValue = context.Services.DynamicEnvironment.AppSettings("LruJournalMaxAgeValue");

                var lruJournalMaxAgeTimeSpan = ComputeMaxAge(lruJournalMaxAgeInterval, lruJournalMaxAgeValue);

                while (!context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    await PlatformHoldGate
                        .WaitAsync("LruJournalPruneTask", context.Services.TaskCoordinator.CancellationToken)
                        .ConfigureAwait(false);

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Lru Journal Prune: There are {context.EntityAnalysisModels.ActiveEntityAnalysisModels.Count} active models.");
                    }

                    using (var run = job.Start())
                    {
                        foreach (var model in context.EntityAnalysisModels.ActiveEntityAnalysisModels.Values)
                        {
                            context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();

                            if (context.Services.Log.IsDebugEnabled)
                            {
                                context.Services.Log.Debug(
                                    $"Lru Journal Prune: For model {model.Instance.Id} calling the cache service prune method.");
                            }

                            try
                            {
                                var removed = await context.Services.CacheService.CachePayloadRepository
                                    .PurgeExpiredLruJournalEntriesAsync
                                    (model.Instance.TenantRegistryId,
                                        model.Instance.Guid,
                                        lruJournalMaxAgeTimeSpan);

                                run.Items(1);

                                if (removed > 0)
                                {
                                    context.Services.Log.Info(
                                        $"Lru Journal Prune: For model {model.Instance.Id} has removed {removed}.");
                                }
                            }
                            catch (Exception ex) when (ex is not OperationCanceledException ||
                                                       !context.Services.TaskCoordinator.CancellationToken
                                                           .IsCancellationRequested)
                            {
                                run.Failed(ex);

                                context.Services.Log.Error(
                                    $"Lru Journal Prune: A prune cycle for model {model.Instance.Id} has failed and the task will continue after the wait. The error is {ex}");
                            }
                        }

                        if (run.ItemCount == 0)
                        {
                            run.Skipped();
                        }
                    }

                    var waitCachePrune =
                        int.Parse(context.Services.DynamicEnvironment.AppSettings("WaitLruJournalPrune"));

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Lru Journal Prune: Active models processed.  Will sleep for {waitCachePrune}.");
                    }

                    await Task.Delay(waitCachePrune, context.Services.TaskCoordinator.CancellationToken)
                        .ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info($"Graceful Cancellation CachePruneAsync: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"Lru Journal Prune: Has produced an error {ex}");
            }
        }
    }
}