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
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Data.Repository
{
    public class AskJoobySettingRepository(DbContext dbContext, string userName)
    {
        private readonly AskJoobySettingVersionRepository versionRepository = new(dbContext);

        public Task<List<AskJoobySetting>> GetByTenantRegistryIdOrPlatformAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.AskJoobySetting
                .Where(w => (w.TenantRegistryId == tenantRegistryId || w.TenantRegistryId == null) && w.Deleted == 0)
                .ToListAsync(token);
        }

        public Task<List<AskJoobySetting>> GetByTenantRegistryIdAsync(int? tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.AskJoobySetting
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .ToListAsync(token);
        }

        public Task<AskJoobySetting> GetByTenantRegistryIdKeyAsync(int? tenantRegistryId, string key, CancellationToken token = default)
        {
            return dbContext.AskJoobySetting
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Key == key && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public async Task<AskJoobySettingWriteOutcome> SetAsync(int? tenantRegistryId, string key, string value,
            string changeNote, AskJoobySettingAction action, int? revertedFromVersion, int? expectedVersion,
            CancellationToken token = default)
        {
            var outcome = AskJoobySettingWriteOutcome.Written;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var current = await GetByTenantRegistryIdKeyAsync(tenantRegistryId, key, token).ConfigureAwait(false);

                    var latest = await versionRepository.GetLastVersionByTenantRegistryIdKeyAsync(tenantRegistryId, key, token)
                        .ConfigureAwait(false);

                    if (expectedVersion is not null && expectedVersion != latest)
                    {
                        outcome = AskJoobySettingWriteOutcome.Conflict;

                        return;
                    }

                    var version = latest + 1;
                    var now = DateTime.UtcNow;
                    int settingId;

                    if (current is null)
                    {
                        settingId = await dbContext.InsertWithInt32IdentityAsync(new AskJoobySetting
                        {
                            TenantRegistryId = tenantRegistryId,
                            Key = key,
                            Value = value,
                            Version = version,
                            CreatedDate = now,
                            CreatedUser = userName,
                            UpdatedDate = now,
                            UpdatedUser = userName
                        }, token: token).ConfigureAwait(false);
                    }
                    else
                    {
                        settingId = current.Id;

                        await dbContext.AskJoobySetting.Where(w => w.Id == settingId)
                            .Set(s => s.Value, value)
                            .Set(s => s.Version, version)
                            .Set(s => s.UpdatedDate, now)
                            .Set(s => s.UpdatedUser, userName)
                            .UpdateAsync(token).ConfigureAwait(false);
                    }

                    await versionRepository.InsertAsync(new AskJoobySettingVersion
                    {
                        AskJoobySettingId = settingId,
                        TenantRegistryId = tenantRegistryId,
                        Key = key,
                        Value = value,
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
                return AskJoobySettingWriteOutcome.Conflict;
            }

            return outcome;
        }

        public async Task<AskJoobySettingWriteOutcome> ResetAsync(int? tenantRegistryId, string key,
            string changeNote, int? expectedVersion, CancellationToken token = default)
        {
            var outcome = AskJoobySettingWriteOutcome.Written;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var current = await GetByTenantRegistryIdKeyAsync(tenantRegistryId, key, token).ConfigureAwait(false);

                    if (current is null)
                    {
                        outcome = AskJoobySettingWriteOutcome.NothingToReset;

                        return;
                    }

                    var latest = await versionRepository.GetLastVersionByTenantRegistryIdKeyAsync(tenantRegistryId, key, token)
                        .ConfigureAwait(false);

                    if (expectedVersion is not null && expectedVersion != latest)
                    {
                        outcome = AskJoobySettingWriteOutcome.Conflict;

                        return;
                    }

                    var now = DateTime.UtcNow;

                    await dbContext.AskJoobySetting.Where(w => w.Id == current.Id)
                        .Set(s => s.Deleted, (byte)1)
                        .Set(s => s.DeletedDate, now)
                        .Set(s => s.DeletedUser, userName)
                        .UpdateAsync(token).ConfigureAwait(false);

                    await versionRepository.InsertAsync(new AskJoobySettingVersion
                    {
                        AskJoobySettingId = current.Id,
                        TenantRegistryId = tenantRegistryId,
                        Key = key,
                        Value = null,
                        Version = latest + 1,
                        ActionId = (short)AskJoobySettingAction.Reset,
                        ChangeNote = changeNote,
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return AskJoobySettingWriteOutcome.Conflict;
            }

            return outcome;
        }
    }
}
