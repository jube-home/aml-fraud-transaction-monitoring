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
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingCancellationTests
    {
        private static RagEmbeddingOptions Tune(RagEmbeddingOptions o, int batch = 1)
        {
            return new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, Concurrency = 1,
                BatchSize = batch
            };
        }

        [Fact]
        public async Task ATokenCancelledBeforeTheCallMakesNoRequestAndThrowsNothingAsync()
        {
            using var kit = new EmbeddingKit();
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            var result = await kit.EmbedAsync(EmbeddingKit.Inputs(5), source.Token);

            kit.Engine.CallCount.Should().Be(0);
            result.Cancelled.Should().BeTrue();
            result.Items.Should().OnlyContain(i => i.PendingReason == RagEmbeddingWarningCode.Cancelled);
        }

        [Fact]
        public async Task CancellingWhileARequestIsInFlightReturnsPromptlyWithEverythingPendingAsync()
        {
            using var source = new CancellationTokenSource();
            var engine = new FakeEmbeddingEngine
            {
                ScriptAsync = async (_, token) =>
                {
                    // ReSharper disable once AccessToDisposedClosure
                    await source.CancelAsync();
                    await Task.Delay(Timeout.Infinite, token);

                    return null;
                }
            };
            using var kit = new EmbeddingKit(engine, o => Tune(o, batch: 2));

            // ReSharper disable once MethodSupportsCancellation
            var result = await kit.EmbedAsync(EmbeddingKit.Inputs(6), source.Token).WaitAsync(TimeSpan.FromSeconds(20));

            result.Cancelled.Should().BeTrue();
            result.PendingCount.Should().Be(6);
            engine.CallCount.Should().Be(1);
        }

        [Fact]
        public async Task CancellingDuringARetryWaitStopsTheWaitAsync()
        {
            var engine = new FakeEmbeddingEngine
                { Script = _ => FakeEmbeddingEngine.Status(HttpStatusCode.TooManyRequests) };
            using var source = new CancellationTokenSource();
            using var http = new HttpClient(engine);
            var options = new RagEmbeddingOptions
            {
                Endpoint = "https://engine.test/v1", ApiKey = "k", Model = "m", Dimensions = 8, Concurrency = 1
            };
            var waits = 0;
            var client = new RagEmbeddingClient(http, options, delay: async (_, token) =>
            {
                waits++;
                // ReSharper disable once AccessToDisposedClosure
                await source.CancelAsync();
                await Task.Delay(Timeout.Infinite, token);
            });

            var result = await client.EmbedAsync(EmbeddingKit.Inputs(2), cancellationToken: source.Token)
                // ReSharper disable once MethodSupportsCancellation
                .WaitAsync(TimeSpan.FromSeconds(20));

            waits.Should().Be(1);
            engine.CallCount.Should().Be(1);
            result.Cancelled.Should().BeTrue();
            result.Items.Should().OnlyContain(i => i.PendingReason == RagEmbeddingWarningCode.Cancelled);
        }

        [Fact]
        public async Task WhatWasEmbeddedBeforeCancellationIsKeptAsync()
        {
            var engine = new FakeEmbeddingEngine();
            using var source = new CancellationTokenSource();
            using var kit = new EmbeddingKit(engine, o => Tune(o));
            engine.Script = call =>
            {
                if (call.Number == 4)
                {
#pragma warning disable AsyncFixer02
                    // ReSharper disable once AccessToDisposedClosure
                    source.Cancel();
#pragma warning restore AsyncFixer02
                }

                return null;
            };
            var inputs = EmbeddingKit.Inputs(10);

            var result = await kit.EmbedAsync(inputs, source.Token);

            result.Cancelled.Should().BeTrue();
            result.EmbeddedCount.Should().BeGreaterThanOrEqualTo(3);
            result.PendingCount.Should().BeGreaterThan(0);
            result.ShouldBeAlignedWith(inputs);
        }
    }
}