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

using Jube.Data.Query.GetApprovedEntityQuery;
using Jube.Data.Repository.Models;

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Extensions;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;
    using Jube.Data.Helpers;

    public class ExhaustiveSearchInstanceRepository :
        VersionedApprovalRepository<ExhaustiveSearchInstance, ExhaustiveSearchInstanceVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public ExhaustiveSearchInstanceRepository(DbContext dbContext, string userName) : this(dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public ExhaustiveSearchInstanceRepository(DbContext dbContext, int tenantRegistryId) : this(dbContext,
            tenantRegistryId, null)
        {
        }

        public ExhaustiveSearchInstanceRepository(DbContext dbContext) : this(dbContext, null, null)
        {
        }

        private ExhaustiveSearchInstanceRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) : base(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
            nameof(ExhaustiveSearchInstanceVersion.ExhaustiveSearchInstanceId), tenantRegistryId, userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<ExhaustiveSearchInstance> LoadForMutationAsync(int id, CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<bool> ParentModelVisibleAsync(int entityAnalysisModelId, CancellationToken token = default)
        {
            return EntityAnalysisModelParentGuard.IsVisibleAsync(dbContext, tenantRegistryId, entityAnalysisModelId,
                token);
        }

        public Task<ExhaustiveSearchInstance> GetByNameEntityAnalysisModelIdAsync(string name,
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.ExhaustiveSearchInstance
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<ExhaustiveSearchInstance>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.ExhaustiveSearchInstance
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<ExhaustiveSearchInstance>> GetByEntityAnalysisModelIdOrderByIdAsync(
            int entityAnalysisModelId, bool includeDeleted = false, CancellationToken token = default)
        {
            return await dbContext.ExhaustiveSearchInstance.Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (includeDeleted || w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<ExhaustiveSearchInstance>> GetByEntityAnalysisModelIdOrderByNameAsync(
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return await dbContext.ExhaustiveSearchInstance.Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<ExhaustiveSearchInstance> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ExhaustiveSearchInstance.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Id == id, token);
        }

        public Task<ExhaustiveSearchInstance> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.ExhaustiveSearchInstance.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<ExhaustiveSearchInstance> InsertAsync(ExhaustiveSearchInstance model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.UpdatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<ExhaustiveSearchInstance> UpdateAsync(ExhaustiveSearchInstance model,
            CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public async Task<ExhaustiveSearchInstance> SetActiveAsync(int id, bool active,
            CancellationToken token = default)
        {
            var existing = await GetByIdAsync(id, token).ConfigureAwait(false);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var activeByte = Convert.ToByte(active ? 1 : 0);
            var updatedDate = DateTime.UtcNow;

            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Active, activeByte)
                .Set(s => s.UpdatedDate, updatedDate)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            existing.Active = activeByte;
            existing.UpdatedDate = updatedDate;

            return existing;
        }

        public async Task<ExhaustiveSearchInstance> SetMonitoringThresholdAsync(int id, double? monitoringThreshold,
            string changedBy, CancellationToken token = default)
        {
            var existing = await GetByIdAsync(id, token).ConfigureAwait(false);

            if (existing == null || existing.Deleted == 1 || existing.Locked == 1)
            {
                throw new KeyNotFoundException();
            }

            if (Nullable.Equals(existing.MonitoringThreshold, monitoringThreshold))
            {
                return existing;
            }

            var version = existing.Version.GetValueOrDefault() + 1;
            var now = DateTime.UtcNow;

            await dbContext.InTransactionAsync(async () =>
            {
                await ArchiveAsync(existing, token).ConfigureAwait(false);

                var records = await dbContext.ExhaustiveSearchInstance
                    .Where(d => d.Id == id && d.Version == existing.Version)
                    .Set(s => s.MonitoringThreshold, monitoringThreshold)
                    .Set(s => s.Version, version)
                    .Set(s => s.CreatedUser, changedBy)
                    .Set(s => s.CreatedDate, now)
                    .Set(s => s.UpdatedDate, now)
                    .UpdateAsync(token).ConfigureAwait(false);

                if (records == 0)
                {
                    throw new KeyNotFoundException();
                }
            }, token).ConfigureAwait(false);

            existing.MonitoringThreshold = monitoringThreshold;
            existing.Version = version;
            existing.CreatedUser = changedBy;
            existing.CreatedDate = now;
            existing.UpdatedDate = now;

            return existing;
        }

        public async Task StopAsync(Guid exhaustiveSearchInstanceGuid, CancellationToken token = default)
        {
            var stoppedWhileAwaiting = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Guid == exhaustiveSearchInstanceGuid
                    && (d.Deleted == 0 || d.Deleted == null)
                    && (d.StatusId == 0 || d.StatusId == null))
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.StatusId, (byte)19)
                .UpdateAsync(token).ConfigureAwait(false);

            if (stoppedWhileAwaiting > 0)
            {
                return;
            }

            await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Guid == exhaustiveSearchInstanceGuid
                    && (d.Deleted == 0 || d.Deleted == null)
                    && d.StatusId != 19)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.StatusId, (byte)18)
                .UpdateAsync(token).ConfigureAwait(false);
        }

        public async Task<bool> IsStoppingOrStoppedAsync(int id, CancellationToken token = default)
        {
            return await dbContext.ExhaustiveSearchInstance.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && (w.StatusId == 18 || w.StatusId == 19)
                && w.Id == id && (w.Deleted == 0 || w.Deleted == null), token).ConfigureAwait(false) == null;
        }

        public async Task UpdateStatusAsync(int id, byte statusId, CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.StatusId, statusId)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task UpdateBootstrapAsync(int id, int rowsAdded, string method, CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.BootstrapRowsAdded, rowsAdded)
                .Set(s => s.BootstrapMethod, method)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task UpdateAnomalyReportAsync(int id, string reportJson, CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.AnomalyReportJson, reportJson)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task UpdateCompletedAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.CompletedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task UpdateModelsAsync(int id, int models, CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Models, models)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task UpdateModelsSinceBestAsync(int id, int modelsSinceBest, CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ModelsSinceBest, modelsSinceBest)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task UpdateBestScoreAsync(int id, double score, int topologyComplexity,
            CancellationToken token = default)
        {
            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Score, score)
                .Set(s => s.TopologyComplexity, topologyComplexity)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => DeleteVersionedAsync(id, token), token);
        }

        public Task DeleteByTenantRegistryIdOutsideOfInstanceAsync(int tenantRegistryIdOutsideOfInstance, int importId,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    d.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<bool> IsLiveAsync(int id, CancellationToken token = default)
        {
            var current = await dbContext.ExhaustiveSearchInstance
                .Where(w => w.Id == id
                            && (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                                || !tenantRegistryId.HasValue)
                            && (w.Deleted == 0 || w.Deleted == null))
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (current == null)
            {
                return false;
            }

            if (current.Active == 1)
            {
                return true;
            }

            if (!current.EntityAnalysisModelId.HasValue)
            {
                return false;
            }

            var approved =
                await GetApprovedByEntityAnalysisModelIdOrderByIdAsync(current.EntityAnalysisModelId.Value, token)
                    .ConfigureAwait(false);

            return approved.Any(a => a.Id == id && a.Active == 1);
        }

        public async Task<IEnumerable<ExhaustiveSearchInstance>> GetApprovedByEntityAnalysisModelIdOrderByIdAsync(
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            var current = await dbContext.ExhaustiveSearchInstance
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId)
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            return await new GetApprovedEntityQuery<ExhaustiveSearchInstance, ExhaustiveSearchInstanceVersion>(
                    dbContext,
                    EntityApprovalKind.ExhaustiveSearchInstance,
                    nameof(ExhaustiveSearchInstanceVersion.ExhaustiveSearchInstanceId), tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        private async Task<ExhaustiveSearchInstance> UpdateVersionedAsync(ExhaustiveSearchInstance model,
            CancellationToken token)
        {
            var existing = dbContext.ExhaustiveSearchInstance
                .FirstOrDefault(w => w.Id
                                     == model.Id
                                     && (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                                         !tenantRegistryId
                                             .HasValue)
                                     && (w.StatusId == 0 || w.StatusId == null)
                                     && (w.Locked == 0 || w.Locked == null));

            if (existing == null
                || !await ParentModelVisibleAsync(model.EntityAnalysisModelId.GetValueOrDefault(), token)
                    .ConfigureAwait(false))
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<ExhaustiveSearchInstance>(dbContext, existing.Id, model.Version,
                existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;

            await dbContext.UpdateAsync(model, token: token).ConfigureAwait(false);

            var audit = ExhaustiveSearchInstanceVersionMapper.ToVersion(existing);
            audit.ExhaustiveSearchInstanceId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token).ConfigureAwait(false);
            }

            return model;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = await dbContext.ExhaustiveSearchInstance
                .FirstOrDefaultAsync(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == id
                    && (w.Locked == 0 || w.Locked == null)
                    && (w.Deleted == 0 || w.Deleted == null), token).ConfigureAwait(false);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = ExhaustiveSearchInstanceVersionMapper.ToVersion(existing);
            audit.ExhaustiveSearchInstanceId = existing.Id;

            await dbContext.InsertAsync(audit, token: token).ConfigureAwait(false);

            var records = await dbContext.ExhaustiveSearchInstance
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Locked == 0 || d.Locked == null)
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.Version, (existing.Version ?? 1) + 1)
                .UpdateAsync(token).ConfigureAwait(false);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            var deletedState = ExhaustiveSearchInstanceVersionMapper.ToVersion(existing);
            deletedState.ExhaustiveSearchInstanceId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }
    }
}