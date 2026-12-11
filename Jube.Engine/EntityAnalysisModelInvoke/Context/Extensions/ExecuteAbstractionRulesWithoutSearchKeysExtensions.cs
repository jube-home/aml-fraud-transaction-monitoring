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
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ReflectionHelpers;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.InlineScriptEvents;
using Jube.TaskCancellation.TaskHelper;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    public static class ExecuteAbstractionRulesWithoutSearchKeysExtensions
    {
        public static async ValueTask<Context> ExecuteAbstractionRulesWithoutSearchKeysAsync(this Context context)
        {
            var stopwatch = Stopwatch.StartNew();
            var items = new Dictionary<string, TaskPerformance>();
            var cursor = new AbstractionCursor();

            foreach (var evaluateAbstractionRule in
                     from evaluateAbstractionRuleLinq in context.Snapshot.ModelAbstractionRules
                     where !evaluateAbstractionRuleLinq.Search
                     select evaluateAbstractionRuleLinq)
            {
                context.TraceLog(
                    $"abstraction rule {evaluateAbstractionRule.Id} is being processed as a basic rule.");

                var itemStopwatch = Stopwatch.StartNew();
                var startBytes = AllocationMeter.AllocatedBytes();

                try
                {
                    var before = await context.RaiseBeforeAsync<double>(InlineScriptEventKind.AbstractionRule,
                        evaluateAbstractionRule.Id, null, evaluateAbstractionRule.Name).ConfigureAwait(false);

                    double abstractionValue;

                    if (before.Cancel)
                    {
                        abstractionValue = before.Value;
                    }
                    else if (ReflectRuleHelper.Execute(evaluateAbstractionRule, context.Snapshot,
                                 context.EntityAnalysisModelInstanceEntryPayload.Payload,
                                 context.EntityAnalysisModelInstanceEntryPayload.Dictionary,
                                 context.EntityAnalysisModelInstanceEntryPayload.Svirfd, cursor, context.Log))
                    {
                        abstractionValue = 1;

                        context.TraceLog(
                            $"abstraction rule {evaluateAbstractionRule.Id} has returned true and set abstraction value to {abstractionValue}.");
                    }
                    else
                    {
                        abstractionValue = 0;

                        context.TraceLog(
                            $"abstraction rule {evaluateAbstractionRule.Id} has returned false and set abstraction value to {abstractionValue}.");
                    }

                    abstractionValue = (await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule,
                            evaluateAbstractionRule.Id, null, evaluateAbstractionRule.Name, abstractionValue)
                        .ConfigureAwait(false)).Value;

                    context.EntityAnalysisModelInstanceEntryPayload.Abstraction.Add(evaluateAbstractionRule.Name,
                        abstractionValue);

                    context.TraceLog(
                        $"is a basic abstraction rule {evaluateAbstractionRule.Id} added value {abstractionValue} to processing.");

                    if (evaluateAbstractionRule.ReportTable)
                    {
                        context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                        {
                            ProcessingTypeId = (byte)ArchiveKeyProcessingType.AbstractionRule,
                            Key = evaluateAbstractionRule.Name,
                            KeyValueFloat = abstractionValue,
                            EntityAnalysisModelInstanceEntryGuid =
                                context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid
                        });

                        context.TraceLog(
                            $"is a basic abstraction rule {evaluateAbstractionRule.Id} added value {abstractionValue} to report payload with a column name of {evaluateAbstractionRule.Name}.");
                    }

                    context.TraceLog($"finished basic abstraction rule {evaluateAbstractionRule.Id}.");
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    context.Log.Error(
                        $"Entity Invoke: GUID {context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel.Instance.Id} abstraction rule {evaluateAbstractionRule.Id} has produced an error as {ex}.");
                }
                finally
                {
                    itemStopwatch.Stop();
                    var allocated = AllocationMeter.AllocatedBytes() - startBytes;

                    items[evaluateAbstractionRule.Name] = new TaskPerformance(
                        (long)(itemStopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
                        Math.Max(allocated, 0));
                }
            }

            stopwatch.Stop();

            if (context.LogSampled)
            {
                var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                    new InvokeStagePerformance();

                stages.AbstractionRulesWithoutSearchKeys = new StageTiming<TaskPerformance>
                {
                    DurationMicroseconds = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
                    Items = items
                };
            }

            context.TraceLog($"Abstraction has concluded.");

            return context;
        }
    }
}