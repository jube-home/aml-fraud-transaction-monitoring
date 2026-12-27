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
    using System.Linq;
    using System.Runtime.CompilerServices;
    using Attributes.Events;
    using Data.Repository.Models;
    using EntityAnalysisModelInvoke.Context;
    using EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;

    public sealed class InlineScriptHookIndex
    {
        private static readonly ConditionalWeakTable<List<EntityAnalysisModelInlineScript>, InlineScriptHookIndex>
            cache = new();

        private static readonly int kindSlots = (Enum.GetValues<InlineScriptEventKind>().Cast<int>().Max() + 1) * 2;
        private static readonly int stageSlots = (Enum.GetValues<InvokeStage>().Cast<int>().Max() + 1) * 2;
        public static readonly InlineScriptHookIndex Empty = new([]);
        private readonly InlineScriptHook[][] byKind = new InlineScriptHook[kindSlots][];
        private readonly InlineScriptHook[][] byStage = new InlineScriptHook[stageSlots][];
        private readonly int scriptCount;
        private readonly int hookCount;

        private InlineScriptHookIndex(List<EntityAnalysisModelInlineScript> scripts)
        {
            scriptCount = scripts.Count;
            hookCount = scripts.Sum(s => s.Hooks.Count);

            var ordered = scripts.SelectMany(s => s.Hooks).OrderBy(h => h.Priority).ToList();

            foreach (var group in ordered.Where(h => h.Kind != InlineScriptEventKind.Stage)
                         .GroupBy(h => Slot((int)h.Kind, h.Phase)))
            {
                byKind[group.Key] = [.. group];
            }

            foreach (var group in ordered.Where(h => h.Kind == InlineScriptEventKind.Stage && h.Stage.HasValue)
                         .GroupBy(h => Slot((int)h.Stage.GetValueOrDefault(), h.Phase)))
            {
                byStage[group.Key] = [.. group];
            }
        }

        public bool Any => hookCount > 0;

        public static InlineScriptHookIndex Of(Context context)
        {
            var index = context.hookIndex;

            if (index != null)
            {
                return index;
            }

            index = Resolve(context);
            context.hookIndex = index;

            return index;
        }

        public InlineScriptHook[] For(InlineScriptEventKind kind, EventPhase phase)
        {
            return byKind[Slot((int)kind, phase)];
        }

        public InlineScriptHook[] For(InvokeStage stage, EventPhase phase)
        {
            return byStage[Slot((int)stage, phase)];
        }

        private static InlineScriptHookIndex Resolve(Context context)
        {
            var scripts = context.Snapshot?.EntityAnalysisModelInlineScripts;

            if (scripts == null || scripts.Count == 0 || !Enabled(context))
            {
                return Empty;
            }

            if (cache.TryGetValue(scripts, out var cached) && cached.IsCurrent(scripts))
            {
                return cached;
            }

            var built = new InlineScriptHookIndex(scripts);
            cache.AddOrUpdate(scripts, built);

            return built;
        }

        private static bool Enabled(Context context)
        {
            var setting = context.Environment?.AppSettings("EnableInlineScriptEvents");

            return setting == null || !setting.Equals("False", StringComparison.OrdinalIgnoreCase);
        }

        private static int Slot(int ordinal, EventPhase phase)
        {
            return ordinal * 2 + (phase == EventPhase.Before ? 0 : 1);
        }

        private bool IsCurrent(List<EntityAnalysisModelInlineScript> scripts)
        {
            return scriptCount == scripts.Count && hookCount == scripts.Sum(s => s.Hooks.Count);
        }
    }
}