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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Data.Repository
{
    public class FirstResponderThresholdRepository(DbContext dbContext, string userName)
    {
        private readonly FirstResponderThresholdVersionRepository versionRepository = new(dbContext);

        public Task<List<FirstResponderThreshold>> GetAsync(CancellationToken token = default)
        {
            return dbContext.FirstResponderThreshold
                .Where(w => w.Deleted == 0)
                .ToListAsync(token);
        }

        public Task<FirstResponderThreshold> GetByKeyAsync(string key, CancellationToken token = default)
        {
            return dbContext.FirstResponderThreshold
                .Where(w => w.Key == key && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public async Task<FirstResponderThresholdWriteOutcome> SetAsync(string key, double? overrideValue, bool active,
            string changeNote, FirstResponderThresholdAction action, int? revertedFromVersion, int? expectedVersion,
            CancellationToken token = default)
        {
            var outcome = FirstResponderThresholdWriteOutcome.Written;
            var activeFlag = active ? (byte)1 : (byte)0;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var current = await GetByKeyAsync(key, token).ConfigureAwait(false);

                    var latest = await versionRepository.GetLastVersionByKeyAsync(key, token).ConfigureAwait(false);

                    if (expectedVersion is not null && expectedVersion != latest)
                    {
                        outcome = FirstResponderThresholdWriteOutcome.Conflict;

                        return;
                    }

                    var version = latest + 1;
                    var now = DateTime.UtcNow;
                    int thresholdId;

                    if (current is null)
                    {
                        thresholdId = await dbContext.InsertWithInt32IdentityAsync(new FirstResponderThreshold
                        {
                            Guid = Guid.NewGuid(),
                            Key = key,
                            OverrideValue = overrideValue,
                            Active = activeFlag,
                            Version = version,
                            CreatedDate = now,
                            CreatedUser = userName,
                            UpdatedDate = now,
                            UpdatedUser = userName
                        }, token: token).ConfigureAwait(false);
                    }
                    else
                    {
                        thresholdId = current.Id;

                        await dbContext.FirstResponderThreshold.Where(w => w.Id == thresholdId)
                            .Set(s => s.OverrideValue, overrideValue)
                            .Set(s => s.Active, activeFlag)
                            .Set(s => s.Version, version)
                            .Set(s => s.UpdatedDate, now)
                            .Set(s => s.UpdatedUser, userName)
                            .UpdateAsync(token).ConfigureAwait(false);
                    }

                    await versionRepository.InsertAsync(new FirstResponderThresholdVersion
                    {
                        FirstResponderThresholdId = thresholdId,
                        Key = key,
                        OverrideValue = overrideValue,
                        Active = activeFlag,
                        Version = version,
                        ActionId = (short)action,
                        RevertedFromVersion = revertedFromVersion,
                        ChangeNote = changeNote,
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return FirstResponderThresholdWriteOutcome.Conflict;
            }

            return outcome;
        }

        public async Task<FirstResponderThresholdWriteOutcome> ResetAsync(string key, string changeNote,
            int? expectedVersion, CancellationToken token = default)
        {
            var outcome = FirstResponderThresholdWriteOutcome.Written;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var current = await GetByKeyAsync(key, token).ConfigureAwait(false);

                    if (current is null)
                    {
                        outcome = FirstResponderThresholdWriteOutcome.NothingToReset;

                        return;
                    }

                    var latest = await versionRepository.GetLastVersionByKeyAsync(key, token).ConfigureAwait(false);

                    if (expectedVersion is not null && expectedVersion != latest)
                    {
                        outcome = FirstResponderThresholdWriteOutcome.Conflict;

                        return;
                    }

                    var now = DateTime.UtcNow;

                    await dbContext.FirstResponderThreshold.Where(w => w.Id == current.Id)
                        .Set(s => s.Deleted, (byte)1)
                        .Set(s => s.DeletedDate, now)
                        .Set(s => s.DeletedUser, userName)
                        .UpdateAsync(token).ConfigureAwait(false);

                    await versionRepository.InsertAsync(new FirstResponderThresholdVersion
                    {
                        FirstResponderThresholdId = current.Id,
                        Key = key,
                        OverrideValue = null,
                        Active = 1,
                        Version = latest + 1,
                        ActionId = (short)FirstResponderThresholdAction.Reset,
                        ChangeNote = changeNote,
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return FirstResponderThresholdWriteOutcome.Conflict;
            }

            return outcome;
        }
    }
}
