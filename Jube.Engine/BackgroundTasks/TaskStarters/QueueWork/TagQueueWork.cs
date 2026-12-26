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
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Repository;
    using Data.Repository.Exceptions;
    using Helpers;
    using Helpers.Exceptions;
    using Helpers.Models;
    using log4net;
    using Models;
    using RespMessageQueue;
    using RespMessageQueue.Models;

    public class TagQueueWork(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        RespMessageQueue<TagMessage> queue,
        RespMessageQueueDeadLetterWriter deadLetters,
        TagArchiveBacklog archiveBacklog,
        ILog log,
        TimeSpan? deadLetterAfter = null,
        TimeSpan? retryInterval = null)
    {
        public static readonly TimeSpan DefaultDeadLetterAfter = TimeSpan.FromHours(24);
        public static readonly TimeSpan DefaultRetryInterval = TimeSpan.FromSeconds(1);

        public async Task ProcessAsync(RespMessageQueueBatch<TagMessage> batch, CancellationToken token = default)
        {
            var waiting = new List<TagMessage>();

            await RespMessageQueueEach.ProcessAsync(RespMessageQueueName.Tag, batch, deadLetters,
                    (tag, cancellation) => TagOrWaitAsync(batch.Owner.TenantRegistryId, tag, waiting, cancellation),
                    tag => tag.EntityAnalysisModelInstanceEntryGuid, token)
                .ConfigureAwait(false);

            foreach (var tag in waiting)
            {
                await queue.EnqueueAsync(batch.Owner, tag, token).ConfigureAwait(false);
            }
        }

        private async Task TagOrWaitAsync(int tenantRegistryId, TagMessage tag, List<TagMessage> waiting,
            CancellationToken token)
        {
            await PaceAsync(tag, token).ConfigureAwait(false);

            var now = DateTime.UtcNow;

            if (tag.EnqueuedDate == default)
            {
                tag.EnqueuedDate = now;
            }

            var giveUp = now - tag.EnqueuedDate >= (deadLetterAfter ?? DefaultDeadLetterAfter)
                         && await archiveBacklog.IsDrainedAsync(tenantRegistryId, token).ConfigureAwait(false);

            try
            {
                await TagAsync(tenantRegistryId, tag, token).ConfigureAwait(false);
            }
            catch (ArchiveRecordNotFoundException ex)
            {
                if (giveUp)
                {
                    throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.ArchiveRowNotFound,
                        ex.Message, ex);
                }

                tag.AttemptedDate = DateTime.UtcNow;
                waiting.Add(tag);
            }
        }

        private async Task PaceAsync(TagMessage tag, CancellationToken token)
        {
            if (tag.AttemptedDate is not { } attempted)
            {
                return;
            }

            var interval = retryInterval ?? DefaultRetryInterval;
            var remaining = attempted + interval - DateTime.UtcNow;

            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining < interval ? remaining : interval, token).ConfigureAwait(false);
            }
        }

        private async Task TagAsync(int tenantRegistryId, TagMessage tag, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log, 0);

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Tagging: Found {tag.EntityAnalysisModelInstanceEntryGuid} with Tags {string.Join(", ", tag.Tag ?? [])}. Fetching record.");
            }

            var archive = await new ArchiveRepository(dbContext)
                .UpdateTagsByEntityAnalysisModelInstanceEntryGuidAsync(tag.EntityAnalysisModelInstanceEntryGuid,
                    tag.Tag, tenantRegistryId, token).ConfigureAwait(false);

            await new CaseRepository(dbContext)
                .UpdateArchiveJsonAsync(tag.EntityAnalysisModelInstanceEntryGuid, archive.Json, token)
                .ConfigureAwait(false);

            await new ArchiveTagRepository(dbContext, tag.UserName)
                .MergeTagsAsync(tag.EntityAnalysisModelInstanceEntryGuid, tag.Tag, token).ConfigureAwait(false);
        }
    }
}