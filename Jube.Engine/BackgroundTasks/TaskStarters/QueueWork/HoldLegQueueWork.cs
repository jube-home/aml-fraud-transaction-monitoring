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
    using Data.Context;
    using Data.Repository;
    using Data.Repository.Exceptions;
    using Dto.Hold;
    using Helpers;
    using Helpers.Exceptions;
    using Helpers.Models;
    using log4net;
    using Models;
    using RespMessageQueue;
    using RespMessageQueue.Models;

    public class HoldLegQueueWork(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        RespMessageQueue<HoldLegMessage> queue,
        RespMessageQueueDeadLetterWriter deadLetters,
        TagArchiveBacklog archiveBacklog,
        ILog log,
        TimeSpan? deadLetterAfter = null,
        TimeSpan? retryInterval = null)
    {
        public async Task ProcessAsync(RespMessageQueueBatch<HoldLegMessage> batch,
            CancellationToken token = default)
        {
            var waiting = new List<HoldLegMessage>();

            await RespMessageQueueEach.ProcessAsync(RespMessageQueueName.HoldLeg, batch, deadLetters,
                    (message, cancellation) =>
                        RecordOrWaitAsync(batch.Owner.TenantRegistryId, message, waiting, cancellation),
                    message => message.EntityAnalysisModelInstanceEntryGuid, token)
                .ConfigureAwait(false);

            foreach (var message in waiting)
            {
                await queue.EnqueueAsync(batch.Owner, message, token).ConfigureAwait(false);
            }
        }

        private async Task RecordOrWaitAsync(int tenantRegistryId, HoldLegMessage message,
            List<HoldLegMessage> waiting, CancellationToken token)
        {
            await PaceAsync(message, token).ConfigureAwait(false);

            var giveUp = DateTime.UtcNow - message.EnqueuedDate >=
                         (deadLetterAfter ?? TagQueueWork.DefaultDeadLetterAfter)
                         && await archiveBacklog.IsDrainedAsync(tenantRegistryId, token).ConfigureAwait(false);

            try
            {
                await RecordAsync(message, token).ConfigureAwait(false);
            }
            catch (ArchiveRecordNotFoundException ex)
            {
                if (giveUp)
                {
                    throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.ArchiveRowNotFound,
                        ex.Message, ex);
                }

                message.AttemptedDate = DateTime.UtcNow;
                waiting.Add(message);
            }
        }

        private async Task PaceAsync(HoldLegMessage message, CancellationToken token)
        {
            if (message.AttemptedDate is not { } attempted)
            {
                return;
            }

            var interval = retryInterval ?? TagQueueWork.DefaultRetryInterval;
            var remaining = attempted + interval - DateTime.UtcNow;

            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining < interval ? remaining : interval, token).ConfigureAwait(false);
            }
        }

        private async Task RecordAsync(HoldLegMessage message, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log, 0);

            var update = await new ArchiveRepository(dbContext).UpdateHoldAsync(
                message.EntityAnalysisModelInstanceEntryGuid, hold =>
                {
                    if (hold.Legs.Any(recorded => IsSame(recorded, message.Leg)))
                    {
                        return Task.FromResult<ResponseHold>(null);
                    }

                    hold.Legs.Add(message.Leg);

                    return Task.FromResult(hold);
                }, token).ConfigureAwait(false);

            if (update.Archive == null)
            {
                throw new ArchiveRecordNotFoundException(message.EntityAnalysisModelInstanceEntryGuid);
            }

            if (update.Hold != null)
            {
                await new CaseRepository(dbContext)
                    .UpdateArchiveJsonAsync(message.EntityAnalysisModelInstanceEntryGuid, update.Archive.Json, token)
                    .ConfigureAwait(false);
            }
        }

        private static bool IsSame(ResponseHoldLeg recorded, ResponseHoldLeg leg)
        {
            return recorded.KindId == leg.KindId && recorded.OutcomeId == leg.OutcomeId && recorded.Date == leg.Date
                   && recorded.HttpStatus == leg.HttpStatus && recorded.Destination == leg.Destination
                   && recorded.Detail == leg.Detail;
        }
    }
}
