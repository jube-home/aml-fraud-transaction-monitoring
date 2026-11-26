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

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    using System;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using Jube.BackgroundJobs;
    using Jube.TaskCancellation;

    public class WebhooksViaConcurrentQueueStarter(Context context)
    {
        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("WebhookRelayFromConcurrentQueueTask");

            try
            {
                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug("Webhook Relay From Concurrent Queue: Will poll for new webhooks.");
                }

                await ConcurrentQueueRelay.RunAsync(context.ConcurrentQueues.PendingWebhooks,
                    context.Services.TaskCoordinator.CancellationToken, "Webhook Relay From Concurrent Queue", context.Services.Log,
                    async (webhook, token) =>
                    {
                        using var run = job.Start();

                        try
                        {
                            await DispatchWebhookHelpers.DispatchWebhookAsync(context, webhook, token, run.Failed).ConfigureAwait(false);

                            run.Items(1);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            run.Failed(ex);
                            context.Services.Log.Error($"Webhook Relay From Concurrent Queue: Error dispatching webhook {ex}");
                        }
                    }).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info(
                    $"Graceful Cancellation WebhookRelayFromConcurrentQueueAsync: has produced an error {ex}");
            }
            catch (Exception ex)
            {
                context.Services.Log.Error($"WebhookRelayFromConcurrentQueueAsync: has produced an error {ex}");
            }
        }
    }
}