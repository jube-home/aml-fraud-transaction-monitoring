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
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using EntityAnalysisModelInvoke.Models;
    using Helpers;
    using Helpers.Exceptions;
    using Helpers.Models;
    using RespMessageQueue.Models;

    public class WebhookQueueWork(Context context, RespMessageQueueDeadLetterWriter deadLetters)
    {
        public Task ProcessAsync(RespMessageQueueBatch<Webhook> batch, CancellationToken token = default)
        {
            return RespMessageQueueEach.ProcessAsync(RespMessageQueueName.Webhook, batch, deadLetters,
                DispatchAsync, webhook => webhook.EntityAnalysisModelInstanceEntryGuid, token);
        }

        private async Task DispatchAsync(Webhook webhook, CancellationToken token)
        {
            var result = await DispatchWebhookHelpers
                .DispatchWebhookAsync(context, webhook, retried: true, token: token)
                .ConfigureAwait(false);

            if (!result.Ok && result.Refusal == null)
            {
                if (RespMessageQueueFailure.IsPermanentHttpStatus(result.Status))
                {
                    throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.DestinationRejected,
                        $"The web hook was refused by the endpoint (status {result.Status}).");
                }

                throw new RespMessageQueueDispatchException(
                    $"The web hook was not delivered (status {result.Status?.ToString() ?? "none"}).");
            }
        }
    }
}