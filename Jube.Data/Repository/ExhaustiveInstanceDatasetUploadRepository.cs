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
    public class ExhaustiveInstanceDatasetUploadRepository(DbContext dbContext)
    {
        private const byte Pending = (byte)ExhaustiveInstanceDatasetUploadStatus.Pending;
        private const byte Running = (byte)ExhaustiveInstanceDatasetUploadStatus.Running;
        private const byte Succeeded = (byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded;
        private const byte Rejected = (byte)ExhaustiveInstanceDatasetUploadStatus.Rejected;
        private const byte Failed = (byte)ExhaustiveInstanceDatasetUploadStatus.Failed;

        public Task<ExhaustiveInstanceDatasetUpload> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.FirstOrDefaultAsync(
                w => w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<ExhaustiveInstanceDatasetUpload> GetByGuidAsync(Guid guid, int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload
                .FirstOrDefaultAsync(w => w.Guid == guid && w.TenantRegistryId == tenantRegistryId
                                                         && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<List<ExhaustiveInstanceDatasetUpload>> GetByTenantRegistryIdAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<List<Guid>> GetGuidsInUseAsync(IReadOnlyCollection<Guid> guids, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload
                .Where(w => guids.Contains(w.Guid) && (w.Deleted == 0 || w.Deleted == null)).Select(s => s.Guid)
                .ToListAsync(token);
        }

        public Task<int> InsertImportedAsync(ExhaustiveInstanceDatasetUpload model,
            CancellationToken token = default)
        {
            return dbContext.InsertWithInt32IdentityAsync(model, token: token);
        }

        public Task<List<int>> GetLiveIdsByTenantRegistryIdAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => s.Id).ToListAsync(token);
        }

        public Task<int> LogicallyDeleteByIdsAsync(IReadOnlyCollection<int> ids, string deletedUser,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload
                .Where(w => ids.Contains(w.Id) && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, deletedUser)
                .UpdateAsync(token);
        }

        public Task<int> CountPendingOrRunningAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.CountAsync(
                w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null)
                                                            && (w.StatusId == Pending || w.StatusId == Running),
                token);
        }

        public Task<List<int>> GetStaleIdsAsync(DateTime heartbeatBefore, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload
                .Where(w => (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Running
                                                                  && (w.HeartbeatDate == null ||
                                                                      w.HeartbeatDate < heartbeatBefore))
                .Select(s => s.Id).ToListAsync(token);
        }

        public async Task<ExhaustiveInstanceDatasetUpload> InsertAsync(ExhaustiveInstanceDatasetUpload model,
            CancellationToken token = default)
        {
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.StatusId = Pending;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<bool> NameExistsPendingOrRunningAsync(int tenantRegistryId, string name,
            CancellationToken token = default)
        {
            var lower = name.ToLowerInvariant();

            return dbContext.ExhaustiveInstanceDatasetUpload.AnyAsync(
                w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null)
                                                            && (w.StatusId == Pending || w.StatusId == Running) &&
                                                            w.Name.ToLower() == lower, token);
        }

        public Task<int> UpdatePendingToRunningAsync(int id, string claimedBy, CancellationToken token = default)
        {
            var now = DateTime.UtcNow;

            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.Id == id && (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Pending)
                .Set(s => s.StatusId, Running)
                .Set(s => s.StartDate, now)
                .Set(s => s.HeartbeatDate, now)
                .Set(s => s.ClaimedBy, claimedBy)
                .UpdateAsync(token);
        }

        public Task<int> UpdateHeartbeatAsync(int id, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.Id == id && (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Running)
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateRunningToPendingAsync(int id, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.Id == id && (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Running)
                .Set(s => s.StatusId, Pending)
                .Set(s => s.StartDate, (DateTime?)null)
                .Set(s => s.HeartbeatDate, (DateTime?)null)
                .Set(s => s.ClaimedBy, (string)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRunningToSucceededAsync(int id, int datasetId, string name,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.Id == id && (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Running)
                .Set(s => s.StatusId, Succeeded)
                .Set(s => s.DatasetId, datasetId)
                .Set(s => s.Name, name)
                .Set(s => s.EndDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRunningToRejectedAsync(int id, string reportJson, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.Id == id && (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Running)
                .Set(s => s.StatusId, Rejected)
                .Set(s => s.ReportJson, reportJson)
                .Set(s => s.EndDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRunningToFailedAsync(int id, string error, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUpload.Where(w =>
                    w.Id == id && (w.Deleted == 0 || w.Deleted == null) && w.StatusId == Running)
                .Set(s => s.StatusId, Failed)
                .Set(s => s.ErrorMessage, error)
                .Set(s => s.EndDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }
    }
}