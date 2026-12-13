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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Dto.Options;
    using LinqToDB;
    using LinqToDB.Async;
    using LinqToDB.Data;
    using Poco;
    using Jube.Data.Repository.Models;

    public class TransactionInboundQueueRepository(DbContext dbContext)
    {
        private const string ClaimSql = """
                                        WITH picked AS MATERIALIZED (
                                            SELECT c."Id" FROM "TransactionInboundQueue" c
                                            WHERE c."AvailableDate" <= (now() at time zone 'utc')
                                              AND (c."StatusId" = 1 OR (c."StatusId" = 2 AND c."LockedUntil" < (now() at time zone 'utc')))
                                            ORDER BY c."Id"
                                            LIMIT @batch
                                            FOR UPDATE SKIP LOCKED)
                                        UPDATE "TransactionInboundQueue" q
                                        SET "StatusId" = 2, "Attempts" = q."Attempts" + 1, "LockedBy" = @node,
                                            "LockedUntil" = (now() at time zone 'utc') + make_interval(secs => @visibility)
                                        FROM picked
                                        WHERE q."Id" = picked."Id"
                                        RETURNING q."Id", q."EntityAnalysisModelGuid", q."Payload", q."Attempts"
                                        """;

        public async Task InsertAsync(TransactionInboundQueue row, CancellationToken token = default)
        {
            row.StatusId = (short)TransactionInboundQueueStatus.Pending;
            row.CreatedDate = DateTime.UtcNow;
            row.AvailableDate = row.CreatedDate;
            row.Id = await dbContext.InsertWithInt64IdentityAsync(row, token: token).ConfigureAwait(false);
        }

        public async Task<List<ClaimedInboundRow>> ClaimAsync(string node, int batch, int visibilitySeconds,
            int maximumAttempts = 0, CancellationToken token = default)
        {
            if (maximumAttempts > 0)
            {
                const short dead = (short)TransactionInboundQueueStatus.Dead;
                const short processing = (short)TransactionInboundQueueStatus.Processing;
                var now = DateTime.UtcNow;

                await dbContext.TransactionInboundQueue
                    .Where(w => w.StatusId == processing && w.LockedUntil < now && w.Attempts >= maximumAttempts)
                    .Set(s => s.StatusId, dead).Set(s => s.LockedUntil, (DateTime?)null)
                    .Set(s => s.LockedBy, (string)null)
                    .Set(s => s.LastError, "Gave up after the node stopped while processing it.")
                    .UpdateAsync(token).ConfigureAwait(false);
            }

            var claimed = await dbContext.QueryToListAsync<ClaimedInboundRow>(ClaimSql, token,
                new DataParameter("node", node), new DataParameter("visibility", visibilitySeconds),
                new DataParameter("batch", batch)).ConfigureAwait(false);

            return [.. claimed.OrderBy(o => o.Id)];
        }

        public Task<int> CompleteAsync(long id, string node, int attempts, CancellationToken token = default)
        {
            const short completed = (short)TransactionInboundQueueStatus.Completed;
            byte[] emptyPayload = [];

            return dbContext.TransactionInboundQueue
                .Where(w => w.Id == id && w.LockedBy == node && w.Attempts == attempts)
                .Set(s => s.StatusId, completed).Set(s => s.Payload, emptyPayload)
                .Set(s => s.LockedUntil, (DateTime?)null).Set(s => s.LockedBy, (string)null)
                .UpdateAsync(token);
        }

        public Task<int> RetryAsync(long id, string node, int attempts, int delaySeconds, string error,
            CancellationToken token = default)
        {
            const short pending = (short)TransactionInboundQueueStatus.Pending;
            var available = DateTime.UtcNow.AddSeconds(delaySeconds);

            return dbContext.TransactionInboundQueue
                .Where(w => w.Id == id && w.LockedBy == node && w.Attempts == attempts)
                .Set(s => s.StatusId, pending).Set(s => s.AvailableDate, available)
                .Set(s => s.LockedUntil, (DateTime?)null).Set(s => s.LockedBy, (string)null)
                .Set(s => s.LastError, Clip(error)).UpdateAsync(token);
        }

        public Task<int> KillAsync(long id, string node, int attempts, string error,
            CancellationToken token = default)
        {
            const short dead = (short)TransactionInboundQueueStatus.Dead;

            return dbContext.TransactionInboundQueue
                .Where(w => w.Id == id && w.LockedBy == node && w.Attempts == attempts)
                .Set(s => s.StatusId, dead).Set(s => s.LockedUntil, (DateTime?)null)
                .Set(s => s.LockedBy, (string)null).Set(s => s.LastError, Clip(error)).UpdateAsync(token);
        }

        public async Task<InboundQueueDepth> GetDepthAsync(CancellationToken token = default)
        {
            var rows = await dbContext.TransactionInboundQueue.GroupBy(g => g.StatusId)
                .Select(s => new { Status = s.Key, Count = s.Count() }).ToListAsync(token).ConfigureAwait(false);

            return new InboundQueueDepth(Count(TransactionInboundQueueStatus.Pending),
                Count(TransactionInboundQueueStatus.Processing), Count(TransactionInboundQueueStatus.Dead));

            int Count(TransactionInboundQueueStatus status) =>
                rows.FirstOrDefault(r => r.Status == (short)status)?.Count ?? 0;
        }

        public Task<int> CountPendingAsync(int limit, CancellationToken token = default)
        {
            const short pending = (short)TransactionInboundQueueStatus.Pending;

            return dbContext.TransactionInboundQueue.Where(w => w.StatusId == pending).Take(limit)
                .CountAsync(token);
        }

        public Task<List<TransactionInboundQueue>> GetDeadOrderByIdAsync(int take, CancellationToken token = default)
        {
            const short dead = (short)TransactionInboundQueueStatus.Dead;

            return dbContext.TransactionInboundQueue.Where(w => w.StatusId == dead).OrderBy(o => o.Id).Take(take)
                .Select(s => new TransactionInboundQueue
                {
                    Id = s.Id,
                    EntityAnalysisModelGuid = s.EntityAnalysisModelGuid,
                    StatusId = s.StatusId,
                    Attempts = s.Attempts,
                    LastError = s.LastError,
                    EnqueuedBy = s.EnqueuedBy,
                    CreatedDate = s.CreatedDate,
                    AvailableDate = s.AvailableDate
                }).ToListAsync(token);
        }

        public Task<int> RequeueDeadAsync(long id, CancellationToken token = default)
        {
            const short dead = (short)TransactionInboundQueueStatus.Dead;
            const short pending = (short)TransactionInboundQueueStatus.Pending;
            var now = DateTime.UtcNow;

            return dbContext.TransactionInboundQueue.Where(w => w.Id == id && w.StatusId == dead)
                .Set(s => s.StatusId, pending).Set(s => s.Attempts, 0).Set(s => s.AvailableDate, now)
                .Set(s => s.LastError, (string)null).UpdateAsync(token);
        }

        public Task<int> DeleteDeadAsync(long id, CancellationToken token = default)
        {
            const short dead = (short)TransactionInboundQueueStatus.Dead;

            const short deleted = (short)TransactionInboundQueueStatus.Deleted;
            byte[] emptyPayload = [];

            return dbContext.TransactionInboundQueue.Where(w => w.Id == id && w.StatusId == dead)
                .Set(s => s.StatusId, deleted).Set(s => s.Payload, emptyPayload)
                .Set(s => s.LockedUntil, (DateTime?)null).Set(s => s.LockedBy, (string)null)
                .UpdateAsync(token);
        }

        private static string Clip(string error)
        {
            return string.IsNullOrEmpty(error) ? null : error.Length > 500 ? error[..500] : error;
        }
    }
}