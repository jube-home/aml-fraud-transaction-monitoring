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
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Engine.InlineScriptEvents;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using PipelineInvoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Pipeline.Invoke
{
    [Trait("Category", "Unit")]
    public sealed class PipelineStageOrderAuditTests
    {
        private static readonly string[] gatewayBefore =
        [
            "Parse.After",
            "CheckIntegrityAndUpsert.Before", "CheckIntegrityAndUpsert.After",
            "InlineFunctions.Before", "InlineFunctions.After",
            "InlineScripts.Before", "InlineScripts.After",
            "Gateway.Before", "Gateway.After"
        ];

        private static readonly string[] matchedTail =
        [
            "CacheDbStorage.Before", "CacheDbStorage.After",
            "Sanctions.Before", "TtlCounters.Before", "AbstractionRulesWithSearchKeys.Before",
            "JoinReadTasks.Before",
            "Sanctions.After", "TtlCounters.After", "AbstractionRulesWithSearchKeys.After",
            "JoinReadTasks.After",
            "AbstractionRulesWithoutSearchKeys.Before", "AbstractionRulesWithoutSearchKeys.After",
            "AbstractionCalculations.Before", "AbstractionCalculations.After",
            "ExhaustiveAdaptation.Before", "ExhaustiveAdaptation.After",
            "AdvancedAnalyticsAdaptation.Before", "AdvancedAnalyticsAdaptation.After",
            "HttpAdaptation.Before", "HttpAdaptation.After",
            "Activation.Before", "Activation.After",
            "JoinWriteTasks.Before", "JoinWriteTasks.After",
            "WriteResponse.Before", "WriteResponse.After",
            "BuildArchivePayload.Before", "BuildArchivePayload.After"
        ];

        private static readonly string[] unmatchedTail =
        [
            "JoinWriteTasks.Before", "JoinWriteTasks.After",
            "WriteResponse.Before", "WriteResponse.After",
            "BuildArchivePayload.Before", "BuildArchivePayload.After"
        ];

        private static EntityAnalysisModel Model(bool gatewayMatches)
        {
            var attributes = string.Join("\n", Enum.GetValues<InvokeStage>().SelectMany(stage => new[]
            {
                stage == InvokeStage.Parse
                    ? string.Empty
                    : $"[StageEvent(Stage = InvokeStage.{stage}, Phase = EventPhase.Before)]",
                $"[StageEvent(Stage = InvokeStage.{stage})]"
            }));

            var model = AuditPipelineModel.Create((_, _, _, _, _) => gatewayMatches, TestLog.NoOp, out _);
            model.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Trace",
                attributes + """

                                 public Task<bool> Run(Context context, InlineScriptEvent e)
                                 {
                                     var seen = (System.Collections.Concurrent.ConcurrentQueue<string>)context.Bag.GetOrAdd("Seen", _ => new System.Collections.Concurrent.ConcurrentQueue<string>());
                                     seen.Enqueue($"{e.Stage}.{e.Phase}");

                                     return Task.FromResult(false);
                                 }
                             """));
            AuditPipelineModel.Publish(model);

            return model;
        }

        private static string[] Seen(Context context)
        {
            return [.. (ConcurrentQueue<string>)context.Bag["Seen"]];
        }

        [RespFact]
        public async Task ALiveInvocationThatMatchesTheGatewayRaisesEveryStageInThePipelineOrderAsync()
        {
            using var body = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body));
            var context = await PipelineInvoke.InvokeAsync(Model(true), body);

            Seen(context).Should().Equal(gatewayBefore.Concat(matchedTail));
        }

        [RespFact]
        public async Task ALiveInvocationThatMatchesNoGatewayRuleSkipsEveryStageBetweenTheGatewayAndTheWriteAsync()
        {
            using var body = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body));
            var context = await PipelineInvoke.InvokeAsync(Model(false), body);

            Seen(context).Should().Equal(gatewayBefore.Concat(unmatchedTail));
        }

        [RespFact]
        public async Task AReplayRaisesTheSameStagesAsALiveMatchExceptTheIdempotencyStageWhichReplaySuppressesAsync()
        {
            var row = new DictionaryNoBoxing<string>();
            row.Add("TxnId", "T-1");
            row.Add("TxnDateTime", new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            row.Add("AccountId", "GRP7-000123");

            var model = Model(true);
            var context = new EntityAnalysisModelDictionaryNoBoxingExtractor(model,
                    model.Dependencies.ActiveEntityAnalysisModels, model.Services.JubeEnvironment, model.Services.Log)
                .CreateContext(row, 7);

            await PipelineInvoke.InvokeAsync(context);

            Seen(context).Should().Equal(gatewayBefore.Where(w => !w.StartsWith("Idempotency."))
                .Concat(matchedTail));
        }
    }
}