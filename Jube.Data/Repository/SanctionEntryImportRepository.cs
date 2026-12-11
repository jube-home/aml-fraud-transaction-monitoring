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
    using Dto.Options;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class SanctionEntryImportRepository(DbContext dbContext)
    {
        private const short Pending = (short)SanctionEntryImportStatus.Pending;
        private const short Running = (short)SanctionEntryImportStatus.Running;
        private const short Failed = (short)SanctionEntryImportStatus.Failed;

        public async Task<IEnumerable<SanctionEntryImport>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.SanctionEntryImport.ToListAsync(token).ConfigureAwait(false);
        }

        public Task<SanctionEntryImport> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.SanctionEntryImport.Where(w => w.Id == id).FirstOrDefaultAsync(token);
        }

        public async Task<IEnumerable<SanctionEntryImport>> GetBySanctionEntrySourceIdAsync(
            int sanctionEntrySourceId, CancellationToken token = default)
        {
            return await dbContext.SanctionEntryImport
                .Where(w => w.SanctionEntrySourceId == sanctionEntrySourceId)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<SanctionEntryImport> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.SanctionEntryImport.Where(w => w.Guid == guid).FirstOrDefaultAsync(token);
        }

        public Task<List<SanctionEntryImport>> GetOrderByIdDescAsync(int? sanctionEntrySourceId, int take,
            CancellationToken token = default)
        {
            return dbContext.SanctionEntryImport
                .Where(w => sanctionEntrySourceId == null || w.SanctionEntrySourceId == sanctionEntrySourceId)
                .OrderByDescending(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<int> CountUploadsPendingOrRunningAsync(int sanctionEntrySourceId,
            CancellationToken token = default)
        {
            return dbContext.SanctionEntryImport.CountAsync(w => w.SanctionEntrySourceId == sanctionEntrySourceId
                                                                 && (w.StatusId == Pending
                                                                     || (w.StatusId == Running && w.ClaimedBy != null)),
                token);
        }

        public Task<int> UpdateHeartbeatAsync(int id, CancellationToken token = default)
        {
            return dbContext.SanctionEntryImport.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateStaleToFailedAsync(DateTime heartbeatBefore, string error,
            CancellationToken token = default)
        {
            return dbContext.SanctionEntryImport
                .Where(w => w.StatusId == Running && w.ClaimedBy != null
                                                  && (w.HeartbeatDate == null || w.HeartbeatDate < heartbeatBefore))
                .Set(s => s.StatusId, Failed).Set(s => s.Successful, (byte?)0).Set(s => s.ErrorMessage, error)
                .Set(s => s.EndDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public async Task<string> GetChangeMarkerAsync(CancellationToken token = default)
        {
            var successful = dbContext.SanctionEntryImport.Where(w => w.Successful == 1);
            var count = await successful.CountAsync(token).ConfigureAwait(false);
            var maxId = await successful.Select(s => (int?)s.Id).MaxAsync(token).ConfigureAwait(false);
            var maxEnd = await successful.Select(s => s.EndDate).MaxAsync(token).ConfigureAwait(false);

            return $"{count}|{maxId}|{maxEnd:O}";
        }

        public async Task<SanctionEntryImport> InsertAsync(SanctionEntryImport model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task UpdateAsync(SanctionEntryImport model, CancellationToken token = default)
        {
            return dbContext.UpdateAsync(model, token: token);
        }
    }
}