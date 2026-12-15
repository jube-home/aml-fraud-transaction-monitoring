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
    public class ArchiveKeyReindexRepository(DbContext dbContext)
    {
        public Task<ArchiveKeyReindex> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.ArchiveKeyReindex.FirstOrDefaultAsync(w => w.Id == id && w.Deleted == 0, token);
        }

        public Task<ArchiveKeyReindex> GetBySourceAsync(int entityAnalysisModelId, short sourceKindId,
            Guid sourceGuid, CancellationToken token = default)
        {
            return dbContext.ArchiveKeyReindex.FirstOrDefaultAsync(
                w => w.EntityAnalysisModelId == entityAnalysisModelId && w.SourceKindId == sourceKindId
                                                                      && w.SourceGuid == sourceGuid
                                                                      && w.Deleted == 0, token);
        }

        public Task<List<ArchiveKeyReindex>> GetByEntityAnalysisModelIdAsync(int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return dbContext.ArchiveKeyReindex
                .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId && w.Deleted == 0)
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<List<ArchiveKeyReindex>> GetByEntityAnalysisModelIdsAsync(int[] entityAnalysisModelIds,
            CancellationToken token = default)
        {
            return dbContext.ArchiveKeyReindex
                .Where(w => entityAnalysisModelIds.Contains(w.EntityAnalysisModelId) && w.Deleted == 0)
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<List<ArchiveKeyReindex>> GetClaimableAsync(DateTime now, DateTime staleBefore,
            CancellationToken token = default)
        {
            const short pending = (short)ArchiveKeyReindexStatus.Pending;
            const short running = (short)ArchiveKeyReindexStatus.Running;

            return dbContext.ArchiveKeyReindex
                .Where(w => w.Deleted == 0
                            && ((w.StatusId == pending && w.EligibleDate <= now)
                                || (w.StatusId == running
                                    && (w.ClaimedBy == null || w.HeartbeatDate == null
                                                            || w.HeartbeatDate < staleBefore))))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<List<ArchiveKeyReindex>> GetRunningByClaimedByAsync(string claimedBy,
            CancellationToken token = default)
        {
            const short running = (short)ArchiveKeyReindexStatus.Running;

            return dbContext.ArchiveKeyReindex
                .Where(w => w.Deleted == 0 && w.StatusId == running && w.ClaimedBy == claimedBy)
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<int> UpdateToRunningAsync(long id, string claimedBy, DateTime now, bool resume,
            long highWaterMarkId, CancellationToken token = default)
        {
            const short pending = (short)ArchiveKeyReindexStatus.Pending;
            const short running = (short)ArchiveKeyReindexStatus.Running;

            var query = dbContext.ArchiveKeyReindex
                .Where(w => w.Id == id && w.Deleted == 0 && (w.StatusId == pending || w.StatusId == running));

            return resume
                ? query.Set(s => s.StatusId, running)
                    .Set(s => s.ClaimedBy, claimedBy)
                    .Set(s => s.HeartbeatDate, now)
                    .Set(s => s.ErrorCode, (string)null)
                    .UpdateAsync(token)
                : query.Set(s => s.StatusId, running)
                    .Set(s => s.ClaimedBy, claimedBy)
                    .Set(s => s.HeartbeatDate, now)
                    .Set(s => s.StartedDate, now)
                    .Set(s => s.CompletedDate, (DateTime?)null)
                    .Set(s => s.ErrorCode, (string)null)
                    .Set(s => s.RunCount, s => s.RunCount + 1)
                    .Set(s => s.HighWaterMarkId, highWaterMarkId)
                    .Set(s => s.LastArchiveId, 0L)
                    .Set(s => s.Scanned, 0L)
                    .Set(s => s.WithValue, 0L)
                    .Set(s => s.Inserted, 0L)
                    .Set(s => s.Updated, 0L)
                    .Set(s => s.CastFailed, 0L)
                    .Set(s => s.SampleCompared, 0)
                    .Set(s => s.SampleMismatched, 0)
                    .UpdateAsync(token);
        }

        public Task<int> UpdateToFinishedCursorAsync(string claimedBy, DateTime now,
            CancellationToken token = default)
        {
            const short running = (short)ArchiveKeyReindexStatus.Running;

            return dbContext.ArchiveKeyReindex
                .Where(w => w.Deleted == 0 && w.StatusId == running && w.ClaimedBy == claimedBy
                            && w.LastArchiveId < w.HighWaterMarkId)
                .Set(s => s.LastArchiveId, s => s.HighWaterMarkId)
                .Set(s => s.HeartbeatDate, now)
                .UpdateAsync(token);
        }

        public Task<int> UpdateToReleasedAsync(string claimedBy, CancellationToken token = default)
        {
            const short running = (short)ArchiveKeyReindexStatus.Running;

            return dbContext.ArchiveKeyReindex
                .Where(w => w.Deleted == 0 && w.StatusId == running && w.ClaimedBy == claimedBy)
                .Set(s => s.ClaimedBy, (string)null)
                .Set(s => s.HeartbeatDate, (DateTime?)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateToIndexedAsync(long id, string claimedBy, int sampleCompared, int sampleMismatched,
            DateTime now, CancellationToken token = default)
        {
            const short running = (short)ArchiveKeyReindexStatus.Running;

            return dbContext.ArchiveKeyReindex
                .Where(w => w.Id == id && w.Deleted == 0 && w.StatusId == running && w.ClaimedBy == claimedBy)
                .Set(s => s.StatusId, (short)ArchiveKeyReindexStatus.Indexed)
                .Set(s => s.SampleCompared, sampleCompared)
                .Set(s => s.SampleMismatched, sampleMismatched)
                .Set(s => s.CompletedDate, now)
                .Set(s => s.HeartbeatDate, now)
                .Set(s => s.ClaimedBy, (string)null)
                .Set(s => s.ErrorCode, (string)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateToFailedAsync(string claimedBy, string errorCode, DateTime now,
            CancellationToken token = default)
        {
            const short running = (short)ArchiveKeyReindexStatus.Running;

            return dbContext.ArchiveKeyReindex
                .Where(w => w.Deleted == 0 && w.StatusId == running && w.ClaimedBy == claimedBy)
                .Set(s => s.StatusId, (short)ArchiveKeyReindexStatus.Failed)
                .Set(s => s.ErrorCode, errorCode)
                .Set(s => s.HeartbeatDate, now)
                .Set(s => s.ClaimedBy, (string)null)
                .UpdateAsync(token);
        }

        public Task<ArchiveKeyReindex> InsertAsync(ArchiveKeyReindex model, CancellationToken token = default)
        {
            return InsertAndReturnAsync(model, token);
        }

        public Task<int> UpdateGuardedAsync(ArchiveKeyReindex model, short expectedStatusId,
            string expectedClaimedBy, CancellationToken token = default)
        {
            return dbContext.ArchiveKeyReindex
                .Where(w => w.Id == model.Id && w.Deleted == 0 && w.StatusId == expectedStatusId
                            && w.ClaimedBy == expectedClaimedBy)
                .Set(s => s.Key, model.Key)
                .Set(s => s.ProcessingTypeId, model.ProcessingTypeId)
                .Set(s => s.ValueColumnId, model.ValueColumnId)
                .Set(s => s.DataTypeId, model.DataTypeId)
                .Set(s => s.ExtractionId, model.ExtractionId)
                .Set(s => s.JsonPath, model.JsonPath)
                .Set(s => s.StatusId, model.StatusId)
                .Set(s => s.RequestKindId, model.RequestKindId)
                .Set(s => s.RequestedDate, model.RequestedDate)
                .Set(s => s.RequestedUser, model.RequestedUser)
                .Set(s => s.EligibleDate, model.EligibleDate)
                .Set(s => s.StartedDate, model.StartedDate)
                .Set(s => s.CompletedDate, model.CompletedDate)
                .Set(s => s.HeartbeatDate, model.HeartbeatDate)
                .Set(s => s.ClaimedBy, model.ClaimedBy)
                .Set(s => s.ErrorCode, model.ErrorCode)
                .Set(s => s.HighWaterMarkId, model.HighWaterMarkId)
                .Set(s => s.LastArchiveId, model.LastArchiveId)
                .Set(s => s.Scanned, model.Scanned)
                .Set(s => s.WithValue, model.WithValue)
                .Set(s => s.Inserted, model.Inserted)
                .Set(s => s.Updated, model.Updated)
                .Set(s => s.CastFailed, model.CastFailed)
                .Set(s => s.SampleCompared, model.SampleCompared)
                .Set(s => s.SampleMismatched, model.SampleMismatched)
                .UpdateAsync(token);
        }

        public Task<int> UpdateAsync(ArchiveKeyReindex model, CancellationToken token = default)
        {
            return dbContext.UpdateAsync(model, token: token);
        }

        private async Task<ArchiveKeyReindex> InsertAndReturnAsync(ArchiveKeyReindex model, CancellationToken token)
        {
            model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }
    }
}