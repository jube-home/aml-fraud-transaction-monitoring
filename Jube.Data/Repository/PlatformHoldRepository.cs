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

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Data.Repository
{
    public class PlatformHoldRepository(DbContext dbContext)
    {
        private readonly PlatformHoldVersionRepository versionRepository = new(dbContext);

        public Task<PlatformHold> GetAsync(CancellationToken token = default)
        {
            return dbContext.PlatformHold
                .OrderBy(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public async Task<PlatformHoldWriteOutcome> SetAsync(bool held, string reason, int? expectedVersion,
            string userName, CancellationToken token = default)
        {
            var outcome = PlatformHoldWriteOutcome.Written;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var current = await GetAsync(token).ConfigureAwait(false);

                    if (current is null)
                    {
                        outcome = PlatformHoldWriteOutcome.NotFound;

                        return;
                    }

                    if (expectedVersion is not null && expectedVersion != current.Version)
                    {
                        outcome = PlatformHoldWriteOutcome.Conflict;

                        return;
                    }

                    var id = current.Id;
                    var version = current.Version;
                    var next = version + 1;
                    var now = DateTime.UtcNow;

                    var updated = await dbContext.PlatformHold
                        .Where(w => w.Id == id && w.Version == version)
                        .Set(s => s.Held, held)
                        .Set(s => s.Reason, reason)
                        .Set(s => s.Version, next)
                        .Set(s => s.UpdatedDate, now)
                        .Set(s => s.UpdatedUser, userName)
                        .UpdateAsync(token).ConfigureAwait(false);

                    if (updated == 0)
                    {
                        outcome = PlatformHoldWriteOutcome.Conflict;

                        throw new OperationCanceledException();
                    }

                    await versionRepository.InsertAsync(new PlatformHoldVersion
                    {
                        PlatformHoldId = id,
                        Held = held,
                        Reason = reason,
                        Version = next,
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (outcome == PlatformHoldWriteOutcome.Conflict)
            {
                return PlatformHoldWriteOutcome.Conflict;
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return PlatformHoldWriteOutcome.Conflict;
            }

            return outcome;
        }
    }
}
