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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Engine.InlineScriptEvents
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptEventPipelineTests
    {
        private const string Body =
            """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        private static EntityAnalysisModel NewModel(EntityModelGatewayRule.Match gateway,
            params EntityAnalysisModelInlineScript[] scripts)
        {
            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                ConcurrentQueues = { PersistToDatabaseAsync = TestRespMessageQueues.Archive() },
                Instance = { Name = "Pipeline", Id = 1, TenantRegistryId = 1, Guid = Guid.NewGuid() },
                Services =
                {
                    CacheService = TestCacheService.Create(out _),
                    Log = TestLog.NoOp,
                    JubeEnvironment = TestDynamicEnvironment.Create()
                },
                References =
                {
                    EntryXPath = "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime"
                }
            };

            model.Snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
            {
                Name = "AccountId", XPath = "$.AccountId", DataTypeId = 1
            });

            model.Snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
            {
                Name = "Currency", XPath = "$.Currency", DataTypeId = 1
            });

            model.Snapshot.ModelGatewayRules.Add(new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "All",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = gateway
            });

            model.Snapshot.EntityAnalysisModelInlineScripts.AddRange(scripts);
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            return model;
        }

        private static async Task<Context> InvokeAsync(EntityAnalysisModel model, string body = Body)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(body));

            return await Invoke.InvokeAsync(model, stream);
        }

        [Fact]
        public async Task AnInvocationWithNoEventMethodsRunsToAResponseAsync()
        {
            var context = await InvokeAsync(NewModel((_, _, _, _, _) => true));

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.InlineScriptEvents.Should()
                .BeNull();
        }

        [Fact]
        public async Task ARequestEventMethodCanReplaceTheBodyBeforeItIsParsedAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, InlineScriptEventTestHost.Script("Unwrap", """
                    [RequestEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<byte[]> e)
                    {
                        var text = System.Text.Encoding.UTF8.GetString(e.Value);
                        e.Value = System.Text.Encoding.UTF8.GetBytes(text.Substring(8, text.Length - 9));

                        return Task.FromResult(true);
                    }
                """));

            var context = await InvokeAsync(model, "{\"body\":" + Body + "}");

            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be("T-1");
            context.EntityAnalysisModelInstanceEntryPayload.Payload["AccountId"].AsString().Should().Be("GRP7-000123");
        }

        [Fact]
        public async Task AStageMethodRunsAfterParseAndCanChangeThePayloadAsync()
        {
            var seen = string.Empty;

            var model = NewModel((data, _, _, _, _) =>
            {
                seen = data["Currency"].AsString();

                return true;
            }, InlineScriptEventTestHost.Script("Upper", """
                                                             [StageEvent(Stage = InvokeStage.Parse)]
                                                             public Task<bool> Run(Context context, InlineScriptEvent e)
                                                             {
                                                                 var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;
                                                                 payload["Currency"] = new InternalValue(payload["Currency"].AsString().ToUpperInvariant());

                                                                 return Task.FromResult(true);
                                                             }
                                                         """));

            await InvokeAsync(model);

            seen.Should().Be("USD");
        }

        [Fact]
        public async Task AStageMethodCanSkipAStageAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            }, InlineScriptEventTestHost.Script("Skip", """
                                                            [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.Before)]
                                                            public Task<bool> Run(Context context, InlineScriptEvent e) { e.Cancel = true; return Task.FromResult(true); }
                                                        """));

            var context = await InvokeAsync(model);

            evaluations.Should().Be(0);
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeFalse();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task AStageMethodThatSkipsTheGatewayCanDecideTheMatchItselfAsync()
        {
            var model = NewModel((_, _, _, _, _) => false, InlineScriptEventTestHost.Script("Decide", """
                    [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent e)
                    {
                        context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule = true;
                        e.Cancel = true;

                        return Task.FromResult(true);
                    }
                """));

            var context = await InvokeAsync(model);

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Activation.Should()
                .NotBeNull();
        }

        [Fact]
        public async Task EveryStageRaisesItsEventsInPipelineOrderAsync()
        {
            var attributes = string.Join("\n", Enum.GetValues<InvokeStage>().SelectMany(stage => new[]
            {
                stage == InvokeStage.Parse
                    ? string.Empty
                    : $"[StageEvent(Stage = InvokeStage.{stage}, Phase = EventPhase.Before)]",
                $"[StageEvent(Stage = InvokeStage.{stage})]"
            }));

            var model = NewModel((_, _, _, _, _) => true, InlineScriptEventTestHost.Script("Trace", attributes + """

                    public Task<bool> Run(Context context, InlineScriptEvent e)
                    {
                        var seen = (System.Collections.Concurrent.ConcurrentQueue<string>)context.Bag.GetOrAdd("Seen", _ => new System.Collections.Concurrent.ConcurrentQueue<string>());
                        seen.Enqueue($"{e.Stage}.{e.Phase}");

                        return Task.FromResult(false);
                    }
                """));

            var context = await InvokeAsync(model);

            ((ConcurrentQueue<string>)context.Bag["Seen"]).Should().Equal(
                "Parse.After",
                "CheckIntegrityAndUpsert.Before", "CheckIntegrityAndUpsert.After",
                "InlineFunctions.Before", "InlineFunctions.After",
                "InlineScripts.Before", "InlineScripts.After",
                "Gateway.Before", "Gateway.After",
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
                "BuildArchivePayload.Before", "BuildArchivePayload.After");
        }

        [Fact]
        public async Task APropertySetBeforeTheResponseIsWrittenReachesTheArchiveAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, InlineScriptEventTestHost.Script("Stamp", """
                    public string RulesetVersion { get; set; }

                    [StageEvent(Stage = InvokeStage.WriteResponse, Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { RulesetVersion = "2026.11"; return Task.FromResult(true); }
                """));

            var context = await InvokeAsync(model);

            var owner = new RespMessageQueueOwner(context.EntityAnalysisModelInstanceEntryPayload.TenantRegistryId,
                context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelGuid);
            var queued = await TestRespMessageQueues.Archive().TryDequeueAsync(owner, 1, CancellationToken.None);

            Encoding.UTF8.GetString(BuildJsonResponses.BuildFullJson(queued.Items.Single(),
                    model.JsonSerializationHelper.ArchiveJsonSerializer)).Should()
                .Contain("\"RulesetVersion\":\"2026.11\"");
        }

        [Fact]
        public async Task ARequestToSkipTheWritingOfTheResponseIsIgnoredAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, InlineScriptEventTestHost.Script("Skip", """
                    [StageEvent(Stage = InvokeStage.WriteResponse, Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { e.Cancel = true; return Task.FromResult(true); }
                """));

            var context = await InvokeAsync(model);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task AnErrorEventMethodSeesTheExceptionThatStoppedTheInvocationAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, InlineScriptEventTestHost.Script("Alarm", """
                    [ErrorEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<Exception> e) { context.Bag["Error"] = e.Name; return Task.FromResult(true); }
                """));

            model.Services.CacheService = null;

            var context = await InvokeAsync(model);

            context.Bag["Error"].Should().Be(nameof(NullReferenceException));
        }

        [Fact]
        public async Task AnEventMethodThatThrowsDoesNotStopTheInvocationAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, InlineScriptEventTestHost.Script("Faulty", """
                    [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.Before)]
                    [StageEvent(Stage = InvokeStage.Activation)]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { throw new InvalidOperationException("broken"); }
                """));

            var context = await InvokeAsync(model);

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
        }
    }
}