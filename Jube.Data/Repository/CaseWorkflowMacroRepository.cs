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

using Jube.Data.Extensions;
using Jube.Data.Helpers;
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
    public class CaseWorkflowMacroRepository
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public CaseWorkflowMacroRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public CaseWorkflowMacroRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public Task<bool> ExistsCaseWorkflowAsync(int caseWorkflowId, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.AnyAsync(w =>
                w.Id == caseWorkflowId
                && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflowMacro> GetByNameCaseWorkflowIdAsync(string name, int caseWorkflowId,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro
                .FirstOrDefaultAsync(f =>
                    f.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.CaseWorkflowId == caseWorkflowId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<CaseWorkflowMacro>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowMacro>> GetByCasesWorkflowIdActiveOnlyAsync(int casesWorkflowId,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                                w.CaseWorkflow.EntityAnalysisModel.Deleted == null))
                .Where(w => (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                    && w.Active == 1
                    && w.CaseWorkflowId == casesWorkflowId)
                .Where(w => w.Deleted == 0 || w.Deleted == null)
                .Where(w => dbContext.CaseWorkflowMacroRole
                                .Where(r => r.CaseWorkflowMacroGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .ToArrayAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowMacro>> GetByCasesWorkflowGuidActiveOnlyAsync(Guid casesWorkflowGuid,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                                w.CaseWorkflow.EntityAnalysisModel.Deleted == null))
                .Where(w => (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                    && w.CaseWorkflow.Guid == casesWorkflowGuid
                    && w.Active == 1)
                .Where(w => w.Deleted == 0 || w.Deleted == null)
                .Where(w => dbContext.CaseWorkflowMacroRole
                                .Where(r => r.CaseWorkflowMacroGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowMacro>> GetByCasesWorkflowIdOrderByIdAsync(int casesWorkflowId,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.CaseWorkflowId == casesWorkflowId && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<CaseWorkflowMacro> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro.FirstOrDefaultAsync(w =>
                w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflowMacro> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro.FirstOrDefaultAsync(w =>
                w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflowMacro> GetByIdActiveOnlyAsync(int id, CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                    w.CaseWorkflow.EntityAnalysisModel.Deleted == null))
                .Where(w => (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                    && w.Active == 1)
                .Where(w => dbContext.CaseWorkflowMacroRole
                    .Where(r => r.CaseWorkflowMacroGuid == w.Guid
                                && (r.Deleted == 0 || r.Deleted == null))
                    .Any(r => dbContext.RoleRegistry
                        .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                        .Any(rr => dbContext.UserRegistry
                            .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => dbContext.CaseWorkflowRole
                    .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                && (r.Deleted == 0 || r.Deleted == null))
                    .Any(r => dbContext.RoleRegistry
                        .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                        .Any(rr => dbContext.UserRegistry
                            .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => w.Id == id
                    && (w.Deleted == 0 || w.Deleted == null))
                .FirstOrDefaultAsync(token);
        }

        public Task<CaseWorkflowMacro> GetByIdCaseWorkflowGuidActiveOnlyAsync(int id, Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && w.CaseWorkflow.Guid == caseWorkflowGuid
                    && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                    w.CaseWorkflow.EntityAnalysisModel.Deleted == null))
                .Where(w => (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                    && w.Active == 1)
                .Where(w => dbContext.CaseWorkflowMacroRole
                    .Where(r => r.CaseWorkflowMacroGuid == w.Guid
                                && (r.Deleted == 0 || r.Deleted == null))
                    .Any(r => dbContext.RoleRegistry
                        .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                        .Any(rr => dbContext.UserRegistry
                            .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => dbContext.CaseWorkflowRole
                    .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                && (r.Deleted == 0 || r.Deleted == null))
                    .Any(r => dbContext.RoleRegistry
                        .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                        .Any(rr => dbContext.UserRegistry
                            .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w => w.Id == id
                    && (w.Deleted == 0 || w.Deleted == null))
                .FirstOrDefaultAsync(token);
        }

        public async Task<CaseWorkflowMacro> InsertAsync(CaseWorkflowMacro model, CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<CaseWorkflowMacro> UpdateAsync(CaseWorkflowMacro model, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.CaseWorkflowMacro
                .Where(d => d.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && d.Id == id
                            && (d.Locked == 0 || d.Locked == null)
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

        public Task DeleteByTenantRegistryIdOutsideOfInstanceAsync(int tenantRegistryIdOutsideOfInstance, int importId,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro
                .Where(d => d.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<List<CaseWorkflowMacro>> GetByCaseWorkflowIdsAsync(IReadOnlyCollection<int> caseWorkflowIds,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflowMacro
                .Where(w => w.CaseWorkflowId != null && caseWorkflowIds.Contains(w.CaseWorkflowId.Value)
                                                     && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        private async Task<CaseWorkflowMacro> UpdateVersionedAsync(CaseWorkflowMacro model, CancellationToken token)
        {
            var existing = await dbContext.CaseWorkflowMacro
                .FirstOrDefaultAsync(w => w.Id
                                          == model.Id
                                          && w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId ==
                                          tenantRegistryId
                                          && (w.Deleted == 0 || w.Deleted == null)
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<CaseWorkflowMacro>(dbContext, existing.Id, model.Version,
                existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Guid = existing.Guid;
            model.CreatedUser = existing.CreatedUser;
            model.CreatedDate = existing.CreatedDate;
            model.UpdatedUser = userName;
            model.UpdatedDate = DateTime.UtcNow;
            model.ImportId = existing.ImportId;
            model.CaseWorkflowId = existing.CaseWorkflowId;
            model.InheritedId = existing.InheritedId;

            await dbContext.UpdateAsync(model, token: token);

            var audit = new CaseWorkflowMacroVersion
            {
                CaseWorkflowMacroId = existing.Id,
                CaseWorkflowId = existing.CaseWorkflowId,
                Name = existing.Name,
                Description = existing.Description,
                Active = existing.Active,
                Locked = existing.Locked,
                CreatedDate = existing.CreatedDate,
                CreatedUser = existing.CreatedUser,
                UpdatedDate = existing.UpdatedDate,
                UpdatedUser = existing.UpdatedUser,
                Deleted = existing.Deleted,
                DeletedUser = existing.DeletedUser,
                DeletedDate = existing.DeletedDate,
                InheritedId = existing.InheritedId,
                Version = existing.Version,
                Sql = existing.Sql,
                ImageLocation = existing.ImageLocation,
                EnableHttpEndpoint = existing.EnableHttpEndpoint,
                HttpEndpoint = existing.HttpEndpoint,
                HttpEndpointTypeId = existing.HttpEndpointTypeId,
                EnableNotification = existing.EnableNotification,
                NotificationTypeId = existing.NotificationTypeId,
                NotificationDestination = existing.NotificationDestination,
                NotificationSubject = existing.NotificationSubject,
                NotificationBody = existing.NotificationBody,
                SuccessMessage = existing.SuccessMessage,
                FailureMessage = existing.FailureMessage,
                Guid = existing.Guid
            };

            await dbContext.InsertAsync(audit, token: token);

            return model;
        }
    }
}