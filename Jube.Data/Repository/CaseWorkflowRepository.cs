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
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class CaseWorkflowRepository
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public CaseWorkflowRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public CaseWorkflowRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public Task<bool> ExistsEntityAnalysisModelAsync(int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel.AnyAsync(w =>
                w.Id == entityAnalysisModelId
                && w.TenantRegistryId == tenantRegistryId
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<bool> ExistsVisualisationRegistryAsync(Guid visualisationRegistryGuid,
            CancellationToken token = default)
        {
            return dbContext.VisualisationRegistry.AnyAsync(w =>
                w.Guid == visualisationRegistryGuid
                && w.TenantRegistryId == tenantRegistryId
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<bool> ExistsNumericRequestXPathAsync(int entityAnalysisModelId, string name,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath.AnyAsync(w =>
                w.EntityAnalysisModelId == entityAnalysisModelId
                && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Name.ToLower() == name.ToLower()
                && (w.DataTypeId == 2 || w.DataTypeId == 3)
                && w.Active == 1
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<bool> ExistsGraphRegistryAsync(Guid graphRegistryGuid, CancellationToken token = default)
        {
            return dbContext.GraphRegistry.AnyAsync(w =>
                w.Guid == graphRegistryGuid
                && w.TenantRegistryId == tenantRegistryId
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflow> GetByNameEntityAnalysisModelIdAsync(string name, int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflow
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<CaseWorkflow>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.Deleted == 0 || w.Deleted == null)).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflow>> GetByEntityAnalysisModelIdOrderByIdAsync(int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return await dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.EntityAnalysisModelId == entityAnalysisModelId &&
                            (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflow>> GetByEntityAnalysisModelIdActiveOnlyAsync(
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return await dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.Active == 1
                            && w.EntityAnalysisModelId == entityAnalysisModelId
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).ToListAsync(token);
        }

        public async Task<IEnumerable<CaseWorkflow>> GetByEntityAnalysisModelGuidActiveOnlyAsync(
            Guid entityAnalysisModelGuid, CancellationToken token = default)
        {
            return await dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.Active == 1
                            && w.EntityAnalysisModel.Guid == entityAnalysisModelGuid
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).ToListAsync(token);
        }

        public Task<CaseWorkflow> GetByGuidActiveOnlyWithRoleAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.Active == 1
                            && w.Guid == guid
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && dbContext.CaseWorkflowRole
                                .Where(r => r.CaseWorkflowGuid == w.Guid
                                            && (r.Deleted == 0 || r.Deleted == null))
                                .Any(r => dbContext.RoleRegistry
                                    .Where(rr =>
                                        rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                    .Any(rr => dbContext.UserRegistry
                                        .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                ).FirstOrDefaultAsync(token);
        }

        public Task<CaseWorkflow> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflow> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<CaseWorkflow> GetByIdIncludingDeletedAsync(int id, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Id == id, token);
        }

        public Task<CaseWorkflow> GetByGuidIncludingDeletedAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                && w.Guid == guid, token);
        }

        public async Task<CaseWorkflow> InsertAsync(CaseWorkflow model, CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<CaseWorkflow> UpdateAsync(CaseWorkflow model, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public static bool RiskInputsChanged(CaseWorkflow before, CaseWorkflow after)
        {
            return before.ValueField != after.ValueField
                   || before.TypologySeverityId != after.TypologySeverityId
                   // ReSharper disable once CompareOfFloatsByEqualityOperator
                   || before.RiskKappa != after.RiskKappa
                   // ReSharper disable once CompareOfFloatsByEqualityOperator
                   || before.RiskRho != after.RiskRho
                   // ReSharper disable once CompareOfFloatsByEqualityOperator
                   || before.RiskPriorStrength != after.RiskPriorStrength
                   // ReSharper disable once CompareOfFloatsByEqualityOperator
                   || before.RiskBaseRatePrior != after.RiskBaseRatePrior
                   || before.RiskDeadlineLaneDays != after.RiskDeadlineLaneDays
                   // ReSharper disable once CompareOfFloatsByEqualityOperator
                   || before.RiskKeyHistoryHalfLifeDays != after.RiskKeyHistoryHalfLifeDays
                   || before.RiskImpactWeights != after.RiskImpactWeights
                   || before.RiskMoneyBands != after.RiskMoneyBands;
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.CaseWorkflow
                .Where(d => d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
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
            return dbContext.CaseWorkflow
                .Where(d => d.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<List<CaseWorkflow>> GetAllTenantsActiveOnlyAsync(CancellationToken token = default)
        {
            return dbContext.CaseWorkflow
                .Where(w => w.Active == 1 && (w.Deleted == null || w.Deleted == 0))
                .ToListAsync(token);
        }

        public Task<CaseWorkflow> GetByGuidAllTenantsAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseWorkflow.FirstOrDefaultAsync(
                w => w.Guid == guid && (w.Deleted == null || w.Deleted == 0),
                token);
        }

        public Task<List<CaseWorkflow>> GetByEntityAnalysisModelIdsAsync(
            IReadOnlyCollection<int> entityAnalysisModelIds,
            CancellationToken token = default)
        {
            return dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModelId != null
                            && entityAnalysisModelIds.Contains(w.EntityAnalysisModelId.Value)
                            && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        private async Task<CaseWorkflow> UpdateVersionedAsync(CaseWorkflow model, CancellationToken token)
        {
            var existing = await dbContext.CaseWorkflow
                .FirstOrDefaultAsync(w => w.Id
                                          == model.Id
                                          && w.EntityAnalysisModel.TenantRegistryId ==
                                          tenantRegistryId
                                          && (w.Deleted == 0 || w.Deleted == null)
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<CaseWorkflow>(dbContext, existing.Id, model.Version,
                existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Guid = existing.Guid;
            model.CreatedUser = existing.CreatedUser;
            model.CreatedDate = existing.CreatedDate;
            model.UpdatedUser = userName;
            model.UpdatedDate = DateTime.UtcNow;
            model.ImportId = existing.ImportId;
            model.EntityAnalysisModelId = existing.EntityAnalysisModelId;
            model.TenantRegistryId = existing.TenantRegistryId;

            await dbContext.UpdateAsync(model, token: token);

            var audit = CaseWorkflowVersionMapper.ToVersion(existing);
            audit.CaseWorkflowId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            if (RiskInputsChanged(existing, model))
            {
                await new CaseRepository(dbContext).UpdateRiskRecheckByCaseWorkflowGuidOpenOnlyAsync(existing.Guid,
                    existing.TypologySeverityId != model.TypologySeverityId
                        ? CaseRiskTrigger.TypologyChanged
                        : CaseRiskTrigger.ModelChanged, token);
            }

            return model;
        }
    }
}