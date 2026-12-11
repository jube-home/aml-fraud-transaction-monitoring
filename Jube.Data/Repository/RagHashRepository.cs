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
    public class RagHashRepository(DbContext dbContext)
    {
        public async Task<RagHash> InsertAsync(RagHash model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<RagHash> GetLatestAsync(CancellationToken token = default)
        {
            return dbContext.RagHash
                .Where(w => w.Deleted == 0)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<RagHash> GetLatestRunningOrAppliedAsync(CancellationToken token = default)
        {
            const short running = (short)RagCorpusSyncStatus.Running;
            const short applied = (short)RagCorpusSyncStatus.Applied;

            return dbContext.RagHash
                .Where(w => w.Deleted == 0 && (w.StatusId == running || w.StatusId == applied))
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<RagHash> GetLatestAppliedAsync(CancellationToken token = default)
        {
            const short applied = (short)RagCorpusSyncStatus.Applied;

            return dbContext.RagHash
                .Where(w => w.Deleted == 0 && w.StatusId == applied)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<bool> AnyAppliedAsync(string sha256, CancellationToken token = default)
        {
            const short applied = (short)RagCorpusSyncStatus.Applied;

            return dbContext.RagHash
                .AnyAsync(w => w.Deleted == 0 && w.StatusId == applied && w.Sha256 == sha256, token);
        }

        public Task<int> UpdateProgressAsync(RagHash model, DateTime now, CancellationToken token = default)
        {
            const short running = (short)RagCorpusSyncStatus.Running;

            return dbContext.RagHash
                .Where(w => w.Id == model.Id && w.Deleted == 0 && w.StatusId == running)
                .Set(s => s.UpdatedDate, now)
                .Set(s => s.FileCount, model.FileCount)
                .Set(s => s.FilesRead, model.FilesRead)
                .Set(s => s.ChunkCount, model.ChunkCount)
                .Set(s => s.PendingCount, model.PendingCount)
                .Set(s => s.InsertPlannedCount, model.InsertPlannedCount)
                .Set(s => s.UpdatePlannedCount, model.UpdatePlannedCount)
                .Set(s => s.RemovePlannedCount, model.RemovePlannedCount)
                .Set(s => s.InsertedCount, model.InsertedCount)
                .Set(s => s.UpdatedCount, model.UpdatedCount)
                .Set(s => s.RemovedCount, model.RemovedCount)
                .Set(s => s.UnchangedCount, model.UnchangedCount)
                .UpdateAsync(token);
        }

        public Task<int> UpdateToAppliedAsync(RagHash model, DateTime now, CancellationToken token = default)
        {
            const short running = (short)RagCorpusSyncStatus.Running;

            return dbContext.RagHash
                .Where(w => w.Id == model.Id && w.Deleted == 0 && w.StatusId == running)
                .Set(s => s.StatusId, (short)RagCorpusSyncStatus.Applied)
                .Set(s => s.FailureId, (short?)null)
                .Set(s => s.Sha256, model.Sha256)
                .Set(s => s.UpdatedDate, now)
                .Set(s => s.CompletedDate, now)
                .Set(s => s.FileCount, model.FileCount)
                .Set(s => s.FilesRead, model.FilesRead)
                .Set(s => s.ChunkCount, model.ChunkCount)
                .Set(s => s.PendingCount, model.PendingCount)
                .Set(s => s.InsertPlannedCount, model.InsertPlannedCount)
                .Set(s => s.UpdatePlannedCount, model.UpdatePlannedCount)
                .Set(s => s.RemovePlannedCount, model.RemovePlannedCount)
                .Set(s => s.InsertedCount, model.InsertedCount)
                .Set(s => s.UpdatedCount, model.UpdatedCount)
                .Set(s => s.RemovedCount, model.RemovedCount)
                .Set(s => s.UnchangedCount, model.UnchangedCount)
                .UpdateAsync(token);
        }

        public Task<int> UpdateToFailedAsync(RagHash model, RagCorpusSyncFailure failure, DateTime now,
            CancellationToken token = default)
        {
            const short running = (short)RagCorpusSyncStatus.Running;

            return dbContext.RagHash
                .Where(w => w.Id == model.Id && w.Deleted == 0 && w.StatusId == running)
                .Set(s => s.StatusId, (short)RagCorpusSyncStatus.Failed)
                .Set(s => s.FailureId, (short)failure)
                .Set(s => s.UpdatedDate, now)
                .Set(s => s.CompletedDate, now)
                .Set(s => s.FileCount, model.FileCount)
                .Set(s => s.FilesRead, model.FilesRead)
                .Set(s => s.ChunkCount, model.ChunkCount)
                .Set(s => s.PendingCount, model.PendingCount)
                .Set(s => s.InsertPlannedCount, model.InsertPlannedCount)
                .Set(s => s.UpdatePlannedCount, model.UpdatePlannedCount)
                .Set(s => s.RemovePlannedCount, model.RemovePlannedCount)
                .Set(s => s.InsertedCount, model.InsertedCount)
                .Set(s => s.UpdatedCount, model.UpdatedCount)
                .Set(s => s.RemovedCount, model.RemovedCount)
                .Set(s => s.UnchangedCount, model.UnchangedCount)
                .UpdateAsync(token);
        }

        public Task<int> UpdateAbandonedToCancelledAsync(DateTime now, CancellationToken token = default)
        {
            const short running = (short)RagCorpusSyncStatus.Running;

            return dbContext.RagHash
                .Where(w => w.Deleted == 0 && w.StatusId == running)
                .Set(s => s.StatusId, (short)RagCorpusSyncStatus.Failed)
                .Set(s => s.FailureId, (short)RagCorpusSyncFailure.Cancelled)
                .Set(s => s.UpdatedDate, now)
                .UpdateAsync(token);
        }
    }
}
