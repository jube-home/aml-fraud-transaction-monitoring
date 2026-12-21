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
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Models;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessDecisionEvaluator(
        DbContext dbContext,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        ILog log)
    {
        public static readonly TimeSpan Skew = TimeSpan.FromSeconds(5);

        private readonly ProcessDecisionRecorder recorder = new(dbContext, engine, log);

        public async Task<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>> EvaluateAsync(
            int tenantRegistryId, string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
            int? caseId, string? caseKeyValue, string? evaluatedUser, CancellationToken token = default)
        {
            var engineTenant = tenantMapper.ToEngineTenantId(tenantRegistryId);
            var started = DateTimeOffset.UtcNow - Skew;

            var result = await engine.EvaluateDecisionAsync(engineTenant, decisionKey, variables, token)
                .ConfigureAwait(false);

            var repository = new ProcessDecisionLogRepository(dbContext, tenantRegistryId);
            var history = await engine.ListDecisionHistoryAsync(engineTenant, decisionKey, started, 50, token)
                .ConfigureAwait(false);

            DecisionEvaluation? claimed = null;

            foreach (var candidate in history.Where(w => w.ProcessInstanceId is null))
            {
                if (await repository.GetByEngineDecisionInstanceIdAsync(candidate.Id, token)
                        .ConfigureAwait(false) is not null)
                {
                    continue;
                }

                claimed = candidate;

                break;
            }

            var attribution = new ProcessDecisionAttribution(caseId, caseKeyValue, null, null, evaluatedUser);

            if (claimed is null)
            {
                await recorder.RecordAsync(tenantRegistryId, Synthesised(decisionKey, variables, result), attribution,
                    true, token).ConfigureAwait(false);

                return result;
            }

            var row = await recorder.RecordAsync(tenantRegistryId, claimed, attribution, false, token)
                .ConfigureAwait(false);

            if (row is not null)
            {
                await recorder.DeleteFromEngineAsync(tenantRegistryId, row, token).ConfigureAwait(false);
            }

            return result;
        }

        private static DecisionEvaluation Synthesised(
            string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
            IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>> result)
        {
            return new DecisionEvaluation(string.Empty, decisionKey, 0, null, null, null, DateTimeOffset.UtcNow, null,
                [.. variables.Select(v => new DecisionInput(v.Key, v.Value.Type.ToString(), v.Value.Raw))],
                [
                    .. result.SelectMany((row, index) => row.Select(v => new DecisionOutput(
                        $"row{index + 1}", v.Key, v.Value.Type.ToString(), v.Value.Raw)))
                ]);
        }
    }
}