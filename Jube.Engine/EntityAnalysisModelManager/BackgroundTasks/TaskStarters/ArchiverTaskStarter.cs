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

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters
{
    using System;
    using System.Threading.Tasks;
    using Archiver;
    using System.Collections.Generic;
    using Jube.Engine.Helpers;

    public class ArchiverTaskStarter(Context.Context context)
    {
        public Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("ArchiverTask");

            var work = new ArchiveQueueWork(context.Services.DynamicEnvironment, context.JsonSerializationHelper,
                context.ConcurrentQueues.PendingCases,
                new RespMessageQueueDeadLetterWriter(context.Services.DynamicEnvironment,
                    () => context.EntityAnalysisModels.QueueOwners, context.Services.Log,
                    context.Services.RespMessageQueueConnection),
                id => context.EntityAnalysisModels.ActiveEntityAnalysisModels.GetValueOrDefault(id),
                context.Services.Log,
                pendingGraphBuilds: context.Services.DynamicEnvironment.AppSettings("EnableGraphBuild")
                    .Equals("True", StringComparison.OrdinalIgnoreCase)
                    ? context.ConcurrentQueues.PendingGraphBuilds
                    : null);

            return RespMessageQueueRelay.RunAsync(context.ConcurrentQueues.PersistToDatabaseAsync,
                int.Parse(context.Services.DynamicEnvironment.AppSettings("BulkCopyThreshold")),
                async (batch, token) =>
                {
                    using var run = job.Start();

                    try
                    {
                        await work.ProcessAsync(batch, token).ConfigureAwait(false);
                        run.Items(batch.Ids.Count);
                    }
                    catch (Exception ex)
                    {
                        run.Failed(ex);

                        throw;
                    }
                },
                static (_, _) => Task.CompletedTask, "ArchiverTask", context.Services.Log,
                context.Services.TaskCoordinator.CancellationToken, maximumBackoff: TimeSpan.FromSeconds(int.Parse(
                    context.Services.DynamicEnvironment.AppSettings("RespMessageQueueBackoffMaximumSeconds"))));
        }
    }
}