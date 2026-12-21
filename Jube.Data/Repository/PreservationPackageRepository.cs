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
    public class PreservationPackageRepository(DbContext dbContext)
    {
        private const byte Receiving = (byte)PreservationPackageStatus.Receiving;
        private const byte Complete = (byte)PreservationPackageStatus.Complete;
        private const byte Emptied = (byte)PreservationPackageStatus.Emptied;

        public async Task<PreservationPackage> InsertAsync(PreservationPackage model, CancellationToken token = default)
        {
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<PreservationPackage> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationPackage.FirstOrDefaultAsync(
                w => w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<PreservationPackage> GetByGuidAsync(Guid guid, int tenantRegistryId, string createdUser,
            CancellationToken token = default)
        {
            return dbContext.PreservationPackage.FirstOrDefaultAsync(
                w => w.Guid == guid && w.TenantRegistryId == tenantRegistryId && w.CreatedUser == createdUser
                     && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<List<PreservationPackage>> GetHeldByUserAsync(int tenantRegistryId, string createdUser,
            CancellationToken token = default)
        {
            return dbContext.PreservationPackage
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.CreatedUser == createdUser
                                                                   && w.StatusId != Emptied &&
                                                                   (w.Deleted == 0 || w.Deleted == null))
                .OrderByDescending(o => o.Id).ToListAsync(token);
        }

        public Task<int> CountHeldAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.PreservationPackage.CountAsync(
                w => w.TenantRegistryId == tenantRegistryId && w.StatusId != Emptied
                                                            && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<List<int>> GetExpiredIdsAsync(DateTime now, IReadOnlyCollection<int> exceptIds, int take,
            CancellationToken token = default)
        {
            var query = dbContext.PreservationPackage
                .Where(w => (w.StatusId == Receiving || w.StatusId == Complete) && w.ExpiryDate < now
                    && (w.Deleted == 0 || w.Deleted == null));

            if (exceptIds.Count > 0)
            {
                query = query.Where(w => !exceptIds.Contains(w.Id));
            }

            return query.OrderBy(o => o.Id).Take(take).Select(s => s.Id).ToListAsync(token);
        }

        public Task<int> UpdateAppendedAsync(int id, int expectedSequence, int bytes,
            CancellationToken token = default)
        {
            return dbContext.PreservationPackage
                .Where(w => w.Id == id && w.StatusId == Receiving && w.ReceivedChunks == expectedSequence
                            && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.ReceivedChunks, s => s.ReceivedChunks + 1)
                .Set(s => s.ReceivedBytes, s => s.ReceivedBytes + bytes)
                .UpdateAsync(token);
        }

        public Task<int> UpdateReceivingToCompleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationPackage
                .Where(w => w.Id == id && w.StatusId == Receiving && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.StatusId, Complete)
                .Set(s => s.CompletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> UpdateToEmptiedAsync(int id, CancellationToken token = default)
        {
            return dbContext.PreservationPackage
                .Where(w => w.Id == id && w.StatusId != Emptied && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.StatusId, Emptied)
                .UpdateAsync(token);
        }
    }
}