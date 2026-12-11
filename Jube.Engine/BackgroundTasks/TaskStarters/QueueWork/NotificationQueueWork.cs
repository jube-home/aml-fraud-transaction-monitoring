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
    using Helpers.Models;
    using RespMessageQueue.Models;

    public class NotificationQueueWork(Context context, RespMessageQueueDeadLetterWriter deadLetters)
    {
        public Task ProcessAsync(RespMessageQueueBatch<Notification> batch, CancellationToken token = default)
        {
            return RespMessageQueueEach.ProcessAsync(RespMessageQueueName.Notification, batch, deadLetters,
                DispatchAsync, notification => notification.EntityAnalysisModelInstanceEntryGuid, token);
        }

        private async Task DispatchAsync(Notification notification, CancellationToken token)
        {
            var valid = notification.NotificationTypeId == 1
                ? NotificationDestinationValidity.IsEmailAddress(notification.NotificationDestination)
                : NotificationDestinationValidity.IsPhoneNumber(notification.NotificationDestination);

            if (!valid)
            {
                await DispatchNotificationHelpers.RecordRejectedAsync(context, notification, token)
                    .ConfigureAwait(false);

                throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.DestinationRejected,
                    "The notification destination is not valid.");
            }

            Exception failure = null;

            await DispatchNotificationHelpers
                .DispatchNotificationAsync(context, notification, ex => failure = ex, true, token)
                .ConfigureAwait(false);

            if (failure != null)
            {
                if (RespMessageQueueFailure.IsPermanent(failure))
                {
                    await DispatchNotificationHelpers.RecordRejectedAsync(context, notification, token)
                        .ConfigureAwait(false);
                }

                throw new RespMessageQueueDispatchException(
                    $"The notification was not sent ({failure.GetType().Name}).", failure);
            }
        }
    }
}
