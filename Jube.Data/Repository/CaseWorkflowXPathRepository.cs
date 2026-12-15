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

using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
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
    public class CaseWorkflowXPathRepository
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public CaseWorkflowXPathRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public CaseWorkflowXPathRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public Task<bool> ExistsCaseWorkflowAsync(int caseWorkflowId, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.AnyAsync(w =>
                w.Id == caseWorkflowId
                && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflowXPath> GetByNameCaseWorkflowIdAsync(string name, int caseWorkflowId,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflowXPath
                .FirstOrDefaultAsync(f =>
                    f.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.CaseWorkflowId == caseWorkflowId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<CaseField> GetSourceByCaseWorkflowIdSourceGuidAsync(int caseWorkflowId, Guid? sourceGuid,
            int sourceMemberId, CancellationToken token = default)
        {
            if (sourceGuid is null || sourceGuid == Guid.Empty)
            {
                return null;
            }

            return (await GetSourcesByCaseWorkflowIdAsync(caseWorkflowId, token))
                .FirstOrDefault(f => f.Guid == sourceGuid.Value && (int)f.Member == sourceMemberId);
        }

        public async Task<List<CaseField>> GetSourcesByCaseWorkflowIdAsync(int caseWorkflowId,
            CancellationToken token = default)
        {
            var modelId = await dbContext.CaseWorkflow
                .Where(w => w.Id == caseWorkflowId && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                                                   && (w.Deleted == 0 || w.Deleted == null))
                .Select(w => w.EntityAnalysisModelId).FirstOrDefaultAsync(token);

            return modelId is null
                ? []
                : await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(dbContext)
                    .ExecuteAsync(modelId.Value, token);
        }

        public async Task<IEnumerable<CaseWorkflowXPath>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowXPath>> GetByCasesWorkflowIdActiveDrillOnlyAsync(int casesWorkflowId,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                                w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                            && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                            && w.Active == 1
                            && w.CaseWorkflowId == casesWorkflowId
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowXPathRole
                                .Where(r => r.CaseWorkflowXPathGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowXPath>> GetByCasesWorkflowGuidActiveDrillOnlyAsync(
            Guid casesWorkflowGuid, CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                                w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                            && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                            && w.Active == 1
                            && w.CaseWorkflow.Guid == casesWorkflowGuid
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowXPathRole
                                .Where(r => r.CaseWorkflowXPathGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowXPath>> GetByCasesWorkflowIdActiveOnlyAsync(int casesWorkflowId,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                                w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                            && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                            && w.Active == 1
                            && w.CaseWorkflowId == casesWorkflowId
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowXPathRole
                                .Where(r => r.CaseWorkflowXPathGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowXPath>> GetByCasesWorkflowGuidActiveOnlyAsync(Guid casesWorkflowGuid,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                                w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                            && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                            && w.Active == 1
                            && w.CaseWorkflow.Guid == casesWorkflowGuid
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowXPathRole
                                .Where(r => r.CaseWorkflowXPathGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflowXPath>> GetByCasesWorkflowIdOrderByIdDescAsync(int casesWorkflowId,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.CaseWorkflowId == casesWorkflowId && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<CaseWorkflowXPath> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.CaseWorkflowXPath.FirstOrDefaultAsync(w =>
                w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflowXPath> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseWorkflowXPath.FirstOrDefaultAsync(w =>
                w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<CaseWorkflowXPath> InsertAsync(CaseWorkflowXPath model, CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<CaseWorkflowXPath> UpdateAsync(CaseWorkflowXPath model, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.CaseWorkflowXPath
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
            return dbContext.CaseWorkflowXPath
                .Where(d => d.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<List<CaseWorkflowXPath>> GetByCaseWorkflowIdAllTenantsAsync(int caseWorkflowId,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflowId == caseWorkflowId && (w.Deleted == null || w.Deleted == 0))
                .ToListAsync(token);
        }

        private async Task<CaseWorkflowXPath> UpdateVersionedAsync(CaseWorkflowXPath model, CancellationToken token)
        {
            var existing = await dbContext.CaseWorkflowXPath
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

            await OptimisticConcurrency.ClaimAsync<CaseWorkflowXPath>(dbContext, existing.Id, model.Version,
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

            var audit = new CaseWorkflowXPathVersion
            {
                CaseWorkflowXPathId = existing.Id,
                CaseWorkflowId = existing.CaseWorkflowId,
                Name = existing.Name,
                Description = existing.Description,
                XPath = existing.XPath,
                SourceKindId = existing.SourceKindId,
                SourceGuid = existing.SourceGuid,
                SourceMemberId = existing.SourceMemberId,
                CompositionKindId = existing.CompositionKindId,
                Composition = existing.Composition,
                Active = existing.Active,
                Locked = existing.Locked,
                InheritedId = existing.InheritedId,
                ConditionalRegularExpressionFormatting = existing.ConditionalRegularExpressionFormatting,
                ConditionalFormatForeColor = existing.ConditionalFormatForeColor,
                ConditionalFormatBackColor = existing.ConditionalFormatBackColor,
                RegularExpression = existing.RegularExpression,
                ForeRowColorScope = existing.ForeRowColorScope,
                BackRowColorScope = existing.BackRowColorScope,
                Drill = existing.Drill,
                BoldLineFormatForeColor = existing.BoldLineFormatForeColor,
                BoldLineFormatBackColor = existing.BoldLineFormatBackColor,
                BoldLineMatched = existing.BoldLineMatched,
                RoleId = existing.RoleId,
                Segment = existing.Segment,
                Guid = existing.Guid,
                CreatedDate = existing.CreatedDate,
                CreatedUser = existing.CreatedUser,
                UpdatedDate = existing.UpdatedDate,
                UpdatedUser = existing.UpdatedUser,
                Deleted = existing.Deleted,
                DeletedUser = existing.DeletedUser,
                DeletedDate = existing.DeletedDate,
                Version = existing.Version
            };

            await dbContext.InsertAsync(audit, token: token);

            return model;
        }
    }
}