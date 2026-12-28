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
    public class PreservationOperationRepository(DbContext dbContext)
    {
        private const byte Pending = (byte)PreservationOperationStatus.Pending;
        private const byte Running = (byte)PreservationOperationStatus.Running;
        private const byte Failed = (byte)PreservationOperationStatus.Failed;
        private const byte Cancelled = (byte)PreservationOperationStatus.Cancelled;

        public async Task<PreservationOperation> InsertAsync(PreservationOperation model,
            CancellationToken token = default)
        {
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.StatusId = Pending;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<PreservationOperation> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationOperation.FirstOrDefaultAsync(
                w => w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<PreservationOperation> GetByGuidAsync(Guid guid, int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.PreservationOperation.FirstOrDefaultAsync(
                w => w.Guid == guid && w.TenantRegistryId == tenantRegistryId
                                    && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<List<PreservationOperation>> GetRecentByTenantRegistryIdAsync(int tenantRegistryId, int take,
            CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null))
                .OrderByDescending(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<int> CountPendingOrRunningAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.PreservationOperation.CountAsync(
                w => w.TenantRegistryId == tenantRegistryId && (w.StatusId == Pending || w.StatusId == Running)
                                                            && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<bool> ExistsPendingOrRunningForPackageAsync(int preservationPackageId,
            CancellationToken token = default)
        {
            return dbContext.PreservationOperation.AnyAsync(
                w => w.PreservationPackageId == preservationPackageId
                     && (w.StatusId == Pending || w.StatusId == Running)
                     && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<List<int>> GetPackageIdsPendingOrRunningAsync(CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => (w.StatusId == Pending || w.StatusId == Running) && w.PreservationPackageId != null
                                                                             && (w.Deleted == 0 || w.Deleted == null))
                // codeql[cs/dereferenced-value-may-be-null]
                .Select(s => s.PreservationPackageId.Value).ToListAsync(token);
        }

        public Task<bool> IsCancelRequestedAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationOperation.AnyAsync(
                w => w.Id == id && w.CancelRequested == 1 && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<int> UpdatePendingToRunningAsync(int id, string claimedBy, CancellationToken token = default)
        {
            var now = DateTime.UtcNow;

            return dbContext.PreservationOperation
                .Where(w => w.Id == id && w.StatusId == Pending && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.StatusId, Running)
                .Set(s => s.StartDate, now)
                .Set(s => s.HeartbeatDate, now)
                .Set(s => s.ClaimedBy, claimedBy)
                .UpdateAsync(token);
        }

        public Task<int> UpdateHeartbeatAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.Id == id && w.StatusId == Running && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateRunningToPendingAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.Id == id && w.StatusId == Running && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.StatusId, Pending)
                .Set(s => s.StartDate, (DateTime?)null)
                .Set(s => s.HeartbeatDate, (DateTime?)null)
                .Set(s => s.ClaimedBy, (string)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRunningToFinalAsync(PreservationOperation model, CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.Id == model.Id && w.StatusId == Running && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.StatusId, model.StatusId)
                .Set(s => s.ResultJson, model.ResultJson)
                .Set(s => s.ErrorMessage, model.ErrorMessage)
                .Set(s => s.PreservationPackageId, model.PreservationPackageId)
                .Set(s => s.ImportId, model.ImportId)
                .Set(s => s.ExportId, model.ExportId)
                .Set(s => s.ProtectedKey, (string)null)
                .Set(s => s.EndDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> UpdatePendingToCancelledAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.Id == id && w.StatusId == Pending && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.StatusId, Cancelled)
                .Set(s => s.ProtectedKey, (string)null)
                .Set(s => s.EndDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRunningCancelRequestedAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.Id == id && w.StatusId == Running && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.CancelRequested, (byte?)1)
                .UpdateAsync(token);
        }

        public Task<List<PreservationOperation>> GetStaleAsync(DateTime heartbeatBefore,
            CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.StatusId == Running && (w.Deleted == 0 || w.Deleted == null)
                                                  && (w.HeartbeatDate == null || w.HeartbeatDate < heartbeatBefore))
                .ToListAsync(token);
        }

        public Task<int> UpdateStaleToFailedAsync(int id, DateTime heartbeatBefore, string error,
            CancellationToken token = default)
        {
            return dbContext.PreservationOperation
                .Where(w => w.Id == id && w.StatusId == Running && (w.Deleted == 0 || w.Deleted == null)
                            && (w.HeartbeatDate == null || w.HeartbeatDate < heartbeatBefore))
                .Set(s => s.StatusId, Failed)
                .Set(s => s.ErrorMessage, error)
                .Set(s => s.ProtectedKey, (string)null)
                .Set(s => s.EndDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> CountPendingOrRunningByKindAsync(int tenantRegistryId, byte preservationOperationKindId,
            CancellationToken token = default)
        {
            return dbContext.PreservationOperation.CountAsync(
                w => w.TenantRegistryId == tenantRegistryId
                     && w.PreservationOperationKindId == preservationOperationKindId
                     && (w.StatusId == Pending || w.StatusId == Running)
                     && (w.Deleted == 0 || w.Deleted == null), token);
        }
    }
}