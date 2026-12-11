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
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml;
    using Data.Repository.Models;
    using EntityAnalysisModelInvoke;
    using EntityAnalysisModelInvoke.Exceptions;
    using EntityAnalysisModelInvoke.Models;
    using Helpers;
    using Helpers.Exceptions;
    using Helpers.Models;
    using Newtonsoft.Json;
    using RespMessageQueue.Models;

    using EntityAnalysisModel = EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

    public class AsyncInvokeQueueWork(
        Func<IReadOnlyList<EntityAnalysisModelQueueOwner>> queueOwners,
        Func<int, Guid, EntityAnalysisModel> findStartedModel,
        RespMessageQueueDeadLetterWriter deadLetters)
    {
        public Task ProcessAsync(RespMessageQueueBatch<AsyncInvokeMessage> batch, CancellationToken token = default)
        {
            return RespMessageQueueEach.ProcessAsync(RespMessageQueueName.AsyncInvoke, batch, deadLetters,
                InvokeAsync, message => message.EntityAnalysisModelInstanceEntryGuid, token);
        }

        private async Task InvokeAsync(AsyncInvokeMessage message, CancellationToken token)
        {
            var rows = queueOwners()
                .Where(w => w.TenantRegistryId == message.TenantRegistryId &&
                            w.Guid == message.EntityAnalysisModelGuid)
                .ToList();

            if (rows.Count > 0 && rows.All(a => a.Deleted))
            {
                throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.ModelRemoved,
                    "The model of the asynchronous invocation has been deleted.");
            }

            var model = findStartedModel(message.TenantRegistryId, message.EntityAnalysisModelGuid)
                        ?? throw new RespMessageQueueDispatchException(
                            "The model of the asynchronous invocation is not loaded here.");

            try
            {
                var context = EntityAnalysisModelInvoke.RebuildContext(model, message);

                await EntityAnalysisModelInvoke.InvokeAsync(context).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is JsonException or XmlException or ReferenceDateInFutureException)
            {
                throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.DataRejected,
                    $"The asynchronous invocation can never be processed ({ex.GetType().Name}).", ex);
            }
        }
    }
}
