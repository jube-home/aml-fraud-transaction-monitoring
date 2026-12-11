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

using MessagePack;
using System.Collections.Generic;
using Newtonsoft.Json;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance
{
    [MessagePackObject]
    public class InvokeStagePerformance
    {
        [Key(0)]
        public StageDuration Parse { get; set; }
        [Key(1)]
        public StageDuration Idempotency { get; set; }
        [Key(2)]
        public StageDuration CheckIntegrityAndUpsert { get; set; }
        [Key(3)]
        public StageTiming<TaskPerformance> InlineFunctions { get; set; }
        [Key(4)]
        public StageTiming<TaskPerformance> InlineScripts { get; set; }
        [Key(5)]
        public StageTiming<TaskPerformance> Gateway { get; set; }
        [Key(6)]
        public StageDuration CacheDbStorage { get; set; }
        [Key(7)]
        public StageTiming<TaskPerformance> Sanctions { get; set; }
        [Key(8)]
        public StageTiming<TaskPerformance> TtlCounters { get; set; }
        [Key(9)]
        public StageTiming<TaskPerformance> Graph { get; set; }
        [Key(10)]
        public StageTiming<TaskPerformance> Svirfd { get; set; }
        [Key(11)]
        public StageTiming<TaskPerformance> AbstractionRulesWithSearchKeys { get; set; }
        [Key(12)]
        public StageDuration JoinReadTasks { get; set; }
        [Key(13)]
        public StageTiming<TaskPerformance> AbstractionRulesWithoutSearchKeys { get; set; }
        [Key(14)]
        public StageTiming<TaskPerformance> AbstractionCalculations { get; set; }
        [Key(15)]
        public StageTiming<TaskPerformance> ExhaustiveAdaptation { get; set; }
        [Key(16)]
        public StageTiming<TaskPerformance> AdvancedAnalyticsAdaptation { get; set; }
        [Key(17)]
        public StageTiming<TaskPerformance> HttpAdaptation { get; set; }
        [Key(18)]
        public StageTiming<ActivationRuleTiming> Activation { get; set; }
        [Key(19)]
        public StageDuration JoinWriteTasks { get; set; }
        [Key(20)]
        public StageDuration WriteResponse { get; set; }
        [Key(21)]
        public StageDuration BuildArchivePayload { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        [Key(22)]
        public Dictionary<string, TaskPerformance> InlineScriptEvents { get; set; }

        public IEnumerable<(string Name, StageDuration Stage)> EnumerateStages()
        {
            if (Parse != null)
            {
                yield return (nameof(Parse), Parse);
            }

            if (Idempotency != null)
            {
                yield return (nameof(Idempotency), Idempotency);
            }

            if (CheckIntegrityAndUpsert != null)
            {
                yield return (nameof(CheckIntegrityAndUpsert), CheckIntegrityAndUpsert);
            }

            if (InlineFunctions != null)
            {
                yield return (nameof(InlineFunctions), InlineFunctions);
            }

            if (InlineScripts != null)
            {
                yield return (nameof(InlineScripts), InlineScripts);
            }

            if (Gateway != null)
            {
                yield return (nameof(Gateway), Gateway);
            }

            if (CacheDbStorage != null)
            {
                yield return (nameof(CacheDbStorage), CacheDbStorage);
            }

            if (Sanctions != null)
            {
                yield return (nameof(Sanctions), Sanctions);
            }

            if (TtlCounters != null)
            {
                yield return (nameof(TtlCounters), TtlCounters);
            }

            if (Graph != null)
            {
                yield return (nameof(Graph), Graph);
            }

            if (Svirfd != null)
            {
                yield return (nameof(Svirfd), Svirfd);
            }

            if (AbstractionRulesWithSearchKeys != null)
            {
                yield return (nameof(AbstractionRulesWithSearchKeys), AbstractionRulesWithSearchKeys);
            }

            if (JoinReadTasks != null)
            {
                yield return (nameof(JoinReadTasks), JoinReadTasks);
            }

            if (AbstractionRulesWithoutSearchKeys != null)
            {
                yield return (nameof(AbstractionRulesWithoutSearchKeys), AbstractionRulesWithoutSearchKeys);
            }

            if (AbstractionCalculations != null)
            {
                yield return (nameof(AbstractionCalculations), AbstractionCalculations);
            }

            if (ExhaustiveAdaptation != null)
            {
                yield return (nameof(ExhaustiveAdaptation), ExhaustiveAdaptation);
            }

            if (AdvancedAnalyticsAdaptation != null)
            {
                yield return (nameof(AdvancedAnalyticsAdaptation), AdvancedAnalyticsAdaptation);
            }

            if (HttpAdaptation != null)
            {
                yield return (nameof(HttpAdaptation), HttpAdaptation);
            }

            if (Activation != null)
            {
                yield return (nameof(Activation), Activation);
            }

            if (JoinWriteTasks != null)
            {
                yield return (nameof(JoinWriteTasks), JoinWriteTasks);
            }

            if (WriteResponse != null)
            {
                yield return (nameof(WriteResponse), WriteResponse);
            }

            if (BuildArchivePayload != null)
            {
                yield return (nameof(BuildArchivePayload), BuildArchivePayload);
            }
        }
    }
}