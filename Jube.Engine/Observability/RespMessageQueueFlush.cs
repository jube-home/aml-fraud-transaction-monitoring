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

namespace Jube.Engine.Observability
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
    using RespMessageQueue;
    using RespMessageQueue.Models;

    public static class RespMessageQueueFlush
    {
        public static async Task<int> FlushAsync(DbContext dbContext, string instance, DateTime createdDate,
            RespMessageQueueConnection connection, IReadOnlyList<EntityAnalysisModelQueueOwner> queueOwners,
            CancellationToken token = default)
        {
            var counts = connection.Counters.Drain().ToDictionary(d => (d.Owner, d.Name));
            var keys = new HashSet<(RespMessageQueueOwner Owner, RespMessageQueueName Name)>(counts.Keys);

            foreach (var owner in queueOwners)
            {
                foreach (var name in Enum.GetValues<RespMessageQueueName>())
                {
                    var guid = name == RespMessageQueueName.Tag ? (Guid?)null : owner.Guid;

                    keys.Add((new RespMessageQueueOwner(owner.TenantRegistryId, guid), name));
                }
            }

            var queues = Enum.GetValues<RespMessageQueueName>()
                .ToDictionary(name => name, name => new RespMessageQueue<byte[]>(name, connection, () => []));

            var depths = await Task.WhenAll(keys.Select(async key =>
                    (Key: key, Depth: await queues[key.Name].CountAsync(key.Owner, token).ConfigureAwait(false))))
                .ConfigureAwait(false);

            var modelIds = queueOwners
                .GroupBy(g => (g.TenantRegistryId, g.Guid))
                .ToDictionary(g => g.Key, g => g.OrderBy(o => o.Deleted).First().Id);

            var rows = new List<RespMessageQueuePerformanceCounter>();

            foreach (var (key, depth) in depths)
            {
                counts.TryGetValue(key, out var count);

                if (depth == 0 && count is null or { Enqueued: 0, Processed: 0, Requeued: 0, DeadLettered: 0 })
                {
                    continue;
                }

                rows.Add(new RespMessageQueuePerformanceCounter
                {
                    TenantRegistryId = key.Owner.TenantRegistryId,
                    EntityAnalysisModelId = key.Owner.EntityAnalysisModelGuid is { } model
                                            && modelIds.TryGetValue((key.Owner.TenantRegistryId, model), out var id)
                        ? id
                        : null,
                    QueueId = (short)key.Name,
                    Depth = depth,
                    Enqueued = count?.Enqueued ?? 0,
                    Processed = count?.Processed ?? 0,
                    Requeued = count?.Requeued ?? 0,
                    DeadLettered = count?.DeadLettered ?? 0,
                    Instance = instance,
                    CreatedDate = createdDate
                });
            }

            if (rows.Count > 0)
            {
                await new RespMessageQueuePerformanceCounterRepository(dbContext).BulkCopyAsync(rows, token)
                    .ConfigureAwait(false);
            }

            return rows.Count;
        }
    }
}
