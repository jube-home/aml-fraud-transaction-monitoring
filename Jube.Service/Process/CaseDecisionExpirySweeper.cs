/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Repository.CaseDecisionRequest;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Process
{
    public sealed class CaseDecisionExpirySweeper(DbContext dbContext, IProcessEngine? engine, ILog log, ProcessChangeAnnouncer? announcer = null)
    {
        public const string Sweeper = "decision-sweeper";
        public const string Reason = "No decision was made in time.";
        public const string ErrorCode = "expired";
        public const int BatchSize = 200;

        public async Task<int> SweepOnceAsync(CancellationToken token = default)
        {
            var pending = (short)CaseDecisionState.Pending;
            var now = DateTime.UtcNow;

            var due = await dbContext.CaseDecisionRequest
                .Where(w => w.StateId == pending && w.ExpiresDate != null && w.ExpiresDate <= now)
                .OrderBy(o => o.ExpiresDate)
                .Take(BatchSize)
                .ToListAsync(token).ConfigureAwait(false);

            var requests = new CaseDecisionRequestRepository(dbContext, Sweeper);
            var expired = 0;

            foreach (var request in due)
            {
                token.ThrowIfCancellationRequested();

                if (!await requests.TransitionAsync(request.Id, CaseDecisionState.Expired, Sweeper, Reason, ErrorCode,
                        token).ConfigureAwait(false))
                {
                    continue;
                }

                expired++;

                announcer?.AnnounceDecision(request.TenantRegistryId, request.CaseId);

                await CancelAsync(request, token).ConfigureAwait(false);
                announcer?.AnnounceProcess(request.TenantRegistryId, request.CaseId);
                await CaseDecisionNotice.SendAsync(dbContext, request, CaseDecisionState.Expired, Reason, token)
                    .ConfigureAwait(false);
            }

            return expired;
        }

        private async Task CancelAsync(Jube.Data.Poco.CaseDecisionRequest request, CancellationToken token)
        {
            if (engine is null || request.ProcessInstanceId is null)
            {
                return;
            }

            var instanceId = request.ProcessInstanceId.Value;

            var engineInstanceId = await dbContext.ProcessInstance.Where(w => w.Id == instanceId)
                .Select(s => s.EngineInstanceId).FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (string.IsNullOrEmpty(engineInstanceId))
            {
                return;
            }

            try
            {
                await engine.CancelInstanceAsync(engineInstanceId, Reason, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"CaseDecisionExpirySweeper: request {request.Id} is expired, but its process instance " +
                         $"could not be cancelled ({ex.GetType().Name}).");
            }
        }
    }
}
