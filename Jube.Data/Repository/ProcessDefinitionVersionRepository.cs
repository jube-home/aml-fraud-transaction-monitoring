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
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessDefinitionVersionRepository(DbContext dbContext, string userName)
    {
        public Task<List<ProcessDefinitionVersion>> ListByDefinitionIdsAsync(
            IReadOnlyCollection<int> definitionIds, CancellationToken token = default)
        {
            return dbContext.ProcessDefinitionVersion
                .Where(w => definitionIds.Contains(w.ProcessDefinitionId) && w.Deleted == 0)
                .OrderBy(o => o.ProcessDefinitionId).ThenByDescending(o => o.VersionNumber)
                .ToListAsync(token);
        }

        public Task<ProcessDefinitionVersion> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessDefinitionVersion.Where(w => w.Id == id && w.Deleted == 0).FirstOrDefaultAsync(token);
        }

        public Task<ProcessDefinitionVersion> GetLatestApprovedAsync(int definitionId,
            CancellationToken token = default)
        {
            return dbContext.ProcessDefinitionVersion
                .Where(w => w.ProcessDefinitionId == definitionId && w.Deleted == 0
                                                                  && w.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                .OrderByDescending(o => o.VersionNumber)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<(int TenantRegistryId, string TopicsJson)>> ListApprovedTopicsAcrossTenantsAsync(
            CancellationToken token = default)
        {
            var approved = (byte)ProcessDefinitionVersionStatus.Approved;
            var bpmn = (byte)1;

            return (from v in dbContext.ProcessDefinitionVersion
                    join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                    where v.StatusId == approved && v.Deleted == 0 && d.Deleted == 0 && d.KindId == bpmn
                    select new ValueTuple<int, string>(d.TenantRegistryId, v.TopicsJson))
                .ToListAsync(token);
        }

        public Task<List<(ProcessDefinition Definition, ProcessDefinitionVersion Version)>>
            ListApprovedAcrossTenantsAsync(CancellationToken token = default)
        {
            var approved = (byte)ProcessDefinitionVersionStatus.Approved;

            return (from v in dbContext.ProcessDefinitionVersion
                    join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                    where v.StatusId == approved && v.Deleted == 0 && d.Deleted == 0
                    orderby d.TenantRegistryId, d.Id
                    select new ValueTuple<ProcessDefinition, ProcessDefinitionVersion>(d, v))
                .ToListAsync(token);
        }

        public async Task<int> NextVersionNumberAsync(int definitionId, CancellationToken token = default)
        {
            var latest = await dbContext.ProcessDefinitionVersion
                .Where(w => w.ProcessDefinitionId == definitionId && w.Deleted == 0)
                .OrderByDescending(o => o.VersionNumber)
                .Select(s => (int?)s.VersionNumber)
                .FirstOrDefaultAsync(token);

            return (latest ?? 0) + 1;
        }

        public async Task<ProcessDefinitionVersion> InsertAsync(ProcessDefinitionVersion model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.CreatedUser = userName;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<int> DeleteAsync(int id, int? importId, CancellationToken token = default)
        {
            return dbContext.ProcessDefinitionVersion
                .Where(w => w.Id == id && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token);
        }

        public Task UpdateAsync(ProcessDefinitionVersion model, CancellationToken token = default)
        {
            return dbContext.UpdateAsync(model, token: token);
        }

        public Task MarkApprovedVersionsAsync(int definitionId, int exceptVersionId, ProcessDefinitionVersionStatus status,
            CancellationToken token = default)
        {
            return dbContext.ProcessDefinitionVersion
                .Where(w => w.ProcessDefinitionId == definitionId && w.Id != exceptVersionId && w.Deleted == 0
                                                                  && w.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                .Set(s => s.StatusId, (byte)status)
                .Set(s => s.RetiredDate, status == ProcessDefinitionVersionStatus.Retired ? DateTime.UtcNow : null)
                .UpdateAsync(token);
        }
    }
}
