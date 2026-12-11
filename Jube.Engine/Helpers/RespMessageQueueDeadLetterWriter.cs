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

namespace Jube.Engine.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Repository;
    using Data.Repository.Models;
    using log4net;
    using Models;
    using RespMessageQueue;
    using RespMessageQueue.Models;

    public class RespMessageQueueDeadLetterWriter(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        Func<IReadOnlyList<EntityAnalysisModelQueueOwner>> queueOwners,
        ILog log,
        RespMessageQueueConnection connection = null)
    {
        public async Task WriteAsync(RespMessageQueueName queue, RespMessageQueueOwner owner,
            RespMessageQueueDeadLetterReason reason,
            IReadOnlyList<(byte[] Body, Guid? EntryGuid)> messages, Exception exception,
            CancellationToken token = default)
        {
            if (messages.Count == 0)
            {
                return;
            }

            var entityAnalysisModelId = queueOwners()
                .Where(w => w.TenantRegistryId == owner.TenantRegistryId && w.Guid == owner.EntityAnalysisModelGuid)
                .OrderBy(o => o.Deleted)
                .Select(s => (int?)s.Id)
                .FirstOrDefault();

            var createdDate = DateTime.UtcNow;

            var rows = messages.Select(message => new RespMessageQueueDeadLetter
            {
                DeadLetterGuid = Guid.NewGuid(),
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid,
                EntityAnalysisModelId = entityAnalysisModelId,
                QueueId = (short)queue,
                ReasonId = (short)reason,
                EntityAnalysisModelInstanceEntryGuid = message.EntryGuid,
                SqlState = RespMessageQueueFailure.SqlState(exception),
                Error = exception?.Message.Replace("\0", string.Empty),
                Body = message.Body,
                CreatedDate = createdDate
            }).ToList();

            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log, 0);

            await new RespMessageQueueDeadLetterRepository(dbContext).BulkCopyAsync(rows, token)
                .ConfigureAwait(false);

            connection?.Counters.DeadLettered(owner, queue, rows.Count);

            log.Error(
                $"RESP message queue: {rows.Count} message(s) of the {queue} queue of tenant {owner.TenantRegistryId} " +
                $"model {owner.EntityAnalysisModelGuid} went to the dead letter table as {reason}.");
        }
    }
}
