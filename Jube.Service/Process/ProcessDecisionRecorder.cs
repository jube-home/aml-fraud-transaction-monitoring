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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Models;
using log4net;
using Newtonsoft.Json;

namespace Jube.Service.Process
{
    public sealed class ProcessDecisionRecorder(DbContext dbContext, IProcessEngine engine, ILog log)
    {
        public const int MaximumAttempts = 8;
        public const int MaximumCaseKeyValueCharacters = 400;
        public const int MaximumTextCharacters = 100;

        public static string InputsJson(IReadOnlyList<DecisionInput> inputs)
        {
            return JsonConvert.SerializeObject(inputs.Select(i => new
                { name = i.ClauseName, type = i.Type, value = i.Value }));
        }

        public static string OutputsJson(IReadOnlyList<DecisionOutput> outputs)
        {
            return JsonConvert.SerializeObject(outputs.Select(o => new
            {
                ruleId = o.RuleId,
                name = o.VariableName,
                type = o.Type,
                value = o.Value
            }));
        }

        public static string MatchedRuleIdsJson(IReadOnlyList<DecisionOutput> outputs)
        {
            return JsonConvert.SerializeObject(outputs.Select(o => o.RuleId)
                .Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.Ordinal));
        }

        public Task<ProcessDecisionLog?> RecordAsync(
            int tenantRegistryId, DecisionEvaluation evaluation, ProcessDecisionAttribution attribution,
            bool engineHistoryGone, CancellationToken token = default)
        {
            var now = DateTime.UtcNow;

            return new ProcessDecisionLogRepository(dbContext, tenantRegistryId).TryInsertAsync(
                new ProcessDecisionLog
                {
                    CaseId = attribution.CaseId,
                    CaseKeyValue = Truncate(attribution.CaseKeyValue, MaximumCaseKeyValueCharacters),
                    ProcessInstanceId = attribution.ProcessInstanceId,
                    EngineInstanceId = Truncate(attribution.EngineInstanceId, 64),
                    StepKey = Truncate(evaluation.ActivityId, MaximumTextCharacters),
                    DecisionKey = Truncate(evaluation.DecisionKey, MaximumTextCharacters)!,
                    DefinitionVersion = evaluation.DefinitionVersion,
                    InputsJson = InputsJson(evaluation.Inputs),
                    OutputsJson = OutputsJson(evaluation.Outputs),
                    MatchedRuleIdsJson = MatchedRuleIdsJson(evaluation.Outputs),
                    EvaluatedUser = Truncate(attribution.RunAsUser ?? evaluation.UserId, 255),
                    EvaluatedDate = evaluation.Evaluated?.UtcDateTime ?? now,
                    EngineDecisionInstanceId = string.IsNullOrEmpty(evaluation.Id) ? null : Truncate(evaluation.Id, 64),
                    EngineDeletedDate = engineHistoryGone ? now : null
                }, token);
        }

        public async Task<bool> DeleteFromEngineAsync(
            int tenantRegistryId, ProcessDecisionLog row, CancellationToken token = default)
        {
            var repository = new ProcessDecisionLogRepository(dbContext, tenantRegistryId);

            try
            {
                await engine.DeleteDecisionHistoryAsync(row.EngineDecisionInstanceId!, token).ConfigureAwait(false);
                await repository.MarkEngineDeletedAsync(row.Id, token).ConfigureAwait(false);

                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var attempts = row.EngineDeleteAttempts + 1;
                var reason = ex is ProcessEngineException ? ex.GetType().Name : "Unexpected";

                await repository.RecordEngineDeleteFailureAsync(row.Id, attempts, Truncate(reason, 64)!,
                        CancellationToken.None)
                    .ConfigureAwait(false);

                if (attempts >= MaximumAttempts)
                {
                    log.Error($"ProcessDecisionLog: the engine history of decision log row {row.Id} could not be " +
                              $"deleted after {attempts} attempts ({reason}); it still holds case values and needs " +
                              "an operator.");
                }
                else
                {
                    log.Warn($"ProcessDecisionLog: the engine history of decision log row {row.Id} could not be " +
                             $"deleted (attempt {attempts}, {reason}).");
                }

                return false;
            }
        }

        private static string? Truncate(string? value, int length)
        {
            return value is null || value.Length <= length ? value : value[..length];
        }
    }
}