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
using Jube.Data.Query.ReleaseAdvisoryLockQuery;
using Jube.Data.Query.TryAcquireAdvisoryLockQuery;
using log4net;
using Npgsql;

namespace Jube.Service.Query.CaseNarrative
{
    public sealed class CaseNarrativeAdvisoryLock : IAsyncDisposable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(CaseNarrativeAdvisoryLock));

        private readonly DbContext dbContext;
        private readonly string key;

        private CaseNarrativeAdvisoryLock(DbContext dbContext, string key)
        {
            this.dbContext = dbContext;
            this.key = key;
        }

        public static async Task<CaseNarrativeAdvisoryLock?> TryAcquireAsync(string connectionString, string key,
            CancellationToken token = default)
        {
            var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            try
            {
                if (await new TryAcquireAdvisoryLockQuery(dbContext).ExecuteAsync(key, token).ConfigureAwait(false))
                {
                    return new CaseNarrativeAdvisoryLock(dbContext, key);
                }
            }
            catch
            {
                await dbContext.DisposeAsync().ConfigureAwait(false);

                throw;
            }

            await dbContext.DisposeAsync().ConfigureAwait(false);

            return null;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await new ReleaseAdvisoryLockQuery(dbContext).ExecuteAsync(key, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"CaseNarrativeAdvisoryLock: releasing the advisory lock for key {key} failed, the connection is being discarded from the pool so the lock does not outlive it.",
                        ex);
                }

                if (dbContext.TryGetDbConnection() is NpgsqlConnection connection)
                {
                    NpgsqlConnection.ClearPool(connection);
                }

                throw;
            }
            finally
            {
                await dbContext.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}