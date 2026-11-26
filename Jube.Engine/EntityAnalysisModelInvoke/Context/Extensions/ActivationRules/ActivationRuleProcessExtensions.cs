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
using System.Text;
using System.Threading.Tasks;
using Jube.Cache;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.InlineScriptEvents;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules
{
    public static class ActivationRuleProcessExtensions
    {
        public static async Task ActivationRuleProcessesAsync(this Context context,
            List<(EntityAnalysisModelActivationRule Rule, bool Forced)> matched, CacheService cacheService)
        {
            if (matched.Count == 0)
            {
                return;
            }

            try
            {
                if (!string.Equals(context.Environment.AppSettings("EnableProcess"), "True",
                        StringComparison.OrdinalIgnoreCase))
                {
                    context.TraceLog($"has not queued the activation rule processes as process is disabled.");

                    return;
                }

                foreach (var (rule, forced) in matched)
                {
                    var processEvent = await context.RaiseBeforeAsync(InlineScriptEventKind.Process, rule.Id,
                        rule.Guid, rule.Name, BuildProcess(context, rule, forced)).ConfigureAwait(false);

                    if (processEvent.Cancel || processEvent.Value == null)
                    {
                        context.TraceLog($"an Inline Script has vetoed the process of activation rule {rule.Id}.");

                        continue;
                    }

                    if (!await ClaimAsync(context, rule, cacheService).ConfigureAwait(false))
                    {
                        continue;
                    }

                    QueueProcess(context, processEvent.Value);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Log.Error(
                    $"Entity Invoke: GUID {context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel.Instance.Id} error in activation rule process queueing as {ex} .");
            }
        }

        private static async Task<bool> ClaimAsync(Context context, EntityAnalysisModelActivationRule rule,
            CacheService cacheService)
        {
            if (!string.Equals(context.Environment.AppSettings("ActivationRuleIdempotency"), "True",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var claimed = await cacheService
                .CacheActivationNotificationIdempotencyRepository.CheckAndClaimIdempotencyAsync(
                    context.EntityAnalysisModel.Instance.TenantRegistryId,
                    context.EntityAnalysisModel.Instance.Guid,
                    rule.Guid,
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid)
                .ConfigureAwait(false);

            if (!claimed)
            {
                context.TraceLog(
                    $"activation rule guid {rule.Guid} has failed the idempotency check so no process is queued.");
            }

            return claimed;
        }

        private static ActivationProcess BuildProcess(Context context, EntityAnalysisModelActivationRule rule,
            bool forced)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            return new ActivationProcess
            {
                TenantRegistryId = context.EntityAnalysisModel.Instance.TenantRegistryId,
                EntityAnalysisModelId = context.EntityAnalysisModel.Instance.Id,
                EntityAnalysisModelGuid = context.EntityAnalysisModel.Instance.Guid,
                EntityAnalysisModelName = context.EntityAnalysisModel.Instance.Name,
                ActivationRuleId = rule.Id,
                ActivationRuleGuid = rule.Guid,
                ActivationRuleName = rule.Name,
                ProcessDefinitionKey = rule.ProcessDefinitionKey,
                EntityAnalysisModelInstanceEntryGuid = payload.EntityAnalysisModelInstanceEntryGuid,
                ResponseElevation = payload.ResponseElevation?.Value ?? 0,
                Forced = forced,
                ReferenceDate = payload.ReferenceDate
            };
        }

        private static void QueueProcess(Context context, ActivationProcess process)
        {
            if (string.Equals(context.Environment.AppSettings("AMQP"), "True", StringComparison.OrdinalIgnoreCase))
            {
                var jsonString = JsonConvert.SerializeObject(process,
                    context.EntityAnalysisModel.JsonSerializationHelper.DefaultJsonSerializerSettingsSettings);

                var bodyBytes = Encoding.UTF8.GetBytes(jsonString);
                context.EntityAnalysisModel.Services.RabbitMqChannel.BasicPublish("", "jubeProcesses", null,
                    bodyBytes);

                context.TraceLog($"has sent a message to the process dispatcher as {jsonString}.");
            }
            else
            {
                context.EntityAnalysisModel.ConcurrentQueues.PendingProcesses.Enqueue(process);

                context.TraceLog(
                    $"has not sent a message to the internal process dispatcher because AMQP is not enabled.");
            }
        }
    }
}
