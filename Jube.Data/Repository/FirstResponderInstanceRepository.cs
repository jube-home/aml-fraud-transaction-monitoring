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
    public class FirstResponderInstanceRepository(DbContext dbContext)
    {
        private const short Pending = (short)FirstResponderInstanceStatus.Pending;
        private const short Running = (short)FirstResponderInstanceStatus.Running;
        private const short Failed = (short)FirstResponderInstanceStatus.Failed;
        private const short Cancelled = (short)FirstResponderInstanceStatus.Cancelled;

        public async Task<FirstResponderInstance> InsertAsync(FirstResponderInstance model, string userName,
            CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.StatusId = Pending;
            model.CancelRequested = null;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Deleted = 0;
            model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<FirstResponderInstance> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.FirstOrDefaultAsync(w => w.Guid == guid && w.Deleted == 0, token);
        }

        public Task<FirstResponderInstance> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.FirstOrDefaultAsync(w => w.Id == id && w.Deleted == 0, token);
        }

        public Task<List<FirstResponderInstance>> GetOrderByIdDescAsync(int take, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.Where(w => w.Deleted == 0)
                .OrderByDescending(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<int> CountPendingOrRunningAsync(CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.CountAsync(
                w => w.Deleted == 0 && (w.StatusId == Pending || w.StatusId == Running), token);
        }

        public Task<int> UpdatePendingToRunningAsync(long id, string claimedBy, CancellationToken token = default)
        {
            var now = DateTime.UtcNow;

            return dbContext.FirstResponderInstance.Where(w => w.Id == id && w.StatusId == Pending && w.Deleted == 0)
                .Set(s => s.StatusId, Running).Set(s => s.StartedDate, now).Set(s => s.HeartbeatDate, now)
                .Set(s => s.ClaimedBy, claimedBy).UpdateAsync(token);
        }

        public Task<int> UpdateHeartbeatAsync(long id, double progress, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).Set(s => s.Progress, progress).UpdateAsync(token);
        }

        public Task<int> UpdateHeartbeatOnlyAsync(long id, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateThresholdHashAsync(long id, string thresholdHash, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.ThresholdHash, thresholdHash).UpdateAsync(token);
        }

        public Task<int> UpdateCompletedAsync(long id, FirstResponderInstanceStatus status, int checksEvaluated,
            int alertCount, int noteCount, int newAlertCount, int sourcesFailed, int resultsDropped, string error,
            CancellationToken token = default)
        {
            var state = (short)status;

            return dbContext.FirstResponderInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.StatusId, state).Set(s => s.ChecksEvaluated, checksEvaluated)
                .Set(s => s.AlertCount, alertCount).Set(s => s.NoteCount, noteCount)
                .Set(s => s.NewAlertCount, newAlertCount)
                .Set(s => s.SourcesFailed, sourcesFailed).Set(s => s.ResultsDropped, resultsDropped)
                .Set(s => s.Error, error).Set(s => s.Progress, 1d)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdatePendingToCancelledAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance
                .Where(w => w.Guid == guid && w.StatusId == Pending && w.Deleted == 0)
                .Set(s => s.StatusId, Cancelled).Set(s => s.Progress, 1d)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateRunningCancelRequestedAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance
                .Where(w => w.Guid == guid && w.StatusId == Running && w.Deleted == 0)
                .Set(s => s.CancelRequested, (short?)1).UpdateAsync(token);
        }

        public async Task<bool> IsCancelRequestedAsync(long id, CancellationToken token = default)
        {
            var requested = await dbContext.FirstResponderInstance.Where(w => w.Id == id)
                .Select(s => s.CancelRequested).FirstOrDefaultAsync(token).ConfigureAwait(false);

            return requested == 1;
        }

        public Task<int> UpdateStaleToFailedAsync(DateTime heartbeatBefore, string error,
            CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance
                .Where(w => w.StatusId == Running && w.Deleted == 0
                                                  && (w.HeartbeatDate == null || w.HeartbeatDate < heartbeatBefore))
                .Set(s => s.StatusId, Failed).Set(s => s.Error, error)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> DeleteAsync(Guid guid, string userName, CancellationToken token = default)
        {
            return dbContext.FirstResponderInstance
                .Where(w => w.Guid == guid && w.Deleted == 0 && w.StatusId != Pending && w.StatusId != Running)
                .Set(s => s.Deleted, (short)1).Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName).UpdateAsync(token);
        }
    }
}