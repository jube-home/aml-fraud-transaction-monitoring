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

using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.TaskCancellation.TaskHelper;
using Jube.TaskCancellation.TaskHelper.Models;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    public static class GatewayRulesExtensions
    {
        public static async ValueTask<Context> ExecuteGatewayRulesAsync(this Context context)
        {
            context.TraceLog($"is going to invoke Gateway Rules.");

            var stopwatch = Stopwatch.StartNew();
            var items = new Dictionary<string, TaskPerformance>();

            await IterateAndProcessAsync(context, items).ConfigureAwait(false);

            stopwatch.Stop();

            if (!context.LogSampled)
            {
                return context;
            }

            var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                new InvokeStagePerformance();

            stages.Gateway = new StageTiming<TaskPerformance>
            {
                DurationMicroseconds = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
                Items = items
            };

            return context;
        }

        private static async ValueTask IterateAndProcessAsync(Context context,
            Dictionary<string, TaskPerformance> items)
        {
            var gatewaySample = context.Random.NextDouble();

            context.TraceLog($"has created a Gateway Sample of {gatewaySample}.");

            var rulesCount = context.Snapshot.ModelGatewayRules.Count;

            for (var i = 0; i < rulesCount; i++)
            {
                var gatewayRule = context.Snapshot.ModelGatewayRules[i];

                try
                {
                    context.TraceLog(
                        $"is going to invoke Gateway Rule {gatewayRule.EntityAnalysisModelGatewayRuleId} with a gateway sample of {gatewaySample}. The model's Gateway Sample is {gatewayRule.GatewaySample} to be tested against {gatewaySample}.");

                    if (!context.Effects.IsReplay && gatewaySample >= gatewayRule.GatewaySample)
                    {
                        continue;
                    }

                    var before = await context.RaiseBeforeAsync<bool>(InlineScriptEventKind.GatewayRule,
                        gatewayRule.EntityAnalysisModelGatewayRuleId, null, gatewayRule.Name).ConfigureAwait(false);

                    var matched = before.Value;

                    if (!before.Cancel)
                    {
                        if (context.Effects.Allows(ReplayEffect.GatewayCounters))
                        {
                            IncrementEvaluationCounter(gatewayRule);
                        }

                        var timed = TaskHelper.MeasureTimeAndMemoryAllocated(TaskType.Gateway, () =>
                        {
                            matched = gatewayRule.GatewayRuleCompileDelegate(
                                context.EntityAnalysisModelInstanceEntryPayload.Payload,
                                context.Snapshot.EntityAnalysisModelLists,
                                context.EntityAnalysisModelInstanceEntryPayload.Dictionary,
                                context.EntityAnalysisModelInstanceEntryPayload.Svirfd,
                                context.Log);
                        });

                        items[gatewayRule.Name] = new TaskPerformance(timed.ComputeTime, timed.ThreadMemory);
                    }

                    matched = (await context.RaiseAfterAsync(InlineScriptEventKind.GatewayRule,
                            gatewayRule.EntityAnalysisModelGatewayRuleId, null, gatewayRule.Name, matched)
                        .ConfigureAwait(false)).Value;

                    if (!matched)
                    {
                        continue;
                    }

                    context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule = true;

                    context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit =
                        gatewayRule.MaxResponseElevation;

                    if (context.Effects.Allows(ReplayEffect.GatewayCounters))
                    {
                        IncrementGatewayRuleCounters(context, gatewayRule);
                    }

                    context.TraceLog(
                        $"is going to invoke Gateway Rule {gatewayRule.EntityAnalysisModelGatewayRuleId} as it has matched. The max response elevation has been set to {context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit} and Model Invoke Gateway Counter has been set to {context.EntityAnalysisModel.Counters.ModelInvokeGatewayCounter}. The Entity Model Gateway Rule Counter has been set to {gatewayRule.ActivationCounter}.");

                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    context.Log.Error(
                        $"Entity Invoke: GUID {context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel.Instance.Id} has tried to invoke Gateway Rule {gatewayRule.EntityAnalysisModelGatewayRuleId} but it has caused an error as {ex}.");
                }
            }
        }

        private static void IncrementEvaluationCounter(EntityModelGatewayRule gatewayRule)
        {
            Interlocked.Increment(ref gatewayRule.Counters.EvaluationCounter);
        }

        private static void IncrementGatewayRuleCounters(Context context, EntityModelGatewayRule gatewayRule)
        {
            Interlocked.Increment(ref context.EntityAnalysisModel.Counters.ModelInvokeGatewayCounter);
            Interlocked.Increment(ref gatewayRule.Counters.ActivationCounter);
            gatewayRule.ActivationCounterDate = DateTime.UtcNow;
        }
    }
}