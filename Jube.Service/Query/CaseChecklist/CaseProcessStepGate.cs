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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Service.Process;
using Jube.Service.Query.CaseChecklist.Interfaces;
using Jube.Service.Query.CaseChecklist.Models;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Query.CaseChecklist
{
    public sealed class CaseProcessStepGate(DbContext dbContext, int tenantRegistryId, ILog log) : ICaseProcessStepGate
    {
        public const int MaximumTasks = 100;
        public const string UnnamedProcess = "process";

        public async Task<ProcessStepGateResult> EvaluateAsync(int caseId, string? ownEngineInstanceId,
            CancellationToken token = default)
        {
            var engine = ProcessServiceRegistry.Engine;
            var mapper = ProcessServiceRegistry.TenantMapper;

            if (engine is null || mapper is null)
            {
                return ProcessStepGateResult.None;
            }

            var businessKey = caseId.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var running = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                .ListRunningForBusinessKeyAsync(businessKey, token).ConfigureAwait(false);

            if (running.Count == 0)
            {
                return ProcessStepGateResult.None;
            }

            try
            {
                var tasks = await engine.ListOpenTasksAsync(mapper.ToEngineTenantId(tenantRegistryId), businessKey,
                    MaximumTasks, token).ConfigureAwait(false);

                var foreign = tasks.Where(w => ownEngineInstanceId is null
                                               || !string.Equals(w.ProcessInstanceId, ownEngineInstanceId,
                                                   StringComparison.Ordinal))
                    .OrderBy(o => o.Created)
                    .ToList();

                if (foreign.Count == 0)
                {
                    return ProcessStepGateResult.None;
                }

                var keys = running.Values.Distinct(StringComparer.Ordinal).ToList();

                var names = (await dbContext.ProcessDefinition
                        .Where(w => w.TenantRegistryId == tenantRegistryId && keys.Contains(w.DefinitionKey)
                                    && w.Deleted == 0)
                        .Select(s => new { s.DefinitionKey, s.Name })
                        .ToListAsync(token).ConfigureAwait(false))
                    .GroupBy(g => g.DefinitionKey, StringComparer.Ordinal)
                    .ToDictionary(k => k.Key, v => v.First().Name, StringComparer.Ordinal);

                return new ProcessStepGateResult(foreign.Select(task =>
                {
                    var key = running.GetValueOrDefault(task.ProcessInstanceId);
                    var process = key is null ? UnnamedProcess : names.GetValueOrDefault(key, key);

                    return new OpenProcessStep(task.Id, task.Name, process, task.Assignee);
                }).ToList(), false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseProcessStepGate: the engine could not say which steps case {caseId} has open " +
                             $"({ex.GetType().Name}); the move is refused until it can.");
                }

                return new ProcessStepGateResult([], true);
            }
        }
    }
}
