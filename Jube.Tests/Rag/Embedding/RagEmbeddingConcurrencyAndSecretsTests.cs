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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingConcurrencyAndSecretsTests
    {
        private static RagEmbeddingOptions Tune(RagEmbeddingOptions o, int batch, int concurrency)
        {
            return new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, BatchSize = batch,
                Concurrency = concurrency
            };
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        [InlineData(8)]
        public async Task NoMoreRequestsAreInFlightThanTheConcurrencyLimitAndTheLimitIsReachedAsync(int limit)
        {
            var engine = new FakeEmbeddingEngine();
            var arrived = 0;
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            engine.ScriptAsync = async (_, token) =>
            {
                if (Interlocked.Increment(ref arrived) == limit)
                {
                    gate.TrySetResult();
                }

                await gate.Task.WaitAsync(TimeSpan.FromSeconds(20), token);

                return null;
            };
            using var kit = new EmbeddingKit(engine, o => Tune(o, 1, limit));
            var inputs = EmbeddingKit.Inputs(limit * 4);

            var result = await kit.EmbedAsync(inputs);

            engine.MaxConcurrent.Should().Be(limit);
            engine.CallCount.Should().Be(limit * 4);
            result.ShouldBeAlignedWith(inputs);
        }

        [Fact]
        public async Task ASplitDoesNotExceedTheLimitEitherAsync()
        {
            var engine = new FakeEmbeddingEngine
            {
                Script = call =>
                    call.Inputs.Length > 1 ? FakeEmbeddingEngine.Status(HttpStatusCode.InternalServerError) : null
            };
            using var kit = new EmbeddingKit(engine, o => Tune(o, 16, 2));
            var inputs = EmbeddingKit.Inputs(64);

            var result = await kit.EmbedAsync(inputs);

            engine.MaxConcurrent.Should().BeLessThanOrEqualTo(2);
            result.Complete.Should().BeTrue();
            result.ShouldBeAlignedWith(inputs);
        }

        [Fact]
        public async Task TheSameResponsesGiveTheSameOutcomeEveryTimeAsync()
        {
            var inputs = EmbeddingKit.Inputs(40);
            var outcomes = new List<string>();

            for (var run = 0; run < 3; run++)
            {
                var engine = Engine();
                using var kit = new EmbeddingKit(engine, o => Tune(o, 8, 1));

                var result = await kit.EmbedAsync(inputs);

                outcomes.Add(string.Join("|",
                                 result.Items.Select(i => $"{i.Key}:{i.State}:{i.PendingReason}:{i.Vector?.Sum()}"))
                             + $"#{engine.CallCount}#{string.Join(",", result.Warnings.Select(w => $"{w.Code}={w.Count}"))}"
                             + $"#{string.Join(",", kit.Delays)}");
            }

            outcomes.Distinct().Should().HaveCount(1);

            return;

            static FakeEmbeddingEngine Engine()
            {
                return new FakeEmbeddingEngine
                {
                    Script = call => call.Number % 4 == 0 || call.Inputs.Any(i => i.Contains("number 13"))
                        ? FakeEmbeddingEngine.Status(HttpStatusCode.InternalServerError)
                        : null
                };
            }
        }

        [Fact]
        public async Task TheKeyAppearsInNoLogLineWarningOrItemWhateverGoesWrongAsync()
        {
            var scenarios = new[]
            {
                () => new FakeEmbeddingEngine
                {
                    Script = _ =>
                        FakeEmbeddingEngine.Status(HttpStatusCode.Unauthorized,
                            $"invalid key {EmbeddingKit.Key} BODYLEAK")
                },
                () => new FakeEmbeddingEngine
                {
                    Script = _ =>
                        FakeEmbeddingEngine.Status(HttpStatusCode.InternalServerError, $"{EmbeddingKit.Key} BODYLEAK")
                },
                () => new FakeEmbeddingEngine
                {
                    Script = _ =>
                        FakeEmbeddingEngine.Status(HttpStatusCode.TooManyRequests, $"{EmbeddingKit.Key} BODYLEAK")
                },
                () => new FakeEmbeddingEngine
                {
                    Script = _ => FakeEmbeddingEngine.Status(HttpStatusCode.BadRequest, $"{EmbeddingKit.Key} BODYLEAK")
                },
                () => new FakeEmbeddingEngine
                    { Script = _ => FakeEmbeddingEngine.Json($"{{\"error\":\"{EmbeddingKit.Key} BODYLEAK\"") },
                () => new FakeEmbeddingEngine
                    { Script = _ => throw new HttpRequestException($"failed with {EmbeddingKit.Key} BODYLEAK") },
                () => new FakeEmbeddingEngine
                    { Script = _ => throw new InvalidOperationException($"{EmbeddingKit.Key} BODYLEAK") },
                () => new FakeEmbeddingEngine()
            };

            foreach (var scenario in scenarios)
            {
                using var kit = new EmbeddingKit(scenario(), o => Tune(o, 4, 2));

                var result = await kit.EmbedAsync(EmbeddingKit.Inputs(9));

                var everything = string.Join("\n", kit.Logger.Lines)
                                 + string.Join("\n", result.Warnings.Select(w => $"{w.Code} {w.Message} {w.Count}"))
                                 + string.Join("\n", result.Items.Select(i => $"{i.Key} {i.State} {i.PendingReason}"))
                                 + kit.Options;

                everything.Should().NotContain(EmbeddingKit.Key);
                everything.Should().NotContain("SECRET");
                everything.Should().NotContain("BODYLEAK");
                everything.Should().NotContain("Bearer");
            }
        }

        [Fact]
        public async Task TheKeyIsNotInTheLogsWhenNoSettingsAreGivenAsync()
        {
            using var kit = new EmbeddingKit(configured: false);

            await kit.EmbedAsync(EmbeddingKit.Inputs(3));

            string.Join("\n", kit.Logger.Lines).Should().NotContain(EmbeddingKit.Key);
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 1)]
        [InlineData(3, 1)]
        [InlineData(4, 1)]
        [InlineData(5, 1)]
        [InlineData(6, 1)]
        [InlineData(7, 1)]
        [InlineData(8, 1)]
        [InlineData(9, 4)]
        [InlineData(10, 4)]
        [InlineData(11, 4)]
        [InlineData(12, 4)]
        public async Task WhateverTheEngineDoesNoTextEverReceivesAnotherTextsVectorAndNothingThrowsAsync(int seed,
            int concurrency)
        {
            var random = new Random(seed);
            var sync = new object();
            var engine = new FakeEmbeddingEngine { Reverse = seed % 2 == 0 };
            engine.Script = call =>
            {
                int roll;

                lock (sync)
                {
                    roll = random.Next(12);
                }

                return roll switch
                {
                    0 => FakeEmbeddingEngine.Status(HttpStatusCode.InternalServerError),
                    1 => FakeEmbeddingEngine.Status(HttpStatusCode.TooManyRequests),
                    2 => FakeEmbeddingEngine.Json("{\"data\":[]}"),
                    3 => FakeEmbeddingEngine.Json("garbage"),
                    4 => throw new HttpRequestException("reset"),
                    5 => engine.Ok(call,
                        t => t.Contains("number 3")
                            ? FakeEmbeddingEngine.VectorFor(t, 3)
                            : FakeEmbeddingEngine.VectorFor(t)),
                    _ => null
                };
            };
            using var kit = new EmbeddingKit(engine, o => new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, BatchSize = 7,
                Concurrency = concurrency, MaxConsecutiveFailures = 0
            });
            var inputs = EmbeddingKit.Inputs(60);

            var result = await kit.EmbedAsync(inputs);

            result.Items.Should().HaveCount(60);
            result.Items.Select(i => i.Key).Should().Equal(inputs.Select(i => i.Key));
            result.Warnings.Sum(w => w.Count).Should().Be(result.PendingCount);

            result.ShouldBeAlignedWith(inputs);
        }
    }
}