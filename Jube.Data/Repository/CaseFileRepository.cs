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

    public class CaseFileRepository
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public CaseFileRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public CaseFileRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public CaseFileRepository(DbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IEnumerable<CaseFile>> GetByCaseKeyValueActiveOnlyAsync(string key, string value,
            CancellationToken token = default)
        {
            return await dbContext.CaseFile.Where(w => tenantRegistryId.HasValue
                    && w.Case.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.Case.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                       w.Case.CaseWorkflow.EntityAnalysisModel.Deleted == null))
                .Where(w => (w.Case.CaseWorkflow.Deleted == 0 || w.Case.CaseWorkflow.Deleted == null)
                    && (w.Case.CaseWorkflowStatus.Deleted == 0 || w.Case.CaseWorkflowStatus.Deleted == null))
                .Where(w => w.CaseKey == key
                    && w.CaseKeyValue == value
                    && (w.Deleted == 0 || w.Deleted == null))
                .Where(w => (w.CaseNoteId == null
                       || dbContext.CaseNote.Any(n => n.Id == w.CaseNoteId
                                                      && (n.ActionId == null
                                                          || dbContext.CaseWorkflowActionRole
                                                              .Where(r => dbContext.CaseWorkflowAction
                                                                              .Any(a => a.Id == n.ActionId
                                                                                  && a.Guid == r.CaseWorkflowActionGuid)
                                                                          && (r.Deleted == 0 || r.Deleted == null))
                                                              .Any(r => dbContext.RoleRegistry
                                                                  .Where(rr => rr.Guid == r.RoleRegistryGuid
                                                                               && (rr.Deleted == 0 ||
                                                                                   rr.Deleted == null))
                                                                  .Any(rr => dbContext.UserRegistry
                                                                      .Any(u => u.RoleRegistryGuid == rr.Guid
                                                                          && u.Name == userName)))))))
                .Where(w => dbContext.CaseWorkflowRole
                       .Where(r => r.CaseWorkflowGuid == w.Case.CaseWorkflow.Guid
                                   && (r.Deleted == 0 || r.Deleted == null))
                       .Any(r => dbContext.RoleRegistry
                           .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                           .Any(rr => dbContext.UserRegistry
                               .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => dbContext.CaseWorkflowStatusRole
                       .Where(r => r.CaseWorkflowStatusGuid == w.Case.CaseWorkflowStatus.Guid
                                   && (r.Deleted == 0 || r.Deleted == null))
                       .Any(r => dbContext.RoleRegistry
                           .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                           .Any(rr => dbContext.UserRegistry
                               .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .OrderByDescending(o => o.Id).ToListAsync(token);
        }

        public Task<CaseFile> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.CaseFile.FirstOrDefaultAsync(w
                => tenantRegistryId.HasValue
                   && w.Case.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                   && w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.CaseFile
                .Where(d => d.Case.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && d.Id == id
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task<CaseFile> InsertAsync(CaseFile model, CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<List<CaseFile>> GetByCaseNoteIdsOrderByIdAsync(IReadOnlyCollection<int> caseNoteIds,
            CancellationToken token = default)
        {
            return dbContext.CaseFile
                .Where(w => w.CaseNoteId != null && caseNoteIds.Contains(w.CaseNoteId.Value)
                                                 && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => new CaseFile
                {
                    Id = s.Id, CaseNoteId = s.CaseNoteId, CaseResearchId = s.CaseResearchId, CaseId = s.CaseId,
                    CaseKey = s.CaseKey, CaseKeyValue = s.CaseKeyValue, Name = s.Name, Extension = s.Extension,
                    ContentType = s.ContentType, Size = s.Size, CreatedUser = s.CreatedUser, CreatedDate = s.CreatedDate
                })
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<List<CaseFile>> GetByCaseResearchIdsOrderByIdAsync(IReadOnlyCollection<int> caseResearchIds,
            CancellationToken token = default)
        {
            return dbContext.CaseFile
                .Where(w => w.CaseResearchId != null && caseResearchIds.Contains(w.CaseResearchId.Value)
                                                     && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => new CaseFile
                {
                    Id = s.Id, CaseNoteId = s.CaseNoteId, CaseResearchId = s.CaseResearchId, CaseId = s.CaseId,
                    CaseKey = s.CaseKey, CaseKeyValue = s.CaseKeyValue, Name = s.Name, Extension = s.Extension,
                    ContentType = s.ContentType, Size = s.Size, CreatedUser = s.CreatedUser, CreatedDate = s.CreatedDate
                })
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }
    }
}