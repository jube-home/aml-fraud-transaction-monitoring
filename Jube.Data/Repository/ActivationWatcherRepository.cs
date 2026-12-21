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
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class ActivationWatcherRepository
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;

        public ActivationWatcherRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public ActivationWatcherRepository(DbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public Task<ActivationWatcher> GetLastAsync(CancellationToken token = default)
        {
            return dbContext.ActivationWatcher.OrderByDescending(s => s.Id).FirstOrDefaultAsync(token);
        }

        public async Task<IEnumerable<ActivationWatcher>> GetAllSinceIdAsync(int id, int limit,
            CancellationToken token = default)
        {
            return await dbContext.ActivationWatcher
                .Where(w => w.Id > id)
                .OrderByDescending(s => s.Id).Take(limit).ToListAsync(token);
        }

        public async Task<IEnumerable<ActivationWatcher>> GetByDateRangeAscendingAsync(DateTime? dateFrom,
            DateTime? dateTo, int limit, string key = null, string keyValue = null,
            CancellationToken token = default)
        {
            if (!tenantRegistryId.HasValue)
            {
                return [];
            }

            var newest = await dbContext.ActivationWatcher
                .Where(w =>
                    (dateFrom == null || w.CreatedDate > dateFrom) && (dateTo == null || w.CreatedDate <= dateTo)
                                                                   && (key == null || w.Key == key)
                                                                   && (keyValue == null || w.KeyValue == keyValue)
                                                                   && w.TenantRegistryId == tenantRegistryId)
                .OrderByDescending(s => s.Id).Take(limit).ToListAsync(token);

            newest.Reverse();

            return newest;
        }

        public async Task<ActivationWatcher> InsertAsync(ActivationWatcher model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<bool> InsertUnlessPresentAsync(ActivationWatcher model, CancellationToken token = default)
        {
            if (await dbContext.ActivationWatcher.AnyAsync(w =>
                    w.CreatedDate == model.CreatedDate
                    && w.Key == model.Key
                    && w.KeyValue == model.KeyValue
                    && w.TenantRegistryId == model.TenantRegistryId
                    && w.ActivationRuleSummary == model.ActivationRuleSummary, token))
            {
                return false;
            }

            await InsertAsync(model, token).ConfigureAwait(false);

            return true;
        }
    }
}