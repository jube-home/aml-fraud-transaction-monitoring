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
using System.Net;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingBatchCallbackTests
    {
        [Fact]
        public async Task
            EveryReturnedBatchIsReportedAtOnceAndARateLimitLaterLeavesTheEarlierBatchesWithTheCallerAsync()
        {
            var engine = new FakeEmbeddingEngine();
            engine.Script = call =>
            {
                if (call.Number != 2)
                {
                    return null;
                }

                var limited = FakeEmbeddingEngine.Status(HttpStatusCode.TooManyRequests);
                limited.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(600));

                return limited;
            };

            using var kit = new EmbeddingKit(engine, o => new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, Concurrency = 1,
                BatchSize = 2
            });

            var inputs = EmbeddingKit.Inputs(6);
            var reported = new List<List<string>>();
            var callsWhenReported = new List<int>();

            var result = await kit.Client.EmbedAsync(inputs, (items, _) =>
            {
                reported.Add([.. items.Select(i => i.Key)]);
                callsWhenReported.Add(engine.CallCount);

                return Task.CompletedTask;
            });

            reported.Should().HaveCount(1);
            reported[0].Should().Equal("key-0", "key-1");
            callsWhenReported.Should().Equal(1);
            engine.CallCount.Should().Be(2);
            result.EmbeddedCount.Should().Be(2);
            result.PendingCount.Should().Be(4);
            result.Warnings.Should().ContainSingle(w => w.Code == RagEmbeddingWarningCode.RateLimited);
            result.RetryAfter.Should().Be(TimeSpan.FromSeconds(600));
        }

        [Fact]
        public async Task ABatchWithTheSameTextTwiceReportsBothInputsOfTheSharedVectorAsync()
        {
            using var kit = new EmbeddingKit();
            var inputs = new List<RagEmbeddingInput>
                { new("a", "same text"), new("b", "same text"), new("c", "other text") };
            var reported = new List<string>();

            await kit.Client.EmbedAsync(inputs, (items, _) =>
            {
                reported.AddRange(items.Select(i => i.Key));

                return Task.CompletedTask;
            });

            reported.Should().BeEquivalentTo("a", "b", "c");
        }

        [Fact]
        public async Task
            ARetryAfterWithinTheCapIsStillWaitedOutByTheClientAndNothingIsReportedForTheFailedRequestAsync()
        {
            var engine = new FakeEmbeddingEngine();
            engine.Script = call =>
            {
                if (call.Number != 1)
                {
                    return null;
                }

                var limited = FakeEmbeddingEngine.Status(HttpStatusCode.TooManyRequests);
                limited.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(9));

                return limited;
            };

            using var kit = new EmbeddingKit(engine);
            var reported = 0;

            var result = await kit.Client.EmbedAsync(EmbeddingKit.Inputs(3), (items, _) =>
            {
                reported += items.Count;

                return Task.CompletedTask;
            });

            kit.Delays.Should().Equal(TimeSpan.FromSeconds(9));
            reported.Should().Be(3);
            result.RetryAfter.Should().BeNull();
        }
    }
}