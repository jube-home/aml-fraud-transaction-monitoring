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

using Jube.RespMessageQueue.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.EntityAnalysisModelManager.Helpers;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Jube.RespMessageQueue.Exceptions;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class InvokeIdempotencyPipelineTests
    {
        private const string Body =
            """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        private const string OtherBody =
            """{"TxnId":"T-2","TxnDateTime":"2024-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        private const string FutureBody =
            """{"TxnId":"T-3","TxnDateTime":"2999-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        private static EntityAnalysisModel NewModel(EntityModelGatewayRule.Match gateway, bool enabled = true)
        {
            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                ConcurrentQueues =
                {
                    PersistToDatabaseAsync = TestRespMessageQueues.Archive(),
                    PendingEntityInvoke =
                        TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke)
                },
                Instance = { Name = "Pipeline", Id = 1, TenantRegistryId = 1, Guid = Guid.NewGuid() },
                Services =
                {
                    CacheService = TestCacheService.Create(out _),
                    Log = TestLog.NoOp,
                    JubeEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["InvokeIdempotency"] = enabled ? "True" : "False"
                    })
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

            model.Snapshot.ModelGatewayRules.Add(new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "All",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = gateway
            });

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            return model;
        }

        private static Task<Context> InvokeAsync(EntityAnalysisModel model, string body = Body, bool async = false,
            string? idempotencyKey = "ZzIdempotencyKey")
        {
            // codeql[cs/local-not-disposed]
            return Invoke.InvokeAsync(model, new MemoryStream(Encoding.UTF8.GetBytes(body)), null, async,
                idempotencyKey == null ? null : idempotencyKey + body.GetHashCode());
        }

        private static Guid GuidOf(Context context)
        {
            return context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid;
        }

        [Fact]
        public async Task TheSameBodySentTwiceIsProcessedOnceAndTheDuplicateCarriesTheOriginalResponseAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            });

            var first = await InvokeAsync(model);
            var act = () => InvokeAsync(model);

            var duplicate = (await act.Should().ThrowAsync<DuplicateInvocationException>()).Which;

            evaluations.Should().Be(1);
            duplicate.InProgress.Should().BeFalse();
            duplicate.EntityAnalysisModelInstanceEntryGuid.Should().Be(GuidOf(first));
            duplicate.ResponseBody.Should().Equal(first.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
            first.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Idempotency.Should()
                .NotBeNull();
        }

        [Fact]
        public async Task TheSameBodySentTwiceWithoutAnIdempotencyKeyIsProcessedTwiceAsVersionOneDidAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            });

            var first = await InvokeAsync(model, idempotencyKey: null);
            var second = await InvokeAsync(model, idempotencyKey: null);

            evaluations.Should().Be(2);
            GuidOf(second).Should().NotBe(GuidOf(first));
        }

        [Fact]
        public async Task ADifferentBodyIsProcessedAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);

            var first = await InvokeAsync(model);
            var second = await InvokeAsync(model, OtherBody);

            GuidOf(second).Should().NotBe(GuidOf(first));
            second.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task TheSameBodyIsProcessedEveryTimeWhenTheSwitchIsOffAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            }, false);

            await InvokeAsync(model);
            await InvokeAsync(model);

            evaluations.Should().Be(2);
        }

        [Fact]
        public async Task ARequestRejectedBeforeProcessingIsNotRememberedAsADuplicateAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);

            var first = () => InvokeAsync(model, FutureBody);
            var second = () => InvokeAsync(model, FutureBody);

            await first.Should().ThrowAsync<ReferenceDateInFutureException>();
            await second.Should().ThrowAsync<ReferenceDateInFutureException>();
        }

        [Fact]
        public async Task ARetryOfAnInvocationThatFailedIsProcessedUnderTheOriginalGuidAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            });

            var failed = await InvokeAsync(model);

            await model.Services.CacheService.CacheInvokeIdempotencyRepository.FailAsync(
                model.Instance.TenantRegistryId, model.Instance.Guid,
                HashHelper.GetHash(Encoding.UTF8.GetBytes(Body)), GuidOf(failed), DateTime.UtcNow);

            var retried = await InvokeAsync(model);
            var act = () => InvokeAsync(model);

            evaluations.Should().Be(2);
            GuidOf(retried).Should().Be(GuidOf(failed));
            retried.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            retried.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
            (await act.Should().ThrowAsync<DuplicateInvocationException>()).Which.InProgress.Should().BeFalse();
        }

        [RespFact]
        public async Task ADuplicateAsynchronousRequestIsGivenTheOriginalCallbackTokenAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);

            var first = await InvokeAsync(model, async: true);
            var act = () => InvokeAsync(model, async: true);

            var duplicate = (await act.Should().ThrowAsync<DuplicateInvocationException>()).Which;

            (await model.ConcurrentQueues.PendingEntityInvoke.CountAsync(
                    new RespMessageQueueOwner(model.Instance.TenantRegistryId, model.Instance.Guid),
                    CancellationToken.None))
                .Should().Be(1);
            duplicate.InProgress.Should().BeTrue();
            duplicate.HasResponse.Should().BeTrue();
            Encoding.UTF8.GetString(duplicate.ResponseBody).Should().Contain(GuidOf(first).ToString());
        }

        [RespFact]
        public async Task AnInvocationThatCannotQueueItsProcessFailsAndARetryQueuesItAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);
            model.Services.JubeEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["InvokeIdempotency"] = "True",
                ["ActivationRuleIdempotency"] = "True",
                ["EnableProcess"] = "True"
            });
            var owner = new RespMessageQueueOwner(model.Instance.TenantRegistryId, model.Instance.Guid);
            var queue = TestRespMessageQueues.Queue<ActivationProcess>(RespMessageQueueName.Process, owner);
            model.ConcurrentQueues.PendingProcesses = queue;
            model.Snapshot.ModelActivationRules.Add(new EntityAnalysisModelActivationRule
            {
                Id = 1,
                Guid = Guid.NewGuid(),
                Name = "Review",
                Visible = true,
                ActivationSample = 1,
                EnableProcess = true,
                ProcessDefinitionKey = "review",
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => true
            });
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());
            var listKey = $"Mq:{{{owner.TenantRegistryId}:{owner.EntityAnalysisModelGuid:N}}}:{queue.Name}";
            await TestRespMessageQueues.Database.StringSetAsync(listKey, "not a list");

            var log = new TestLog();
            model.Services.Log = log;

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<RespMessageQueueException>();
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("RespMessageQueueException"));
            await TestRespMessageQueues.Database.KeyDeleteAsync(listKey);

            var retried = await InvokeAsync(model);

            (await TestRespMessageQueues.TakeAllAsync(queue, owner)).Should().ContainSingle()
                .Which.EntityAnalysisModelInstanceEntryGuid.Should().Be(GuidOf(retried));
        }
    }
}