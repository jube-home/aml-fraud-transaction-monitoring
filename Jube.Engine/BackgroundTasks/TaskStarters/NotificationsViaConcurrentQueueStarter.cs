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
    using QueueWork;

    public class NotificationsViaConcurrentQueueStarter(Context context)
    {
        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("NotificationRelayFromConcurrentQueueTask");

            try
            {
                var work = new NotificationQueueWork(context,
                    new RespMessageQueueDeadLetterWriter(context.Services.DynamicEnvironment,
                        () => context.Tasks.EntityAnalysisModelManager?.Context.EntityAnalysisModels.QueueOwners ?? [],
                        context.Services.Log, context.Services.RespMessageQueueConnection));

                await RespMessageQueueJobRelay.RunAsync(context.ConcurrentQueues.PendingNotifications, 1, job,
                    work.ProcessAsync, context.Services.DynamicEnvironment, "Notification Relay From Concurrent Queue",
                    context.Services.Log, context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info(
                    $"Graceful Cancellation NotificationRelayFromConcurrentQueueTask: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"NotificationRelayFromConcurrentQueueTask: has produced an error {ex}");
            }
        }
    }
}