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
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue.Exceptions;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Xunit;
using ActivationWatcher = Jube.Data.Poco.ActivationWatcher;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class InvokeEnqueueFailureTests
    {
        private const string Body = """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z"}""";

        private static EntityAnalysisModel NewModel(string maximumAsynchronous = "10")
        {
            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                ConcurrentQueues = { PersistToDatabaseAsync = TestRespMessageQueues.Archive() },
                Instance = { Name = "Enqueue", Id = 1, TenantRegistryId = 1, Guid = Guid.NewGuid() },
                Services =
                {
                    CacheService = TestCacheService.Create(out _),
                    Log = TestLog.NoOp,
                    JubeEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["InvokeIdempotency"] = "False",
                        ["MaximumModelInvokeAsyncQueue"] = maximumAsynchronous,
                        ["ActivationWatcherAllowPersist"] = "True"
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

            model.Snapshot.ModelGatewayRules.Add(new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "All",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = (_, _, _, _, _) => true
            });

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            return model;
        }

        private static Task InvokeAsync(EntityAnalysisModel model, bool async = false)
        {
            // codeql[cs/local-not-disposed]
            return Invoke.InvokeAsync(model, new MemoryStream(Encoding.UTF8.GetBytes(Body)), null, async);
        }

        [RespFact]
        public async Task AnArchiveEnqueueToAnUnreachableServerFailsTheInvocationAsync()
        {
            await using var unreachable = new UnreachableRespMessageQueues();
            var model = NewModel();
            model.ConcurrentQueues.PersistToDatabaseAsync =
                unreachable.Queue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive);

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<RespMessageQueueException>();
        }

        [RespFact]
        public async Task AnImplicitAsynchronousInvocationThatCannotQueueWithinItsTimeoutFailsAsync()
        {
            await using var unreachable = new UnreachableRespMessageQueues();
            var model = NewModel();
            model.Flags.EnableImplicitAsync = true;
            model.Flags.ImplicitAsyncTimeoutMilliseconds = 30_000;
            model.Services.ImplicitAsyncInvocationTracker =
                new Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync.ImplicitAsyncInvocationTracker(TestLog.NoOp);
            model.ConcurrentQueues.PersistToDatabaseAsync =
                unreachable.Queue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive);

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<RespMessageQueueException>();
        }

        [RespFact]
        public async Task AnAsynchronousRequestThatCannotBeQueuedFailsAsync()
        {
            await using var unreachable = new UnreachableRespMessageQueues();
            var model = NewModel();
            model.ConcurrentQueues.PendingEntityInvoke =
                unreachable.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke);

            var act = () => InvokeAsync(model, true);

            await act.Should().ThrowAsync<RespMessageQueueException>();
        }

        [RespFact]
        public async Task AnAsynchronousRequestBeyondTheDepthOfItsModelIsRefusedAsync()
        {
            var model = NewModel("1");
            model.ConcurrentQueues.PendingEntityInvoke =
                TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke);

            await InvokeAsync(model, true);
            var act = () => InvokeAsync(model, true);

            await act.Should().ThrowAsync<ExceededQueueLengthException>();
        }

        [RespFact]
        public async Task AFullQueueFailsTheInvocationAsync()
        {
            var model = NewModel();
            var owner = new RespMessageQueueOwner(model.Instance.TenantRegistryId, model.Instance.Guid);
            model.ConcurrentQueues.PersistToDatabaseAsync =
                TestRespMessageQueues.BoundedQueue<EntityAnalysisModelInstanceEntryPayload>(
                    RespMessageQueueName.Archive, 1, owner);

            await InvokeAsync(model);
            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<RespMessageQueueFullException>();
        }

        [RespFact]
        public async Task AnActivationWatcherEnqueueFailureIsNotSwallowedByTheRuleLoopAsync()
        {
            await using var unreachable = new UnreachableRespMessageQueues();
            var model = NewModel();
            model.Flags.EnableActivationWatcher = true;
            model.Counters.MaxActivationWatcherThreshold = 100;
            model.Counters.ActivationWatcherSample = 1;
            model.ConcurrentQueues.PersistToActivationWatcherAsync =
                unreachable.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher);
            model.Snapshot.ModelActivationRules.Add(new EntityAnalysisModelActivationRule
            {
                Id = 1,
                Guid = Guid.NewGuid(),
                Name = "Watched",
                Visible = true,
                ActivationSample = 1,
                SendToActivationWatcher = true,
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => true
            });
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<RespMessageQueueException>();
        }
    }
}