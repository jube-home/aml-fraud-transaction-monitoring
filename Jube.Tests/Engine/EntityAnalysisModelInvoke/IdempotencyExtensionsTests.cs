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
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Jube.Engine.EntityAnalysisModelManager.Helpers;
using Jube.ResilientRespConnection.Interfaces;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class IdempotencyExtensionsTests
    {
        private const string Hash = "9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08";
        private readonly CacheService cacheService;
        private readonly FakeHybridResilientRespDatabase resp;
        private readonly EntityAnalysisModel model;

        public IdempotencyExtensionsTests()
        {
            cacheService = TestCacheService.Create(out resp);
            model = NewModel();
        }

        private EntityAnalysisModel NewModel(string enabled = "True")
        {
            var entityAnalysisModel = new EntityAnalysisModel
            {
                Instance =
                {
                    Id = 999,
                    TenantRegistryId = 7,
                    Guid = Guid.NewGuid()
                },
                Services =
                {
                    CacheService = cacheService,
                    Log = TestLog.NoOp,
                    JubeEnvironment = TestDynamicEnvironment.Create(
                        new Dictionary<string, string> { ["InvokeIdempotency"] = enabled })
                }
            };

            return entityAnalysisModel;
        }

        private Context NewContext(Guid? entryGuid = null)
        {
            return new Context
            {
                EntityAnalysisModel = model,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    EntityAnalysisModelInstanceEntryGuid = entryGuid ?? Guid.NewGuid(),
                    ReferenceDate = DateTime.UtcNow.AddMinutes(-1),
                    InvokeTaskPerformance = new InvokeTaskPerformance()
                },
                Environment = model.Services.JubeEnvironment,
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }

        private Task<Context> ClaimAsync(Context context)
        {
            return context.ClaimIdempotencyAsync(Hash, false, entryGuid => NewContext(entryGuid));
        }

        [Fact]
        public void TheSwitchIsOnByDefaultAndCanBeTurnedOff()
        {
            var byDefault = NewModel();
            byDefault.Services.JubeEnvironment = TestDynamicEnvironment.Create();

            byDefault.InvokeIdempotencyEnabled().Should().BeTrue();
            NewModel("False").InvokeIdempotencyEnabled().Should().BeFalse();
        }

        [Fact]
        public async Task AClaimMarksTheContextAndRecordsTheStageAsync()
        {
            var context = await ClaimAsync(NewContext());

            context.IdempotencyClaimed.Should().BeTrue();
            context.RequestHash.Should().Be(Hash);
            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Idempotency.Should()
                .NotBeNull();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseTimePipeline.Entries.Should()
                .Contain(entry => entry.Stage == "Idempotency");
        }

        [Fact]
        public async Task ADuplicateOfAnInFlightRequestIsRefusedWithTheOriginalGuidAsync()
        {
            var original = await ClaimAsync(NewContext());

            var act = () => ClaimAsync(NewContext());

            var thrown = (await act.Should().ThrowAsync<DuplicateInvocationException>()).Which;

            thrown.InProgress.Should().BeTrue();
            thrown.HasResponse.Should().BeFalse();
            thrown.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(original.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            model.Counters.ModelInvokeDuplicateCounter.Should().Be(1);
        }

        [Fact]
        public async Task ADuplicateOfACompletedRequestCarriesTheOriginalResponseAsync()
        {
            var body = "{\"responseElevation\":2}"u8.ToArray();
            var original = await ClaimAsync(NewContext());

            original.EntityAnalysisModelInstanceEntryPayload.ResponseBody = body;
            original.EntityAnalysisModelInstanceEntryPayload.ResponseContentType = "application/json";
            await original.CompleteIdempotencyAsync();

            var act = () => ClaimAsync(NewContext());

            var thrown = (await act.Should().ThrowAsync<DuplicateInvocationException>()).Which;

            original.IdempotencyClaimed.Should().BeFalse();
            thrown.InProgress.Should().BeFalse();
            thrown.ResponseBody.Should().Equal(body);
            thrown.ResponseContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task ARetryOfAFailedRequestContinuesWithTheOriginalGuidAsync()
        {
            var original = await ClaimAsync(NewContext());
            var originalGuid = original.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid;

            await original.FailIdempotencyAsync();
            await Task.Delay(5);

            var retry = await ClaimAsync(NewContext());

            retry.IdempotencyClaimed.Should().BeTrue();
            retry.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(originalGuid);
            model.Counters.ModelInvokeIdempotencyTakeoverCounter.Should().Be(1);
        }

        [Fact]
        public async Task AReleasedRequestCanBeSentAgainAndReleasingTwiceDoesNotDisturbTheNewClaimAsync()
        {
            var rejected = await ClaimAsync(NewContext());

            await rejected.ReleaseIdempotencyAsync();

            var again = await ClaimAsync(NewContext());

            await rejected.ReleaseIdempotencyAsync();
            await rejected.FailIdempotencyAsync();

            var act = () => ClaimAsync(NewContext());

            again.IdempotencyClaimed.Should().BeTrue();
            (await act.Should().ThrowAsync<DuplicateInvocationException>()).Which.InProgress.Should().BeTrue();
        }

        [Fact]
        public async Task ACacheFailureRefusesTheRequestRatherThanProcessingItUnprotectedAsync()
        {
            resp.ThrowOnMethod = nameof(IHybridResilientRespDatabase.KeyFieldSetAsync);

            var act = () => ClaimAsync(NewContext());

            await act.Should().ThrowAsync<InvokeIdempotencyUnavailableException>();
            model.Counters.ModelInvokeIdempotencyUnavailableCounter.Should().Be(1);
        }

        [Theory]
        [InlineData("application/json", "{\"A\":1}", "{\"A\":1,\"IdempotentReplayed\":true}")]
        [InlineData("application/json; charset=utf-8", " {\"A\":{\"B\":2}} ",
            " {\"A\":{\"B\":2},\"IdempotentReplayed\":true} ")]
        [InlineData("application/vnd.vendor+json", "{}", "{\"IdempotentReplayed\":true}")]
        [InlineData("application/json", "[1,2]", "[1,2]")]
        [InlineData("application/json", "\"text\"", "\"text\"")]
        [InlineData("application/xml", "<R><A>1</A></R>",
            "<R><A>1</A><IdempotentReplayed>true</IdempotentReplayed></R>")]
        [InlineData("text/plain", "{\"A\":1}", "{\"A\":1}")]
        [InlineData(null, "{\"A\":1}", "{\"A\":1}")]
        public void AReplayedResponseIsMarkedInItsBodyWhereTheFormatAllows(string contentType, string body,
            string expected)
        {
            var marked = IdempotentReplayMarker.Mark(Encoding.UTF8.GetBytes(body), contentType);

            Encoding.UTF8.GetString(marked).Should().Be(expected);
        }

        [Fact]
        public void TheHashHelperIsUpperCaseSha256OverTextAndBytesAlike()
        {
            const string expected = "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD";

            HashHelper.GetHash("abc").Should().Be(expected);
            HashHelper.GetHash("abc"u8).Should().Be(expected);
        }
    }
}