/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessEmissionRepository(DbContext dbContext, int? tenantRegistryId = null)
    {
        public async Task<long> InsertAsync(ProcessEmission model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token);

            return model.Id;
        }

        public Task<List<ProcessEmission>> GetByStatusIdBusinessKeyOrderByIdDescAsync(short? statusId,
            bool problemsOnly,
            string businessKey, int limit, CancellationToken token = default)
        {
            return dbContext.ProcessEmission
                .Where(w => w.TenantRegistryId == tenantRegistryId
                            && (statusId == null || w.StatusId == statusId)
                            && (!problemsOnly || w.StatusId != 1)
                            && (businessKey == null || w.BusinessKey == businessKey))
                .OrderByDescending(o => o.Id)
                .Take(limit)
                .ToListAsync(token);
        }

        public async Task<Dictionary<short, int>> CountByStatusAsync(CancellationToken token = default)
        {
            var rows = await dbContext.ProcessEmission.Where(w => w.TenantRegistryId == tenantRegistryId)
                .GroupBy(g => g.StatusId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(token);

            return rows.ToDictionary(r => r.Key, r => r.Count);
        }
    }
}