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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Concurrency;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessTaskCompletionRepository(DbContext dbContext, int tenantRegistryId)
    {
        public Task<ProcessTaskCompletion> GetAsync(string engineTaskId, CancellationToken token = default)
        {
            return dbContext.ProcessTaskCompletion
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.EngineTaskId == engineTaskId && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public async Task<ProcessTaskCompletion> TryBeginAsync(ProcessTaskCompletion model,
            CancellationToken token = default)
        {
            model.TenantRegistryId = tenantRegistryId;
            model.StartedDate = DateTime.UtcNow;

            try
            {
                model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token);

                return model;
            }
            catch (Exception ex) when (UniqueViolationCheck.Is(ex))
            {
                return null;
            }
        }

        public Task<int> SetEntryAsync(long id, int formEntryId, CancellationToken token = default)
        {
            return dbContext.ProcessTaskCompletion.Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .Set(s => s.FormEntryId, formEntryId)
                .UpdateAsync(token);
        }

        public Task<int> AcknowledgeAsync(long id, CancellationToken token = default)
        {
            return dbContext.ProcessTaskCompletion.Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .Set(s => s.AcknowledgedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> DeleteUnsubmittedAsync(long id, CancellationToken token = default)
        {
            return dbContext.ProcessTaskCompletion
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.FormEntryId == null
                            && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, "completion-abandoned")
                .UpdateAsync(token);
        }
    }
}
