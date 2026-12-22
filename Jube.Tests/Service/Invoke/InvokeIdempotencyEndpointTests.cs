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
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Jube.Cache;
using Jube.Cache.Resp;
using Jube.Cache.Resp.Models;
using Jube.Engine.EntityAnalysisModelManager.Helpers;
using Jube.ResilientRespConnection.Interfaces;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.Invoke.Models;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeIdempotencyEndpointTests(InvokeModelFixture fixture)
        : IClassFixture<InvokeModelFixture>
    {
        private const string Replayed = "IdempotentReplayed";
        private const string RetryAfter = "retry-after";
        private static readonly TimeSpan lease = TimeSpan.FromSeconds(60);
        private ModelInvokeHost Api => fixture.Api;
        private ModelScaffold Model => fixture.Shared;

        private CacheService Cache => fixture.Engine.Engine.Context.Services.CacheService;

        private static byte[] UniqueBody()
        {
            return Payloads.Example().With("TxnId", "idem-" + Guid.NewGuid().ToString("N")[..16]).ToBytes();
        }

        private static string GuidOf(InvokeResponse response)
        {
            return response.String("EntityAnalysisModelInstanceEntryGuid")!;
        }

        private static bool IsReplay(InvokeResponse response)
        {
            return response.Status == 200 && response.Find(Replayed)?.ValueKind == JsonValueKind.True;
        }

        private static string WithoutMarker(InvokeResponse response)
        {
            return response.Body.Replace(",\"" + Replayed + "\":true", string.Empty);
        }

        private static void AssertNoIdempotencyHeaders(InvokeResponse response)
        {
            // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
            Assert.DoesNotContain(response.Headers.Keys, name => name.StartsWith("idempotent"));
        }

        private Task<InvokeIdempotencyClaim> ClaimDirectlyAsync(byte[] body, Guid entryGuid)
        {
            return Cache.CacheInvokeIdempotencyRepository.TryClaimAsync(Model.TenantRegistryId, Model.ModelGuid,
                HashHelper.GetHash(body), entryGuid, DateTime.UtcNow.AddMinutes(-1), lease, DateTime.UtcNow);
        }

        private Task<InvokeResponse> InvokeWithKeyAsync(byte[] body, params string[] keys)
        {
            return Api.SendAsync("POST", $"/api/Invoke/EntityAnalysisModel/{Model.ModelGuid}", Model.UserName, body,
                "application/json", headers: [.. keys.Select(key => ("Idempotency-Key", key))]);
        }

        private Task<InvokeResponse> KeyedAsync(ModelInvokeHost host, byte[] body, bool async = false)
        {
            var path = $"/api/Invoke/EntityAnalysisModel/{Model.ModelGuid}" + (async ? "/Async" : string.Empty);

            return host.SendAsync("POST", path, Model.UserName, body,
                "application/json", headers: [("Idempotency-Key", NewKey())]);
        }

        private static string NewKey()
        {
            return Guid.NewGuid().ToString();
        }

        [Fact]
        public async Task TheSameIdempotencyKeyWithTheSameBody_IsAnsweredWithTheOriginalResponseAsync()
        {
            var body = UniqueBody();
            var key = NewKey();

            var first = await InvokeWithKeyAsync(body, key);
            var second = await InvokeWithKeyAsync(body, key);

            Assert.Equal(200, first.Status);
            Assert.True(IsReplay(second));
            Assert.Equal(GuidOf(first), GuidOf(second));
        }

        [Fact]
        public async Task TheSameIdempotencyKeyWithADifferentBody_Returns422AndIsNotProcessedAsync()
        {
            var key = NewKey();
            var other = UniqueBody();

            var first = await InvokeWithKeyAsync(UniqueBody(), key);
            var reused = await InvokeWithKeyAsync(other, "\"" + key + "\"");
            var withoutKey = await Api.InvokeAsync(Model, other);

            Assert.Equal(200, first.Status);
            Assert.Equal(422, reused.Status);
            Assert.Contains("different request body", reused.Body);
            Assert.False(reused.Headers.ContainsKey(RetryAfter));
            Assert.Equal(200, withoutKey.Status);
            Assert.False(IsReplay(withoutKey));
        }

        [Fact]
        public async Task TheSameBodyUnderADifferentIdempotencyKey_IsStillADuplicateAsync()
        {
            var body = UniqueBody();

            var first = await InvokeWithKeyAsync(body, NewKey());
            var second = await InvokeWithKeyAsync(body, NewKey());

            Assert.True(IsReplay(second));
            Assert.Equal(GuidOf(first), GuidOf(second));
        }

        [Fact]
        public async Task AnIdempotencyKeyOnARequestRejectedBeforeProcessing_IsFreeToUseAgainAsync()
        {
            var key = NewKey();

            var rejected = await InvokeWithKeyAsync(Payloads.Example()
                .With("TxnId", "idem-" + Guid.NewGuid().ToString("N")[..16])
                .With("TxnDateTime", DateTime.UtcNow.AddYears(5).ToString("o")).ToBytes(), key);

            var corrected = await InvokeWithKeyAsync(UniqueBody(), key);

            Assert.Equal(400, rejected.Status);
            Assert.Equal(200, corrected.Status);
        }

        [Fact]
        public async Task AMalformedIdempotencyKey_Returns400AndIsNotProcessedAsync()
        {
            var body = UniqueBody();

            var empty = await InvokeWithKeyAsync(body, "\"\"");
            var tooLong = await InvokeWithKeyAsync(body, new string('k', 256));
            var twice = await InvokeWithKeyAsync(body, NewKey(), NewKey());
            var afterwards = await Api.InvokeAsync(Model, body);

            Assert.Equal(400, empty.Status);
            Assert.Equal(400, tooLong.Status);
            Assert.Equal(400, twice.Status);
            Assert.Contains("Idempotency-Key", empty.Body);
            Assert.Equal(200, afterwards.Status);
            Assert.False(IsReplay(afterwards));
        }

        [Fact]
        public async Task WhenTheEngineIsNotReady_The503TellsTheCallerWhenToRetryAsync()
        {
            await using var noEngine =
                await ModelInvokeHost.StartAsync(fixture.Engine.Environment, fixture.Engine.Log, null);

            var response = await noEngine.InvokeAsync(Model, UniqueBody());

            Assert.Equal(503, response.Status);
            Assert.Equal("1", response.Headers[RetryAfter]);
        }

        [Fact]
        public async Task ADuplicateWithinTheReplayWindow_IsAnsweredWithTheOriginalResponseAsync()
        {
            var body = UniqueBody();

            var first = await KeyedAsync(Api, body);
            var second = await KeyedAsync(Api, body);

            Assert.Equal(200, first.Status);
            Assert.False(IsReplay(first));
            Assert.True(IsReplay(second));
            Assert.Equal(first.Body, WithoutMarker(second));
            Assert.Equal(first.ContentType, second.ContentType);
            Assert.Equal(GuidOf(first), GuidOf(second));
            AssertNoIdempotencyHeaders(second);
        }

        [Fact]
        public async Task ADifferentBody_IsProcessedAsItsOwnTransactionAsync()
        {
            var first = await Api.InvokeAsync(Model, UniqueBody());
            var second = await Api.InvokeAsync(Model, UniqueBody());

            Assert.Equal(200, second.Status);
            Assert.NotEqual(GuidOf(first), GuidOf(second));
            Assert.False(IsReplay(second));
        }

        [Fact]
        public async Task TheSameValuesInDifferentBytes_AreADifferentRequestAsync()
        {
            var body = UniqueBody();
            var padded = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(body) + " ");

            var first = await KeyedAsync(Api, body);
            var second = await KeyedAsync(Api, padded);

            Assert.Equal(200, second.Status);
            Assert.NotEqual(GuidOf(first), GuidOf(second));
            Assert.False(IsReplay(second));
        }

        [Fact]
        public async Task ADuplicateAfterTheReplayWindow_Returns409Async()
        {
            var body = UniqueBody();
            var first = await KeyedAsync(Api, body);

            await Cache.ResilientRespResilientRespDatabase.KeyExpireAsync(
                $"InvokeIdempotencyResponse:{Model.TenantRegistryId}:{Model.ModelGuid:N}:{Guid.Parse(GuidOf(first)):N}",
                TimeSpan.Zero);

            var second = await KeyedAsync(Api, body);

            Assert.Equal(409, second.Status);
            Assert.Contains("already been processed", second.Body);
            AssertNoIdempotencyHeaders(second);
            Assert.False(second.Headers.ContainsKey(RetryAfter));
        }

        [Fact]
        public async Task ADuplicateOfARequestStillInFlight_Returns409WithRetryAfterAsync()
        {
            var body = UniqueBody();
            var inFlight = Guid.NewGuid();

            await ClaimDirectlyAsync(body, inFlight);

            var response = await KeyedAsync(Api, body);

            Assert.Equal(409, response.Status);
            Assert.Contains("still being processed", response.Body);
            AssertNoIdempotencyHeaders(response);
            Assert.Equal("1", response.Headers[RetryAfter]);
        }

        [Fact]
        public async Task ARetryOfARequestThatFailed_IsProcessedUnderTheOriginalGuidAsync()
        {
            var body = UniqueBody();
            var failed = Guid.NewGuid();

            await ClaimDirectlyAsync(body, failed);

            await Cache.CacheInvokeIdempotencyRepository.FailAsync(Model.TenantRegistryId, Model.ModelGuid,
                HashHelper.GetHash(body), failed, DateTime.UtcNow);

            var retry = await KeyedAsync(Api, body);
            var afterwards = await KeyedAsync(Api, body);

            Assert.Equal(200, retry.Status);
            Assert.Equal(failed.ToString(), GuidOf(retry));
            Assert.False(IsReplay(retry));
            Assert.True(IsReplay(afterwards));
            Assert.Equal(retry.Body, WithoutMarker(afterwards));
        }

        [Fact]
        public async Task ARequestRejectedBeforeProcessing_IsNotRememberedAsync()
        {
            var body = Payloads.Example().With("TxnId", "idem-" + Guid.NewGuid().ToString("N")[..16])
                .With("TxnDateTime", DateTime.UtcNow.AddYears(5).ToString("o")).ToBytes();

            var first = await KeyedAsync(Api, body);
            var second = await KeyedAsync(Api, body);

            Assert.Equal(400, first.Status);
            Assert.Equal(400, second.Status);
            Assert.DoesNotContain("Duplicate", second.Body);
        }

        [Fact]
        public async Task ADuplicateAsynchronousRequest_IsGivenTheOriginalCallbackTokenAsync()
        {
            var body = UniqueBody();

            var first = await KeyedAsync(Api, body, true);
            var second = await KeyedAsync(Api, body, true);

            Assert.Equal(200, first.Status);
            Assert.Equal(200, second.Status);
            Assert.Equal(GuidOf(first), GuidOf(second));
            Assert.False(IsReplay(first));
            Assert.True(IsReplay(second));
        }

        [Fact]
        public async Task WhenTheCacheCannotTakeTheClaim_TheRequestIsRefusedWith503Async()
        {
            var working = Cache.CacheInvokeIdempotencyRepository;
            var body = UniqueBody();

            Cache.CacheInvokeIdempotencyRepository = new CacheInvokeIdempotencyRepository(
                new FakeHybridResilientRespDatabase
                {
                    ThrowOnMethod = nameof(IHybridResilientRespDatabase.KeyFieldSetAsync)
                }, TestLog.NoOp);

            InvokeResponse refused;

            try
            {
                refused = await KeyedAsync(Api, body);
            }
            finally
            {
                Cache.CacheInvokeIdempotencyRepository = working;
            }

            var accepted = await KeyedAsync(Api, body);

            Assert.Equal(503, refused.Status);
            Assert.Equal("1", refused.Headers[RetryAfter]);
            Assert.Equal(200, accepted.Status);
            Assert.False(IsReplay(accepted));
        }

        [Fact]
        public async Task ManyIdenticalRequestsAtOnce_AreProcessedExactlyOnceAsync()
        {
            const int parallel = 24;
            var body = UniqueBody();

            var responses = await Task.WhenAll(Enumerable.Range(0, parallel)
                .Select(_ => Task.Run(() => KeyedAsync(Api, body))));

            var processed = responses.Where(r => r.Status == 200 && !IsReplay(r)).ToList();
            var replayed = responses.Where(IsReplay).ToList();
            var inProgress = responses.Where(r => r.Status == 409).ToList();

            Assert.Single(processed);
            Assert.Equal(parallel, processed.Count + replayed.Count + inProgress.Count);
            Assert.All(replayed, r => Assert.Equal(processed[0].Body, WithoutMarker(r)));
        }

        [Fact]
        public async Task ASecondNode_RefusesWhatTheFirstNodeHasProcessedAsync()
        {
            var body = UniqueBody();

            await using var secondEngine = await ModelEngineHost.StartAsync();

            await ModelSync.SyncAsync(secondEngine, Model);
            Assert.NotNull(secondEngine.FindActiveModel(Model.ModelGuid));

            await using var secondApi = await ModelInvokeHost.StartAsync(secondEngine);

            var first = await KeyedAsync(Api, body);
            var onTheOtherNode = await KeyedAsync(secondApi, body);

            var shared = UniqueBody();

            var both = await Task.WhenAll(Enumerable.Range(0, 12).Select(i =>
                // ReSharper disable once AccessToDisposedClosure
                Task.Run(() => KeyedAsync(i % 2 == 0 ? Api : secondApi, shared))));

            Assert.Equal(200, first.Status);
            Assert.Equal(200, onTheOtherNode.Status);
            Assert.True(IsReplay(onTheOtherNode));
            Assert.Equal(first.Body, WithoutMarker(onTheOtherNode));
            Assert.Single(both, r => r.Status == 200 && !IsReplay(r));
        }

        [Fact]
        public async Task WithTheSwitchOff_TheSameBodyIsProcessedEveryTimeAsync()
        {
            var body = UniqueBody();

            await using var engine = await ModelEngineHost.StartAsync(new Dictionary<string, string>
            {
                ["InvokeIdempotency"] = "False"
            });

            await ModelSync.SyncAsync(engine, Model);

            await using var api = await ModelInvokeHost.StartAsync(engine);

            var first = await api.InvokeAsync(Model, body);
            var second = await api.InvokeAsync(Model, body);

            Assert.Equal(200, first.Status);
            Assert.Equal(200, second.Status);
            Assert.NotEqual(GuidOf(first), GuidOf(second));
            Assert.False(IsReplay(second));
        }
    }
}