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
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using Npgsql;
    using Poco;

    public class UserPreferenceRepository(DbContext dbContext, string userName, int tenantRegistryId)
    {
        public Task<UserPreference> GetByKeyAsync(string key, CancellationToken token = default)
        {
            return dbContext.UserPreference.FirstOrDefaultAsync(w
                => w.TenantRegistryId == tenantRegistryId
                   && w.UserName == userName
                   && w.Key == key, token);
        }

        public async Task<UserPreference> UpsertAsync(string key, string json, CancellationToken token = default)
        {
            if (await TryUpdateAsync(key, json, token).ConfigureAwait(false))
            {
                return await GetByKeyAsync(key, token).ConfigureAwait(false);
            }

            var now = DateTime.UtcNow;

            try
            {
                await dbContext.InsertWithInt32IdentityAsync(new UserPreference
                {
                    TenantRegistryId = tenantRegistryId,
                    UserName = userName,
                    Key = key,
                    Json = json,
                    CreatedDate = now,
                    UpdatedDate = now
                }, token: token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await TryUpdateAsync(key, json, token).ConfigureAwait(false);
            }

            return await GetByKeyAsync(key, token).ConfigureAwait(false);
        }

        private async Task<bool> TryUpdateAsync(string key, string json, CancellationToken token)
        {
            var updated = await dbContext.UserPreference
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.UserName == userName && w.Key == key)
                .Set(w => w.Json, json)
                .Set(w => w.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            return updated > 0;
        }
    }
}