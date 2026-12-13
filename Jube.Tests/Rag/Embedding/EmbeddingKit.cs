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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jube.Rag.Embedding;
using Jube.Rag.Embedding.Models;

namespace Jube.Test.Rag.Embedding
{
    public sealed class EmbeddingKit : IDisposable
    {
        public const string Key = "sk-test-SECRET-key-0123456789";

        private readonly HttpClient http;

        public EmbeddingKit(
            FakeEmbeddingEngine? engine = null,
            Func<RagEmbeddingOptions, RagEmbeddingOptions>? adjust = null,
            bool configured = true,
            bool realTimers = false)
        {
            Engine = engine ?? new FakeEmbeddingEngine();
            Clock = new ManualTimeProvider { RealTimers = realTimers };
            Logger = new CapturingLogger();

            var options = new RagEmbeddingOptions
            {
                Endpoint = configured ? "https://engine.test/v1" : null,
                ApiKey = configured ? Key : null,
                Model = "bge-m3",
                Dimensions = 8,
                Concurrency = 1
            };

            Options = adjust?.Invoke(options) ?? options;
            http = new HttpClient(Engine);

            Client = new RagEmbeddingClient(http, Options, Logger, Clock, async (span, token) =>
            {
                token.ThrowIfCancellationRequested();
                Delays.Add(span);
                Clock.Advance(span);
                await Task.Yield();
            });
        }

        public FakeEmbeddingEngine Engine { get; }

        public ManualTimeProvider Clock { get; }

        public CapturingLogger Logger { get; }

        public RagEmbeddingOptions Options { get; }

        public RagEmbeddingClient Client { get; }

        public List<TimeSpan> Delays { get; } = [];

        public static List<RagEmbeddingInput> Inputs(int count, string prefix = "chunk")
        {
            return
            [
                .. Enumerable.Range(0, count)
                    .Select(i => new RagEmbeddingInput($"key-{i}", $"{prefix} text number {i}"))
            ];
        }

        public Task<RagEmbeddingResult> EmbedAsync(
            IReadOnlyList<RagEmbeddingInput> inputs, CancellationToken token = default)
        {
            return Client.EmbedAsync(inputs, cancellationToken: token);
        }

        public void Dispose()
        {
            http.Dispose();
        }
    }
}