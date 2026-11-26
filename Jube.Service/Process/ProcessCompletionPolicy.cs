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
using Jube.Data.Repository.Models;
using Jube.Service.Exceptions.Repository.Case;
using log4net;
using Jube.Data.Query.GetRunningProcessInstancePoliciesByBusinessKeyQuery;

namespace Jube.Service.Process
{
    public sealed class ProcessCompletionPolicy(DbContext dbContext, int tenantRegistryId, ILog log)
    {
        public const short BlocksClosing = 1;
        public const short BlocksLeavingStatus = 2;
        public const short Running = 1;
        public const short Completed = 2;
        public const short Terminated = 3;
        public const short Cancelled = 4;
        public const int MaximumInstancesListed = 50;

        public async Task EnsureAllowedAsync(
            int caseId, Guid currentStatusGuid, bool closing, bool leavingStatus, CancellationToken token = default)
        {
            if (!closing && !leavingStatus)
            {
                return;
            }

            var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);

            var blocking = (await new GetRunningProcessInstancePoliciesByBusinessKeyQuery(dbContext, tenantRegistryId).ExecuteAsync(caseId.ToString(), token).ConfigureAwait(false))
                .Where(r => (closing && r.Policy == BlocksClosing)
                            || (leavingStatus && r.Policy == BlocksLeavingStatus && r.StatusGuid == currentStatusGuid))
                .ToList();

            if (blocking.Count == 0)
            {
                return;
            }

            var still = new List<RunningInstancePolicy>();

            foreach (var candidate in blocking)
            {
                if (await StillRunningAsync(instances, candidate, token).ConfigureAwait(false))
                {
                    still.Add(candidate);
                }
            }

            if (still.Count == 0)
            {
                return;
            }

            var names = still.Select(s => s.DefinitionKey).Distinct(StringComparer.Ordinal).ToList();
            var action = closing ? "close" : "leave";

            throw new ProcessBlocksActionException(
                closing
                    ? $"This case cannot be closed while a process it started is still running: {string.Join(", ", names)}. " +
                      "Let the process finish, or ask an administrator of process incidents to cancel it."
                    : $"This case cannot leave its status while a process it started there is still running: {string.Join(", ", names)}. " +
                      "Let the process finish, or ask an administrator of process incidents to cancel it.",
                names, action);
        }

        private async Task<bool> StillRunningAsync(
            ProcessInstanceRepository instances, RunningInstancePolicy candidate, CancellationToken token)
        {
            var engine = ProcessServiceRegistry.Engine;
            var mapper = ProcessServiceRegistry.TenantMapper;

            if (engine is null || mapper is null)
            {
                return true;
            }

            try
            {
                var listed = await engine.FindInstancesAsync(mapper.ToEngineTenantId(tenantRegistryId),
                    candidate.BusinessKey, candidate.DefinitionKey, MaximumInstancesListed, token)
                    .ConfigureAwait(false);

                var found = listed.FirstOrDefault(f => f.Id == candidate.EngineInstanceId);

                if (found is not null && found.State is "ACTIVE" or "SUSPENDED")
                {
                    return true;
                }

                if (found is null && listed.Count >= MaximumInstancesListed)
                {
                    return true;
                }

                await instances.MarkEndedAsync(candidate.InstanceId,
                    found?.State == "COMPLETED" ? Completed : Terminated, null, null, token).ConfigureAwait(false);

                return false;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessCompletionPolicy: the engine could not say whether instance " +
                             $"{candidate.InstanceId} has finished ({ex.GetType().Name}); it still holds the case.");
                }

                return true;
            }
        }
    }
}
