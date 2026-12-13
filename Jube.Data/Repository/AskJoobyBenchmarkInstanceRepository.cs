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
    public class AskJoobyBenchmarkInstanceRepository(DbContext dbContext)
    {
        private const short Pending = (short)AskJoobyBenchmarkStatus.Pending;
        private const short Running = (short)AskJoobyBenchmarkStatus.Running;
        private const short Failed = (short)AskJoobyBenchmarkStatus.Failed;
        private const short Cancelled = (short)AskJoobyBenchmarkStatus.Cancelled;

        public async Task<AskJoobyBenchmarkInstance> InsertAsync(AskJoobyBenchmarkInstance model, string userName,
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

        public Task<AskJoobyBenchmarkInstance> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.FirstOrDefaultAsync(w => w.Guid == guid && w.Deleted == 0,
                token);
        }

        public Task<AskJoobyBenchmarkInstance> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.FirstOrDefaultAsync(w => w.Id == id && w.Deleted == 0, token);
        }

        public Task<List<AskJoobyBenchmarkInstance>> GetOrderByIdDescAsync(int take, int? profileId = null,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance
                .Where(w => w.Deleted == 0 && (profileId == null || w.AskJoobyModelProfileId == profileId))
                .OrderByDescending(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<int> CountPendingAsync(CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.CountAsync(w => w.Deleted == 0 && w.StatusId == Pending, token);
        }

        public Task<int> CountPendingOrRunningAsync(CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.CountAsync(
                w => w.Deleted == 0 && (w.StatusId == Pending || w.StatusId == Running), token);
        }

        public Task<bool> ExistsPendingOrRunningForProfileAsync(int profileId, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.AnyAsync(
                w => w.Deleted == 0 && w.AskJoobyModelProfileId == profileId &&
                     (w.StatusId == Pending || w.StatusId == Running), token);
        }

        public Task<AskJoobyBenchmarkInstance> GetLatestSucceededForProfileAsync(int profileId,
            AskJoobyBenchmarkKind kind,
            CancellationToken token = default)
        {
            var kindId = (short)kind;
            const short succeeded = (short)AskJoobyBenchmarkStatus.Succeeded;

            return dbContext.AskJoobyBenchmarkInstance
                .Where(w => w.Deleted == 0 && w.AskJoobyModelProfileId == profileId && w.KindId == kindId &&
                            w.StatusId == succeeded)
                .OrderByDescending(o => o.Id).FirstOrDefaultAsync(token);
        }

        public Task<int> UpdatePendingToRunningAsync(long id, string claimedBy, CancellationToken token = default)
        {
            var now = DateTime.UtcNow;

            return dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id && w.StatusId == Pending && w.Deleted == 0)
                .Set(s => s.StatusId, Running).Set(s => s.StartedDate, now).Set(s => s.HeartbeatDate, now)
                .Set(s => s.ClaimedBy, claimedBy).UpdateAsync(token);
        }

        public Task<int> UpdateHeartbeatAsync(long id, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateStartedAsync(long id, int asksTotal, int probesTotal, string corpusHash, string ragBuild,
            string settingsStamp, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.AsksTotal, asksTotal).Set(s => s.ProbesTotal, probesTotal)
                .Set(s => s.CorpusHash, corpusHash).Set(s => s.RagBuild, ragBuild)
                .Set(s => s.SettingsStamp, settingsStamp).UpdateAsync(token);
        }

        public Task<int> UpdateProgressAsync(long id, double progress, int asksDone, int asksPassed, int asksErrored,
            int probesPassed, int probesWarned, int probesFailed, long inputTokens, long outputTokens,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.HeartbeatDate, DateTime.UtcNow).Set(s => s.Progress, progress)
                .Set(s => s.AsksDone, asksDone).Set(s => s.AsksPassed, asksPassed)
                .Set(s => s.AsksErrored, asksErrored).Set(s => s.ProbesPassed, probesPassed)
                .Set(s => s.ProbesWarned, probesWarned).Set(s => s.ProbesFailed, probesFailed)
                .Set(s => s.InputTokens, inputTokens).Set(s => s.OutputTokens, outputTokens)
                .UpdateAsync(token);
        }

        public Task<int> UpdateCompletedAsync(long id, AskJoobyBenchmarkStatus status,
            AskJoobyBenchmarkStopCause stopCause, AskJoobyBenchmarkError? errorCode, CancellationToken token = default)
        {
            var state = (short)status;
            var cause = (short)stopCause;
            short? error = errorCode is null ? null : (short)errorCode.Value;

            return dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id && w.StatusId == Running)
                .Set(s => s.StatusId, state).Set(s => s.StopCauseId, cause).Set(s => s.ErrorCodeId, error)
                .Set(s => s.Progress, 1d).Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdatePendingToCancelledAsync(Guid guid, CancellationToken token = default)
        {
            const short cause = (short)AskJoobyBenchmarkStopCause.Cancelled;

            return dbContext.AskJoobyBenchmarkInstance
                .Where(w => w.Guid == guid && w.StatusId == Pending && w.Deleted == 0)
                .Set(s => s.StatusId, Cancelled).Set(s => s.StopCauseId, cause)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> UpdateRunningCancelRequestedAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance
                .Where(w => w.Guid == guid && w.StatusId == Running && w.Deleted == 0)
                .Set(s => s.CancelRequested, (short?)1).UpdateAsync(token);
        }

        public async Task<bool> IsCancelRequestedAsync(long id, CancellationToken token = default)
        {
            var requested = await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                .Select(s => s.CancelRequested).FirstOrDefaultAsync(token).ConfigureAwait(false);

            return requested == 1;
        }

        public Task<int> UpdateRunningToPendingAsync(long id, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id && w.StatusId == Running && w.Deleted == 0)
                .Set(s => s.StatusId, Pending).Set(s => s.StartedDate, (DateTime?)null)
                .Set(s => s.HeartbeatDate, (DateTime?)null).Set(s => s.ClaimedBy, (string)null).UpdateAsync(token);
        }

        public Task<int> UpdateStaleToFailedAsync(DateTime heartbeatBefore, CancellationToken token = default)
        {
            const short cause = (short)AskJoobyBenchmarkStopCause.Stale;
            const short error = (short)AskJoobyBenchmarkError.Stale;

            return dbContext.AskJoobyBenchmarkInstance
                .Where(w => w.StatusId == Running && w.Deleted == 0 &&
                            (w.HeartbeatDate == null || w.HeartbeatDate < heartbeatBefore))
                .Set(s => s.StatusId, Failed).Set(s => s.StopCauseId, cause).Set(s => s.ErrorCodeId, error)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<int> DeleteAsync(Guid guid, string userName, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkInstance
                .Where(w => w.Guid == guid && w.Deleted == 0 && w.StatusId != Pending && w.StatusId != Running)
                .Set(s => s.Deleted, (short)1).Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName).UpdateAsync(token);
        }
    }
}