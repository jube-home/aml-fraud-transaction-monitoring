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

namespace Jube.Engine.BackgroundTasks.TaskStarters.QueueWork
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using EntityAnalysisModelInvoke.Models;
    using Helpers;
    using Helpers.Exceptions;
    using RespMessageQueue.Models;

    public class ProcessQueueWork(Context context, RespMessageQueueDeadLetterWriter deadLetters)
    {
        public Task ProcessAsync(RespMessageQueueBatch<ActivationProcess> batch, CancellationToken token = default)
        {
            return RespMessageQueueEach.ProcessAsync(RespMessageQueueName.Process, batch, deadLetters,
                DispatchAsync, process => process.EntityAnalysisModelInstanceEntryGuid, token);
        }

        private async Task DispatchAsync(ActivationProcess process, CancellationToken token)
        {
            Exception failure = null;

            await DispatchProcessHelpers
                .DispatchProcessAsync(context, process, ex => failure = ex, true, token)
                .ConfigureAwait(false);

            if (failure != null)
            {
                throw new RespMessageQueueDispatchException(
                    $"The process was not queued ({failure.GetType().Name}).", failure);
            }
        }
    }
}
