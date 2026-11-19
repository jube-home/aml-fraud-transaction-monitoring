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

using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Query.GetProcessCaseScopeQuery;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Models;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessDecisionCollector(
        DbContext dbContext, IProcessEngine engine, IProcessTenantMapper tenantMapper, ILog log)
    {
        public const int BatchSize = 200;
        public static readonly TimeSpan OrphanGrace = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan DeletionSettle = TimeSpan.FromMinutes(10);

        private readonly ProcessDecisionRecorder recorder = new(dbContext, engine, log);

        public async Task<int> SweepOnceAsync(CancellationToken token = default)
        {
            var history = await engine.ListDecisionHistoryAsync(null, null, null, BatchSize, token)
                .ConfigureAwait(false);

            var handled = 0;

            foreach (var evaluation in history)
            {
                token.ThrowIfCancellationRequested();

                if (evaluation.TenantId is null
                    || !tenantMapper.TryToTenantRegistryId(evaluation.TenantId, out var tenant))
                {
                    continue;
                }

                if (await HandleAsync(tenant, evaluation, token).ConfigureAwait(false))
                {
                    handled++;
                }
            }

            return handled;
        }

        private async Task<bool> HandleAsync(int tenant, DecisionEvaluation evaluation, CancellationToken token)
        {
            var repository = new ProcessDecisionLogRepository(dbContext, tenant);
            var existing = await repository.GetByEngineDecisionInstanceIdAsync(evaluation.Id, token)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                if (existing.EngineDeletedDate is not null
                    && existing.EngineDeletedDate.Value.Add(DeletionSettle) > DateTime.UtcNow)
                {
                    return false;
                }

                if (existing.EngineDeleteAttempts >= ProcessDecisionRecorder.MaximumAttempts
                    || (existing.EngineDeleteLastAttemptDate is not null
                        && existing.EngineDeleteLastAttemptDate.Value.Add(
                            ProcessOutboxDrainer.BackOff(existing.EngineDeleteAttempts)) > DateTime.UtcNow))
                {
                    return false;
                }

                return await recorder.DeleteFromEngineAsync(tenant, existing, token).ConfigureAwait(false);
            }

            var attribution = await AttributeAsync(tenant, evaluation, token).ConfigureAwait(false);

            if (attribution is null)
            {
                return await DiscardUnattributedAsync(evaluation, token).ConfigureAwait(false);
            }

            var row = await recorder.RecordAsync(tenant, evaluation, attribution, false, token).ConfigureAwait(false)
                      ?? await repository.GetByEngineDecisionInstanceIdAsync(evaluation.Id, token).ConfigureAwait(false);

            return row is not null && await recorder.DeleteFromEngineAsync(tenant, row, token).ConfigureAwait(false);
        }

        private async Task<ProcessDecisionAttribution?> AttributeAsync(
            int tenant, DecisionEvaluation evaluation, CancellationToken token)
        {
            if (evaluation.ProcessInstanceId is null)
            {
                return null;
            }

            var instance = await new ProcessInstanceRepository(dbContext, tenant)
                .GetByEngineInstanceIdAsync(evaluation.ProcessInstanceId, token).ConfigureAwait(false);

            if (instance is null)
            {
                return null;
            }

            int? caseId = null;
            string? caseKeyValue = null;

            if (int.TryParse(instance.BusinessKey, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
            {
                var found = await new GetProcessCaseScopeQuery(dbContext, tenant, instance.StartedUser).TenantCases()
                    .Where(c => c.Id == parsed).Select(c => c.CaseKeyValue).Take(1).ToListAsync(token)
                    .ConfigureAwait(false);

                if (found.Count > 0)
                {
                    caseId = parsed;
                    caseKeyValue = found[0];
                }
            }

            return new ProcessDecisionAttribution(caseId, caseKeyValue, instance.Id, instance.EngineInstanceId,
                instance.RunAsUser ?? instance.StartedUser);
        }

        private async Task<bool> DiscardUnattributedAsync(DecisionEvaluation evaluation, CancellationToken token)
        {
            if (evaluation.Evaluated is null || DateTimeOffset.UtcNow - evaluation.Evaluated.Value < OrphanGrace)
            {
                return false;
            }

            try
            {
                await engine.DeleteDecisionHistoryAsync(evaluation.Id, token).ConfigureAwait(false);

                log.Warn("ProcessDecisionLog: an engine decision history record that no process instance of Jube " +
                         "owns was deleted without a row, because it could not be tied to a case.");

                return true;
            }
            catch (ProcessEngineException ex)
            {
                log.Warn($"ProcessDecisionLog: an unattributed engine decision history record could not be deleted ({ex.GetType().Name}).");

                return false;
            }
        }
    }
}
