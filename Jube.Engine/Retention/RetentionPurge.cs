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

using Jube.Engine.Retention.Models;

namespace Jube.Engine.Retention
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Repository;
    using Jube.Data.Query.CountRetentionEligibleArchiveQuery;
    using Jube.Data.Query.PurgeRetentionEligibleArchiveQuery;
    using Jube.Data.Query.CountExpiredAskJoobyRowsQuery;
    using Jube.Data.Query.PurgeExpiredAskJoobyMemoryQuery;
    using Jube.Data.Query.PurgeExpiredAskJoobyDataCacheQuery;
    using Jube.Data.Query.CountDeletedCacheSetHashQuery;
    using Jube.Data.Query.PurgeDeletedCacheSetHashQuery;
    using Jube.Data.Query.CountOrphanedTransactionInboundQueueQuery;
    using Jube.Data.Query.PurgeOrphanedTransactionInboundQueueQuery;

    public static class RetentionPurge
    {
        public static async Task<RetentionPurgeResult> RunAsync(DbContext dbContext, int archiveDays, bool dryRun,
            int chunkSize, DateTime now, CancellationToken token = default)
        {
            var archive = 0L;

            if (archiveDays > 0)
            {
                var cutoff = now.AddDays(-archiveDays);

                if (dryRun)
                {
                    archive = await new CountRetentionEligibleArchiveQuery(dbContext).ExecuteAsync(cutoff, token)
                        .ConfigureAwait(false);
                }
                else
                {
                    long chunk;

                    do
                    {
                        token.ThrowIfCancellationRequested();
                        chunk = await new PurgeRetentionEligibleArchiveQuery(dbContext)
                            .ExecuteAsync(cutoff, chunkSize, token)
                            .ConfigureAwait(false);
                        archive += chunk;
                    } while (chunk == chunkSize);
                }
            }

            var askJooby = 0L;

            if (dryRun)
            {
                askJooby = await new CountExpiredAskJoobyRowsQuery(dbContext).ExecuteAsync(token).ConfigureAwait(false);
            }
            else
            {
                askJooby += await ChunkedAsync(new PurgeExpiredAskJoobyMemoryQuery(dbContext).ExecuteAsync, chunkSize,
                        token)
                    .ConfigureAwait(false);
                askJooby += await ChunkedAsync(new PurgeExpiredAskJoobyDataCacheQuery(dbContext).ExecuteAsync, chunkSize,
                        token)
                    .ConfigureAwait(false);
            }

            var queue = dryRun
                ? await new CountOrphanedTransactionInboundQueueQuery(dbContext).ExecuteAsync(token)
                    .ConfigureAwait(false)
                : await ChunkedAsync(new PurgeOrphanedTransactionInboundQueueQuery(dbContext).ExecuteAsync, chunkSize,
                    token).ConfigureAwait(false);

            var cacheHash = 0L;

            if (dryRun)
            {
                cacheHash = await new CountDeletedCacheSetHashQuery(dbContext).ExecuteAsync(token)
                    .ConfigureAwait(false);
            }
            else
            {
                long chunk;

                do
                {
                    token.ThrowIfCancellationRequested();
                    chunk = await new PurgeDeletedCacheSetHashQuery(dbContext).ExecuteAsync(chunkSize, token)
                        .ConfigureAwait(false);
                    cacheHash += chunk;
                } while (chunk == chunkSize);
            }

            return new RetentionPurgeResult(archive, askJooby, queue, cacheHash, dryRun);
        }

        private static async Task<long> ChunkedAsync(Func<int, CancellationToken, Task<long>> purgeChunk,
            int chunkSize, CancellationToken token)
        {
            var total = 0L;
            long chunk;

            do
            {
                token.ThrowIfCancellationRequested();
                chunk = await purgeChunk(chunkSize, token).ConfigureAwait(false);
                total += chunk;
            } while (chunk == chunkSize);

            return total;
        }
    }
}
