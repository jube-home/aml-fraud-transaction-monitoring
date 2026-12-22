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
using System.Linq;
using System.Threading.Tasks;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.HttpAdaptations;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.InlineScriptEvents;
using Jube.HttpAdaptationProtocol;
using Jube.TaskCancellation.TaskHelper;
using Jube.TaskCancellation.TaskHelper.Models;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    public static class HttpAdaptationsExtensions
    {
        public static async Task<Context> ExecuteHttpAdaptationsAsync(this Context context)
        {
            if (!context.Effects.Allows(ReplayEffect.HttpAdaptationCall))
            {
                CarryArchivedHttpAdaptations(context);

                return context;
            }

            context.TraceLog($"will begin processing adaptations.");

            var stopwatch = Stopwatch.StartNew();
            var items = new Dictionary<string, TaskPerformance>();

            await IterateAndProcessAsync(context, items).ConfigureAwait(false);

            stopwatch.Stop();

            if (context.LogSampled)
            {
                var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                    new InvokeStagePerformance();

                stages.HttpAdaptation = new StageTiming<TaskPerformance>
                {
                    DurationMicroseconds = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
                    Items = items
                };
            }

            context.TraceLog($"adaptations have concluded.");

            return context;
        }

        private static void CarryArchivedHttpAdaptations(Context context)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            var archived = payload.ArchivedTransaction;

            if (archived == null)
            {
                context.TraceLog(
                    $"is reprocessing without an archived transaction, so there is no HTTP Adaptation value to carry over.");

                return;
            }

            foreach (var (name, adaptation) in archived.HttpAdaptation)
            {
                payload.HttpAdaptation[name] = adaptation;
            }

            foreach (var modelAdaptation in context.Snapshot.EntityAnalysisModelAdaptations
                         .Where(modelAdaptation => archived.HttpAdaptation.ContainsKey(modelAdaptation.Name)))
            {
                context.ArchiveHttpAdaptation(modelAdaptation);
            }

            context.TraceLog(
                $"is reprocessing, so no HTTP Adaptation is called and {archived.HttpAdaptation.Count} archived HTTP Adaptation values are carried over unchanged.");
        }

        private static async Task IterateAndProcessAsync(Context context, Dictionary<string, TaskPerformance> items)
        {
            foreach (var modelAdaptation in context.Snapshot.EntityAnalysisModelAdaptations)
            {
                try
                {
                    context.TraceLog(
                        $"is evaluating {modelAdaptation.Id} and is about to serialise the Entity Analysis Model Instance Entry Payload for the HTTP Adaptation POST.");

                    var timed = await TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(TaskType.HttpAdaptation,
                        async () =>
                        {
                            var before = await context.RaiseBeforeAsync<Adaptation>(
                                    InlineScriptEventKind.HttpAdaptation, modelAdaptation.Id, null,
                                    modelAdaptation.Name)
                                .ConfigureAwait(false);

                            var adaptation = before.Cancel
                                ? before.Value
                                : await context.RecallHttpEndpointAsync(modelAdaptation,
                                    context.EntityAnalysisModel.JsonSerializationHelper
                                        .DefaultJsonSerializerSettingsSettings).ConfigureAwait(false);

                            adaptation = (await context.RaiseAfterAsync(InlineScriptEventKind.HttpAdaptation,
                                    modelAdaptation.Id, null, modelAdaptation.Name, adaptation)
                                .ConfigureAwait(false)).Value;

                            if (adaptation == null)
                            {
                                return;
                            }

                            context.EntityAnalysisModelInstanceEntryPayload.HttpAdaptation[modelAdaptation.Name] =
                                adaptation;

                            if (adaptation.IsSuppressed)
                            {
                                context.TraceLog(
                                    $"is evaluating {modelAdaptation.Id} and the HTTP Adaptation response for {modelAdaptation.Name} is suppressed (Error: {adaptation.Error ?? "none"}); value will read as null to any rule evaluating it.");
                            }

                            context.ArchiveHttpAdaptation(modelAdaptation);
                        }).ConfigureAwait(false);

                    items[modelAdaptation.Name] = new TaskPerformance(timed.ComputeTime, timed.ThreadMemory);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    context.TraceLog($"is evaluating {modelAdaptation.Id} and produced an error {ex}.");
                }
            }
        }
    }
}