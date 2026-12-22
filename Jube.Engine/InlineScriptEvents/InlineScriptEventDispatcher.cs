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

namespace Jube.Engine.InlineScriptEvents
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading.Tasks;
    using Attributes.Events;
    using Data.Repository.Models;
    using EntityAnalysisModelInvoke.Context;
    using EntityAnalysisModelInvoke.Context.Extensions;
    using EntityAnalysisModelInvoke.Context.Extensions.ReflectionHelpers;
    using EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
    using Jube.TaskCancellation.TaskHelper;

    public static class InlineScriptEventDispatcher
    {
        extension(Context context)
        {
            public bool HasEvent(InlineScriptEventKind kind, EventPhase phase)
            {
                return InlineScriptHookIndex.Of(context).For(kind, phase) != null;
            }

            public ValueTask<bool> StageBeforeAsync(InvokeStage stage,
                bool skippable = true)
            {
                var hooks = InlineScriptHookIndex.Of(context).For(stage, EventPhase.Before);

                return hooks == null
                    ? new ValueTask<bool>(false)
                    : StageBeforeHooksAsync(context, hooks, stage, skippable);
            }

            public ValueTask StageAfterAsync(InvokeStage stage)
            {
                var hooks = InlineScriptHookIndex.Of(context).For(stage, EventPhase.After);

                return hooks == null
                    ? ValueTask.CompletedTask
                    : new ValueTask(RaiseStageHooksAsync(context, hooks, stage, EventPhase.After).AsTask());
            }

            public async ValueTask RaiseAsync(InlineScriptHook[] hooks,
                InlineScriptEvent inlineScriptEvent, bool extractProperties)
            {
                foreach (var hook in hooks)
                {
                    if (!hook.Matches(inlineScriptEvent))
                    {
                        continue;
                    }

                    var started = Stopwatch.GetTimestamp();
                    var startBytes = AllocationMeter.AllocatedBytes();
                    bool applied;

                    inlineScriptEvent.Save();

                    try
                    {
                        var instance = hook.Script.ActivatorDelegate();

                        applied = await hook.ExecuteAsyncDelegate(instance, context, inlineScriptEvent)
                            .ConfigureAwait(false);

                        if (applied && extractProperties)
                        {
                            ReflectInlineScriptHelper.ExtractProperties(hook.Script, instance, context);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        applied = false;

                        context.Log?.Error(
                            $"Entity Invoke: GUID {context.EntityAnalysisModelInstanceEntryPayload?.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel?.Instance?.Id}: Inline Script {hook.Script.Id} method {hook.MethodName} on {hook.Kind} {hook.Phase} for {inlineScriptEvent.Name} has produced an error as {ex}; the pipeline continues as if it had not run.");
                    }

                    if (!applied)
                    {
                        inlineScriptEvent.Restore();
                    }

                    Record(context, hook, started, startBytes);

                    if (context.EntityAnalysisModelInstanceEntryPayload == null)
                    {
                        continue;
                    }

                    context.TraceLog(
                        $"has run Inline Script {hook.Script.Name} method {hook.MethodName} on {hook.Kind} {hook.Phase} for {inlineScriptEvent.Name} with applied {applied} and cancel {inlineScriptEvent.Cancel}.");
                }
            }
        }

        extension<T>(Context context)
        {
            public ValueTask<InlineScriptEventOutcome<T>> RaiseBeforeAsync(
                InlineScriptEventKind kind, int? id, Guid? guid, string name, T value = default)
            {
                return context.RaiseAsync(kind, EventPhase.Before, id, guid, name, value);
            }

            public ValueTask<InlineScriptEventOutcome<T>> RaiseAfterAsync(
                InlineScriptEventKind kind, int? id, Guid? guid, string name, T value)
            {
                return context.RaiseAsync(kind, EventPhase.After, id, guid, name, value);
            }

            public ValueTask<InlineScriptEventOutcome<T>> RaiseAsync(
                InlineScriptEventKind kind, EventPhase phase, int? id, Guid? guid, string name, T value)
            {
                var hooks = InlineScriptHookIndex.Of(context).For(kind, phase);

                return hooks == null
                    ? new ValueTask<InlineScriptEventOutcome<T>>(new InlineScriptEventOutcome<T>(false, value))
                    : RaiseHooksAsync(context, hooks, kind, phase, id, guid, name, value);
            }
        }

        private static async ValueTask<InlineScriptEventOutcome<T>> RaiseHooksAsync<T>(Context context,
            InlineScriptHook[] hooks, InlineScriptEventKind kind, EventPhase phase, int? id, Guid? guid, string name,
            T value)
        {
            var inlineScriptEvent = new InlineScriptEvent<T>
            {
                Kind = kind,
                Phase = phase,
                Id = id,
                Guid = guid,
                Name = name,
                Reprocessing = IsReprocessing(context),
                Value = value
            };

            await context.RaiseAsync(hooks, inlineScriptEvent, InlineScriptEventCatalogue.Of(kind).ExtractsProperties)
                .ConfigureAwait(false);

            return new InlineScriptEventOutcome<T>(inlineScriptEvent.Cancel, inlineScriptEvent.Value);
        }

        private static async ValueTask<bool> RaiseStageHooksAsync(Context context, InlineScriptHook[] hooks,
            InvokeStage stage, EventPhase phase)
        {
            var inlineScriptEvent = new InlineScriptEvent
            {
                Kind = InlineScriptEventKind.Stage,
                Phase = phase,
                Stage = stage,
                Name = stage.ToString(),
                Reprocessing = IsReprocessing(context)
            };

            await context.RaiseAsync(hooks, inlineScriptEvent, true).ConfigureAwait(false);

            return inlineScriptEvent.Cancel;
        }

        private static async ValueTask<bool> StageBeforeHooksAsync(Context context, InlineScriptHook[] hooks,
            InvokeStage stage, bool skippable)
        {
            var cancel = await RaiseStageHooksAsync(context, hooks, stage, EventPhase.Before).ConfigureAwait(false);

            if (!cancel || skippable)
            {
                return cancel;
            }

            context.Log?.Warn(
                $"Entity Invoke: GUID {context.EntityAnalysisModelInstanceEntryPayload?.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel?.Instance?.Id}: an Inline Script asked to skip stage {stage}, which cannot be skipped, so the stage runs.");

            return false;
        }

        private static bool IsReprocessing(Context context)
        {
            return context.Effects.IsReplay;
        }

        private static void Record(Context context, InlineScriptHook hook, long started, long startBytes)
        {
            var performance = context.EntityAnalysisModelInstanceEntryPayload?.InvokeTaskPerformance;

            if (!context.LogSampled || performance == null)
            {
                return;
            }

            var microseconds = (long)(Stopwatch.GetElapsedTime(started).Ticks / (double)TimeSpan.TicksPerMicrosecond);
            var bytes = Math.Max(AllocationMeter.AllocatedBytes() - startBytes, 0);
            var key = $"{hook.Kind}.{hook.Phase}:{hook.Script.Name}.{hook.MethodName}";

            lock (performance)
            {
                var stages = performance.Stages ??= new InvokeStagePerformance();
                var items = stages.InlineScriptEvents ??= new Dictionary<string, TaskPerformance>();

                if (items.TryGetValue(key, out var existing))
                {
                    existing.ComputeTimeMicroseconds += microseconds;
                    existing.Memory += bytes;
                }
                else
                {
                    items[key] = new TaskPerformance(microseconds, bytes);
                }
            }
        }
    }
}