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
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.RespMessageQueue.Models;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldInvokeTests : IDisposable
    {
        private const string Body =
            """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        private const string FutureBody =
            """{"TxnId":"T-3","TxnDateTime":"2999-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        private const int ImplicitAsyncTimeoutMilliseconds = 200;
        private const int ReferenceDateFromClock = 3;

        public PlatformHoldInvokeTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        private static EntityAnalysisModel NewModel(EntityModelGatewayRule.Match gateway, bool implicitAsync = false,
            bool idempotency = true, bool clockReferenceDate = true, int maxAsyncQueue = 1000,
            Action<string?>? onRespCall = null)
        {
            var cacheService = TestCacheService.Create(out var resp);
            resp.OnCall = onRespCall;

            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                ConcurrentQueues =
                {
                    PersistToDatabaseAsync = TestRespMessageQueues.Archive(),
                    PendingEntityInvoke =
                        TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke)
                },
                Instance = { Name = "Held", Id = 1, TenantRegistryId = 1, Guid = Guid.NewGuid() },
                Services =
                {
                    CacheService = cacheService,
                    Log = TestLog.NoOp,
                    ImplicitAsyncInvocationTracker = new ImplicitAsyncInvocationTracker(TestLog.NoOp),
                    JubeEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["InvokeIdempotency"] = idempotency ? "True" : "False",
                        ["MaximumModelInvokeAsyncQueue"] = maxAsyncQueue.ToString()
                    })
                },
                References =
                {
                    EntryXPath = "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime",
                    ReferenceDatePayloadLocationTypeId = (byte)(clockReferenceDate ? ReferenceDateFromClock : 0)
                },
                Flags =
                {
                    EnableImplicitAsync = implicitAsync,
                    ImplicitAsyncTimeoutMilliseconds = ImplicitAsyncTimeoutMilliseconds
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

        private static RespMessageQueueOwner OwnerOf(EntityAnalysisModel model)
        {
            return new RespMessageQueueOwner(model.Instance.TenantRegistryId, model.Instance.Guid);
        }

        private static Task<long> QueuedAsync(EntityAnalysisModel model)
        {
            return model.ConcurrentQueues.PendingEntityInvoke.CountAsync(OwnerOf(model), CancellationToken.None);
        }

        private static async Task<AsyncInvokeMessage> TakeQueuedAsync(EntityAnalysisModel model)
        {
            return (await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PendingEntityInvoke,
                OwnerOf(model))).Should().ContainSingle().Subject;
        }

        private static Task<Context> InvokeAsync(EntityAnalysisModel model, string body = Body, bool async = false)
        {
            return Invoke.InvokeAsync(model, new MemoryStream(Encoding.UTF8.GetBytes(body)), null, async,
                "ZzIdempotencyKey" + body.GetHashCode());
        }

        private static async Task WaitUntilAsync(Func<bool> condition, string because)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(10, CancellationToken.None);
            }
        }

        private static Task WaitParkedAsync(int atLeast)
        {
            return WaitUntilAsync(() => PlatformHoldGate.ParkedUnder("Invoke") >= atLeast,
                $"{atLeast} callers parked at the invoke gate");
        }

        private static Task WaitInFlightAtMostAsync(int baseline)
        {
            return WaitUntilAsync(() => PlatformHoldGate.Snapshot().InvocationsInFlight <= baseline,
                "the invocations in flight to return to where they began");
        }

        private static async Task<Exception?> OutcomeAsync(Task task)
        {
            try
            {
#pragma warning disable VSTHRD003
                await task;
#pragma warning restore VSTHRD003

                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        [Fact]
        public async Task AHeldSynchronousRequestParksAndCompletesOnReleaseWithItsArrivalReferenceDateAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                Interlocked.Increment(ref evaluations);

                return true;
            });

            PlatformHoldGate.Set(true);

            var arrived = DateTime.UtcNow;
            var request = InvokeAsync(model);

            await WaitParkedAsync(1);
            var parkedAt = DateTime.UtcNow;
            await Task.Delay(50, CancellationToken.None);

            request.IsCompleted.Should().BeFalse("a held request must wait");
            evaluations.Should().Be(0);
            PlatformHoldGate.Snapshot().ParkedNames.Should().Contain("Invoke");

            PlatformHoldGate.Set(false);

            var context = await request.WaitAsync(TimeSpan.FromSeconds(30));

            evaluations.Should().Be(1);
            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should().BeOnOrAfter(arrived)
                .And.BeOnOrBefore(parkedAt);
        }

        [Fact]
        public async Task AHeldImplicitAsynchronousRequestGetsTheStandInThenCompletesAfterReleaseAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                Interlocked.Increment(ref evaluations);

                return true;
            }, true);

            PlatformHoldGate.Set(true);

            var context = await InvokeAsync(model).WaitAsync(TimeSpan.FromSeconds(30));

            context.ImplicitAsyncTimedOut.Should().BeTrue();
            context.ImplicitAsyncTimeoutResponseBody.Should().NotBeNullOrEmpty();
            model.Counters.ModelImplicitAsyncTimeoutCounter.Should().Be(1);
            model.Services.ImplicitAsyncInvocationTracker.PendingCount.Should().Be(1);
            evaluations.Should().Be(0);
            await WaitParkedAsync(1);

            PlatformHoldGate.Set(false);

            await WaitUntilAsync(() => model.Counters.ModelImplicitAsyncCompletedAfterTimeoutCounter == 1,
                "the overdue invocation to complete after release");

            evaluations.Should().Be(1);
            model.Services.ImplicitAsyncInvocationTracker.PendingCount.Should().Be(0);
            model.Counters.ModelImplicitAsyncFaultedAfterTimeoutCounter.Should().Be(0);
            context.Admitted.Should().BeFalse();
        }

        [Fact]
        public async Task AHeldImplicitAsynchronousRequestReleasedWithinItsTimeoutReturnsTheNormalResponseAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, true);

            model.Flags.ImplicitAsyncTimeoutMilliseconds = 60_000;

            PlatformHoldGate.Set(true);

            var request = InvokeAsync(model);

            await WaitParkedAsync(1);
            PlatformHoldGate.Set(false);

            var context = await request.WaitAsync(TimeSpan.FromSeconds(30));

            context.ImplicitAsyncTimedOut.Should().BeFalse();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
            model.Counters.ModelImplicitAsyncTimeoutCounter.Should().Be(0);
        }

        [Fact]
        public async Task TwoIdenticalHeldSynchronousRequestsAreProcessedExactlyOnceAfterReleaseAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                Interlocked.Increment(ref evaluations);

                return true;
            });

            PlatformHoldGate.Set(true);

            var first = OutcomeAsync(InvokeAsync(model));
            var second = OutcomeAsync(InvokeAsync(model));

            await WaitParkedAsync(2);
            PlatformHoldGate.Set(false);

            var outcomes = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(30));

            evaluations.Should().Be(1);
            outcomes.Count(o => o == null).Should().Be(1);
            outcomes.Count(o => o is DuplicateInvocationException).Should().Be(1);
        }

        [Fact]
        public async Task
            TwoIdenticalHeldImplicitAsynchronousRequestsAreProcessedOnceAndTheLateDuplicateIsObservedAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                Interlocked.Increment(ref evaluations);

                return true;
            }, true);

            PlatformHoldGate.Set(true);

            var first = await InvokeAsync(model).WaitAsync(TimeSpan.FromSeconds(30));
            var second = await InvokeAsync(model).WaitAsync(TimeSpan.FromSeconds(30));

            first.ImplicitAsyncTimedOut.Should().BeTrue();
            second.ImplicitAsyncTimedOut.Should().BeTrue();

            PlatformHoldGate.Set(false);

            await WaitUntilAsync(
                () => model.Counters.ModelImplicitAsyncCompletedAfterTimeoutCounter +
                    model.Counters.ModelImplicitAsyncFaultedAfterTimeoutCounter == 2,
                "both overdue invocations to settle after release");

            evaluations.Should().Be(1);
            model.Counters.ModelImplicitAsyncCompletedAfterTimeoutCounter.Should().Be(1);
            model.Counters.ModelImplicitAsyncFaultedAfterTimeoutCounter.Should().Be(1);
            model.Services.ImplicitAsyncInvocationTracker.PendingCount.Should().Be(0);
        }

        [RespFact]
        public async Task AHeldExplicitAsynchronousRequestParksThenReturnsItsCallbackTokenAfterReleaseAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);

            PlatformHoldGate.Set(true);

            var request = InvokeAsync(model, async: true);

            await WaitParkedAsync(1);
            await Task.Delay(50, CancellationToken.None);

            request.IsCompleted.Should().BeFalse("a held explicit asynchronous request must wait");
            (await QueuedAsync(model)).Should().Be(0);

            PlatformHoldGate.Set(false);

            var context = await request.WaitAsync(TimeSpan.FromSeconds(30));

            (await QueuedAsync(model)).Should().Be(1);
            context.Async.Should().BeTrue();
            Encoding.UTF8.GetString(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody).Should()
                .Contain(context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid
                    .ToString());

            (await TakeQueuedAsync(model)).EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
        }

        [RespFact]
        public async Task AnAsynchronousRequestQueuedBeforeTheHoldHoldsNoAdmissionAndWaitsForTheReleaseAsync()
        {
            var evaluations = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                Interlocked.Increment(ref evaluations);

                return true;
            });

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var accepted = await InvokeAsync(model, async: true);

            accepted.Admitted.Should().BeFalse();
            await WaitInFlightAtMostAsync(baseline);
            PlatformHoldGate.Set(true);

            var queued = Invoke.RebuildContext(model, await TakeQueuedAsync(model));
            var processing = Invoke.InvokeAsync(queued);

            await WaitParkedAsync(1);
            processing.IsCompleted.Should().BeFalse();
            evaluations.Should().Be(0);

            PlatformHoldGate.Set(false);

            await processing.WaitAsync(TimeSpan.FromSeconds(30));

            evaluations.Should().Be(1);
            queued.Admitted.Should().BeFalse();
        }

        [Fact]
        public async Task AHoldLandingAfterAdmissionDoesNotParkTheTransactionBetweenClaimAndPipelineAsync()
        {
            var evaluations = 0;
            var landed = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                Interlocked.Increment(ref evaluations);

                return true;
            }, onRespCall: method =>
            {
                if (method == "KeyFieldSetAsync" && Interlocked.Exchange(ref landed, 1) == 0)
                {
                    PlatformHoldGate.Set(true);
                }
            });

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var context = await InvokeAsync(model).WaitAsync(TimeSpan.FromSeconds(30));

            landed.Should().Be(1);
            PlatformHoldGate.IsHeld().Should().BeTrue();
            evaluations.Should().Be(1);
            context.Admitted.Should().BeFalse();
            PlatformHoldGate.ParkedUnder("Invoke").Should().Be(0);
            await WaitInFlightAtMostAsync(baseline);
        }

        [Fact]
        public async Task TheInFlightCountReturnsAfterADuplicateIsRejectedAtTheClaimAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);

            await InvokeAsync(model);

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<DuplicateInvocationException>();
            await WaitInFlightAtMostAsync(baseline);
        }

        [Fact]
        public async Task TheInFlightCountReturnsAfterTheClaimFailsBeforeThePipelineStartsAsync()
        {
            var calls = 0;

            var model = NewModel((_, _, _, _, _) => true, onRespCall: method =>
            {
                if (method == "KeyFieldSetAsync" && Interlocked.Exchange(ref calls, 1) == 0)
                {
                    throw new InvalidOperationException("Injected claim failure.");
                }
            });

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<Exception>();
            calls.Should().Be(1);
            await WaitInFlightAtMostAsync(baseline);
        }

        [RespFact]
        public async Task TheInFlightCountReturnsAfterAnExplicitAsynchronousEnqueueIsRejectedAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, maxAsyncQueue: 0);

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => InvokeAsync(model, async: true);

            await act.Should().ThrowAsync<ExceededQueueLengthException>();
            (await QueuedAsync(model)).Should().Be(0);
            await WaitInFlightAtMostAsync(baseline);
        }

        [Fact]
        public async Task TheInFlightCountIsRaisedDuringAnInvocationAndReturnsAfterItCompletesAsync()
        {
            var observed = 0;

            var model = NewModel((_, _, _, _, _) =>
            {
                observed = PlatformHoldGate.Snapshot().InvocationsInFlight;

                return true;
            });

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            await InvokeAsync(model);

            observed.Should().BeGreaterThan(baseline);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(baseline);
        }

        [Fact]
        public async Task TheInFlightCountReturnsAfterAnInvocationFailsInsideThePipelineAsync()
        {
            var model = NewModel((_, _, _, _, _) => throw new InvalidOperationException("Gateway failure."));

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            await InvokeAsync(model);

            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(baseline);
        }

        [Fact]
        public async Task TheInFlightCountReturnsAfterAnInvocationIsRejectedAsync()
        {
            var model = NewModel((_, _, _, _, _) => true, idempotency: false, clockReferenceDate: false);

            var baseline = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => InvokeAsync(model, FutureBody);

            await act.Should().ThrowAsync<ReferenceDateInFutureException>();
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(baseline);
        }

        [Fact]
        public async Task WhenNotHeldARequestCompletesWithoutParkingAnythingAsync()
        {
            var model = NewModel((_, _, _, _, _) => true);

            var context = await InvokeAsync(model);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
            PlatformHoldGate.ParkedUnder("Invoke").Should().Be(0);
        }
    }
}