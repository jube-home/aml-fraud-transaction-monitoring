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
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingWireTests
    {
        private static int FreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            return port;
        }

        private static RagEmbeddingOptions Options(int port)
        {
            return new RagEmbeddingOptions
            {
                Endpoint = $"http://127.0.0.1:{port}/v1",
                ApiKey = EmbeddingKit.Key,
                Model = "bge-m3",
                Dimensions = 8, Concurrency = 1,
                BaseDelay = TimeSpan.FromMilliseconds(1),
                MaxDelay = TimeSpan.FromMilliseconds(2),
                MaxTransportRetries = 2
            };
        }

        private static async Task<List<(string Path, string? Authorization, string Body)>> ServeAsync(
            int port, Func<HttpListenerContext, string, Task> respond, Func<Task> act)
        {
            var seen = new List<(string, string?, string)>();
            using var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            listener.Start();

            var loop = Task.Run(async () =>
            {
                // ReSharper disable once AccessToDisposedClosure
                while (listener.IsListening)
                {
                    HttpListenerContext context;

                    try
                    {
                        // ReSharper disable once AccessToDisposedClosure
                        context = await listener.GetContextAsync();
                    }
                    catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException
                                                   or InvalidOperationException)
                    {
                        return;
                    }

                    using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    var body = await reader.ReadToEndAsync();

                    lock (seen)
                    {
                        seen.Add((context.Request.Url!.AbsolutePath, context.Request.Headers["Authorization"], body));
                    }

                    await respond(context, body);
                    context.Response.Close();
                }
            });

            await act();
            listener.Stop();
            await loop;

            return seen;
        }

        [Fact]
        public async Task ARealRoundTripOverLoopbackSendsTheBearerKeyAndReadsTheVectorsAsync()
        {
            var port = FreePort();
            using var client = RagEmbeddingClient.Create(Options(port));
            var inputs = EmbeddingKit.Inputs(5);
            RagEmbeddingResult? result = null;

            var seen = await ServeAsync(port, async (context, body) =>
            {
                using var document = JsonDocument.Parse(body);
                var texts = document.RootElement.GetProperty("input").EnumerateArray().Select(e => e.GetString()!)
                    .ToArray();
                var data = texts.Select((t, i) => new { index = i, embedding = FakeEmbeddingEngine.VectorFor(t) })
                    .Reverse();
                var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { data }));
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(bytes);
            }, async () => result = await client.EmbedAsync(inputs));

            seen.Should().ContainSingle();
            seen[0].Path.Should().Be("/v1/embeddings");
            seen[0].Authorization.Should().Be($"Bearer {EmbeddingKit.Key}");
            result!.Complete.Should().BeTrue();
            result.ShouldBeAlignedWith(inputs);
        }

        [Fact]
        public async Task ARefusedConnectionIsAnOutcomeNotAnExceptionAsync()
        {
            using var client = RagEmbeddingClient.Create(Options(FreePort()));
            var inputs = EmbeddingKit.Inputs(3);

            var result = await client.EmbedAsync(inputs);

            result.PendingCount.Should().Be(3);
            result.Items.Should().OnlyContain(i => i.PendingReason == RagEmbeddingWarningCode.Unreachable);
            result.RequestCount.Should().Be(3);
        }

        [Fact]
        public async Task AnUnresolvableHostIsAnOutcomeNotAnExceptionAsync()
        {
            var options = new RagEmbeddingOptions
            {
                Endpoint = "https://no-such-host.invalid/v1", ApiKey = EmbeddingKit.Key, Model = "bge-m3",
                Dimensions = 8, Concurrency = 1,
                BaseDelay = TimeSpan.FromMilliseconds(1), MaxTransportRetries = 1
            };
            using var client = RagEmbeddingClient.Create(options);

            var result = await client.EmbedAsync(EmbeddingKit.Inputs(2));

            result.Items.Should().OnlyContain(i => i.PendingReason == RagEmbeddingWarningCode.Unreachable);
        }

        [Fact]
        public async Task ARejectedKeyOverTheWireIsReportedAndTheBodyTextIsNotCarriedAsync()
        {
            var port = FreePort();
            using var client = RagEmbeddingClient.Create(Options(port));
            RagEmbeddingResult? result = null;

            await ServeAsync(port, async (context, _) =>
            {
                context.Response.StatusCode = 401;
                await context.Response.OutputStream.WriteAsync("WIREBODYLEAK"u8.ToArray());
            }, async () => result = await client.EmbedAsync(EmbeddingKit.Inputs(2)));

            result!.Items.Should().OnlyContain(i => i.PendingReason == RagEmbeddingWarningCode.Unauthorized);
            result.Warnings.Single().Message.Should().NotContain("WIREBODYLEAK");
        }

        [Fact]
        public async Task ARedirectIsNotFollowedSoTheKeyGoesNowhereElseAsync()
        {
            var port = FreePort();
            var other = FreePort();
            using var client = RagEmbeddingClient.Create(Options(port));
            RagEmbeddingResult? result = null;
            List<(string Path, string? Authorization, string Body)>? elsewhere = null;

            var seen = await ServeAsync(port, (context, _) =>
            {
                context.Response.StatusCode = 302;
                context.Response.RedirectLocation = $"http://127.0.0.1:{other}/steal";

                return Task.CompletedTask;
            }, async () => elsewhere = await ServeAsync(other, (context, _) =>
            {
                context.Response.StatusCode = 200;

                return Task.CompletedTask;
            }, async () => result = await client.EmbedAsync(EmbeddingKit.Inputs(1))));

            seen.Should().HaveCount(1);
            elsewhere.Should().BeEmpty();
            result!.Items.Single().PendingReason.Should().Be(RagEmbeddingWarningCode.ClientError);
        }

        [Fact]
        public async Task ARequestThatTimesOutOverTheWireIsAnOutcomeAsync()
        {
            var port = FreePort();
            var options = new RagEmbeddingOptions
            {
                Endpoint = $"http://127.0.0.1:{port}/v1", ApiKey = EmbeddingKit.Key, Model = "bge-m3", Dimensions = 8,
                Concurrency = 1,
                BaseDelay = TimeSpan.FromMilliseconds(1), MaxTransportRetries = 1,
                RequestTimeout = TimeSpan.FromMilliseconds(150)
            };
            using var client = RagEmbeddingClient.Create(options);
            RagEmbeddingResult? result = null;

            await ServeAsync(port, async (_, _) => await Task.Delay(600),
                async () => result = await client.EmbedAsync(EmbeddingKit.Inputs(1)));

            result!.Items.Single().PendingReason.Should().Be(RagEmbeddingWarningCode.Timeout);
        }
    }
}