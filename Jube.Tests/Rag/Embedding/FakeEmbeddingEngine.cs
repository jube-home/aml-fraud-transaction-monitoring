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
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.Rag.Embedding
{
    public sealed class FakeEmbeddingEngine : HttpMessageHandler
    {
        private readonly ConcurrentQueue<FakeEngineCall> calls = new();

        private int current;

        private int maxConcurrent;

        private int number;

        public int Dimensions { get; init; } = 8;

        public bool Reverse { get; init; }

        public Func<FakeEngineCall, HttpResponseMessage?>? Script { get; set; }

        public Func<FakeEngineCall, CancellationToken, Task<HttpResponseMessage?>>? ScriptAsync { get; set; }

        public IReadOnlyList<FakeEngineCall> Calls => [.. calls.OrderBy(c => c.Number)];

        public int CallCount => calls.Count;

        public int MaxConcurrent => Volatile.Read(ref maxConcurrent);

        public static float[] VectorFor(string text, int dimensions = 8)
        {
            var vector = new float[dimensions];
            var hash = text.Aggregate(17, (current, c) => unchecked(current * 31 + c));

            for (var i = 0; i < dimensions; i++)
            {
                vector[i] = hash % 1000 / 1000f + i % 7 * 0.001f;
            }

            if (dimensions > 1)
            {
                vector[1] = text.Length;
            }

            return vector;
        }

        public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }

        public static HttpResponseMessage Status(HttpStatusCode status, string body = "")
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "text/plain")
            };
        }

        public HttpResponseMessage Ok(FakeEngineCall call, Func<string, float[]>? vectorFor = null)
        {
            vectorFor ??= t => VectorFor(t, Dimensions);

            var data = call.Inputs
                .Select((t, i) => new { index = i, embedding = vectorFor(t), @object = "embedding" })
                .ToList();

            if (Reverse)
            {
                data.Reverse();
            }

            return Json(JsonSerializer.Serialize(new { @object = "list", data, model = call.Model }));
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            string[] properties = [];
            string? model = null;
            string[] inputs = [];

            try
            {
                using var document = JsonDocument.Parse(body);
                properties = [.. document.RootElement.EnumerateObject().Select(p => p.Name)];
                model = document.RootElement.GetProperty("model").GetString();
                inputs = [.. document.RootElement.GetProperty("input").EnumerateArray().Select(e => e.GetString()!)];
            }
            // codeql[cs/empty-catch-block]
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
            }

            var call = new FakeEngineCall(
                Interlocked.Increment(ref number),
                request.RequestUri,
                request.Headers.Authorization?.ToString(),
                body,
                properties,
                model,
                inputs);

            calls.Enqueue(call);

            var now = Interlocked.Increment(ref current);

            int seen;
            while ((seen = Volatile.Read(ref maxConcurrent)) < now
                   && Interlocked.CompareExchange(ref maxConcurrent, now, seen) != seen)
            // codeql[cs/empty-block]
            {
            }

            try
            {
                HttpResponseMessage? scripted = null;

                if (ScriptAsync is not null)
                {
                    scripted = await ScriptAsync(call, cancellationToken);
                }
                else if (Script is not null)
                {
                    scripted = Script(call);
                }

                return scripted ?? Ok(call);
            }
            finally
            {
                Interlocked.Decrement(ref current);
            }
        }
    }
}