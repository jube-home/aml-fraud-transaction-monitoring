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

using Jube.Data.Context;
using Jube.Data.Query.CreateArchiveKeyEntryGuidIndexConcurrentlyQuery;
using Jube.Data.Query.DropIndexConcurrentlyQuery;
using Jube.Data.Query.GetIndexValidByNameQuery;
using Jube.Data.Query.ReleaseAdvisoryLockByKeyQuery;
using Jube.Data.Query.TryAcquireAdvisoryLockByKeyQuery;
using Jube.Service.Query.Graph.Jobs.Models;
using Jube.Service.Repository.ArchiveKeyStatistics;
using log4net;

namespace Jube.Service.Query.Graph.Jobs
{
    public sealed class GraphArchiveKeyIndexJob(
        ConnectionStringSource connectionString,
        string? migrationConnectionString,
        ILog log,
        int commandTimeoutSeconds = 3600,
        string indexName = GraphBuildJob.ArchiveKeyIndexName,
        string tableName = "ArchiveKey")
    {
        public const long AdvisoryLock = 7304021;
        public const int DefaultCommandTimeoutSeconds = 3600;
        public const int CleanupTimeoutSeconds = 120;

        public async Task<GraphIndexResult> RunOnceAsync(CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(
                string.IsNullOrWhiteSpace(migrationConnectionString)
                    ? (string)connectionString
                    : migrationConnectionString);

            var validity = new GetIndexValidByNameQuery(dbContext);

            if (await validity.ExecuteAsync(indexName, token).ConfigureAwait(false)
                || await validity.ExecuteAsync(indexName + ArchiveKeyStatisticsService.LiveRowsIndexSuffix, token)
                    .ConfigureAwait(false))
            {
                return new GraphIndexResult(true, false, null);
            }

            if (!await new TryAcquireAdvisoryLockByKeyQuery(dbContext).ExecuteAsync(AdvisoryLock, token)
                    .ConfigureAwait(false))
            {
                return new GraphIndexResult(false, false, "AnotherNodeIsIndexing");
            }

            try
            {
                await new DropIndexConcurrentlyQuery(dbContext).ExecuteAsync(indexName, commandTimeoutSeconds, token)
                    .ConfigureAwait(false);

                try
                {
                    await new CreateArchiveKeyEntryGuidIndexConcurrentlyQuery(dbContext)
                        .ExecuteAsync(indexName, tableName, commandTimeoutSeconds, token).ConfigureAwait(false);
                }
                catch
                {
                    await DropInvalidIndexAsync(dbContext).ConfigureAwait(false);

                    throw;
                }

                var valid = await validity.ExecuteAsync(indexName, token).ConfigureAwait(false);

                return new GraphIndexResult(valid, valid, valid ? null : "IndexInvalidAfterBuild");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error("GraphArchiveKeyIndexJob: building the ArchiveKey entry guid index failed.", ex);

                return new GraphIndexResult(false, false, "IndexBuildFailed");
            }
            finally
            {
                await UnlockAsync(dbContext).ConfigureAwait(false);
            }
        }

        private async Task DropInvalidIndexAsync(DbContext dbContext)
        {
            log.Warn($"GraphArchiveKeyIndexJob: creating the index {indexName} failed, timed out (command timeout " +
                     $"{(commandTimeoutSeconds > 0 ? commandTimeoutSeconds + " s" : "unlimited")}) or was cancelled, " +
                     "so the invalid index is being dropped before the advisory lock is released.");

            try
            {
                await new DropIndexConcurrentlyQuery(dbContext)
                    .ExecuteAsync(indexName, CleanupTimeoutSeconds, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"GraphArchiveKeyIndexJob: dropping the invalid index {indexName} failed within " +
                         $"{CleanupTimeoutSeconds} s, so it must be dropped by hand.", ex);
            }
        }

        private async Task UnlockAsync(DbContext dbContext)
        {
            try
            {
                await new ReleaseAdvisoryLockByKeyQuery(dbContext).ExecuteAsync(AdvisoryLock, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn("GraphArchiveKeyIndexJob: releasing the ArchiveKey index advisory lock failed.", ex);
            }
        }
    }
}