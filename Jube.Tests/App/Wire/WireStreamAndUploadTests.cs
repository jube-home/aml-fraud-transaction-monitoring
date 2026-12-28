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
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using Jube.Cache.Resp;
using Jube.Cache.Resp.Interfaces;
using Jube.Dto.Query.WireSchema;
using Jube.Test.App.Wire.Models;
using Jube.Test.Infrastructure;
using MessagePack;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireStreamAndUploadTests : IAsyncLifetime
    {
        private const string Events = "data: one\n\ndata: two\n\ndata: three\n\n";

        private static readonly byte[] download = [.. "a,b\n1,2\n"u8];

        private readonly RSA serverKey = RSA.Create(2048);
        private readonly WireEncryptionEndToEndFakeTime time = new();
        private readonly SemaphoreSlim firstSent = new(0);
        private readonly SemaphoreSlim release = new(0);
        private readonly CancellationTokenSource guard = new(TimeSpan.FromSeconds(60));

        private WebApplication app = null!;
        private HttpClient client = null!;
        private WireCipher cipher = null!;

        public async Task InitializeAsync()
        {
            cipher = new WireCipher(Pem(serverKey.ExportPkcs8PrivateKeyPem()),
                Pem(serverKey.ExportSubjectPublicKeyInfoPem()));

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton(new WireOptions(WireMode.MessagePack, cipher.PublicKey));
            builder.Services.AddSingleton<WireTypeRegistry>();
            builder.Services.AddSingleton(cipher);
            builder.Services.AddSingleton<ICacheWireReplayRepository>(
                new CacheWireReplayRepository(new FakeHybridResilientRespDatabase(), TestLog.NoOp));
            builder.Services.AddSingleton<TimeProvider>(time);
            builder.Services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, WireEncryptionEndToEndAllowEveryone>("Test", _ => { });
            builder.Services.AddAuthorization();
            builder.Services.AddAntiforgery();

            app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseMiddleware<WireEncryptionMiddleware>();
            app.UseMiddleware<MessagePackRequestMiddleware>();
            app.UseAntiforgery();
            var wire = app.MapGroup(string.Empty)
                .AddEndpointFilter<MessagePackResponseFilter>()
                .AllowMessagePack(true);

            wire.MapPost("/api/Upload", (IFormFile file) => Results.Text($"{file.FileName}:{file.Length}",
                "text/plain")).RequireAuthorization().DisableAntiforgery();
            wire.MapGet("/api/Download", () => Results.File(download, "text/csv", "a.csv")).RequireAuthorization();
            wire.MapGet("/api/Events", WriteEventsAsync).RequireAuthorization();
            wire.MapPost("/api/Text", ([FromBody] string body) => Results.Text(body)).RequireAuthorization();
            wire.MapPost("/api/Rows", (WireSchemaRouteDto body) => TypedResults.Ok(body))
                .RequireAuthorization()
                .Produces<WireSchemaRouteDto>();

            app.Services.GetRequiredService<WireTypeRegistry>().Attach(((IEndpointRouteBuilder)app).DataSources);

            await app.StartAsync();

            client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public async Task DisposeAsync()
        {
            release.Release();
            client.Dispose();
            cipher.Dispose();
            serverKey.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
            firstSent.Dispose();
            release.Dispose();
            guard.Dispose();
        }

        private async Task WriteEventsAsync(HttpContext context)
        {
            context.Response.ContentType = "text/event-stream";
            await context.Response.WriteAsync("data: one\n\n");
            await context.Response.Body.FlushAsync();
            firstSent.Release();
            await release.WaitAsync(guard.Token);
            await context.Response.WriteAsync("data: two\n\ndata: three\n\n");
        }

        private static string Pem(string pem)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(pem));
        }

        private string Hash => app.Services.GetRequiredService<WireTypeRegistry>().Hash;

        private (HttpRequestMessage Request, WireEncryptionEndToEndEnvelope Envelope) Keyed(string path)
        {
            var key = RandomNumberGenerator.GetBytes(WireCipher.KeySize);
            var stamp = time.Now.ToUnixTimeMilliseconds().ToString();
            // codeql[cs/local-not-disposed]
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add(WireMediaType.KeyHeader,
                Convert.ToBase64String(serverKey.Encrypt(key, RSAEncryptionPadding.OaepSHA256)));
            request.Headers.Add(WireMediaType.TimeHeader, stamp);

            return (request, new WireEncryptionEndToEndEnvelope(key, stamp, string.Empty));
        }

        private static async Task<byte[]> OpenAsync(HttpResponseMessage response,
            WireEncryptionEndToEndEnvelope envelope)
        {
            response.Content.Headers.ContentType!.MediaType.Should().Be(WireMediaType.Encrypted);

            var inner = response.Headers.GetValues(WireMediaType.InnerHeader).Single();

            return WireCipher.Open(envelope.Key, await response.Content.ReadAsByteArrayAsync(),
                WireCipher.ResponseAssociatedData(envelope.Time, (int)response.StatusCode, inner));
        }

        private static HttpRequestMessage Upload(string? accept = null, string? schema = null)
        {
            var file = new ByteArrayContent(download);
            file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Upload")
            {
                Content = new MultipartFormDataContent { { file, "file", "a.csv" } }
            };

            if (accept != null)
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
            }

            if (schema != null)
            {
                request.Headers.Add(WireMediaType.SchemaHeader, schema);
            }

            return request;
        }

        private static ByteArrayContent PackedContent(byte[]? bytes = null)
        {
            var content = new ByteArrayContent(bytes ?? MessagePackSerializer.Serialize(
                new WireSchemaRouteDto { Method = "POST", Template = "t", Shape = "s" }, WireSerializer.Options));
            content.Headers.ContentType = new MediaTypeHeaderValue(WireMediaType.MessagePack);

            return content;
        }

        [Fact]
        public async Task AnUploadIsNotSubjectToTheSchemaCheckAsync()
        {
            var response = await client.SendAsync(Upload(schema: "stale"));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task AnUploadAskingForMessagePackIsBoundAndAnsweredAsTheEndpointWroteItAsync()
        {
            var response = await client.SendAsync(Upload(WireMediaType.MessagePack));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
            (await response.Content.ReadAsStringAsync()).Should().Be($"a.csv:{download.Length}");
        }

        [Fact]
        public async Task ADownloadAskingForMessagePackIsLeftAloneAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Download");
            request.Headers.TryAddWithoutValidation("Accept", "application/x-msgpack, */*");

            var response = await client.SendAsync(request);

            response.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
            response.Content.Headers.ContentDisposition.Should().NotBeNull();
            response.Headers.Contains(WireMediaType.ShapeHeader).Should().BeFalse();
            (await response.Content.ReadAsByteArrayAsync()).Should().Equal(download);
        }

        [Fact]
        public async Task ASealedDownloadOpensToTheSameBytesAndKeepsItsFileNameAsync()
        {
            var (request, envelope) = Keyed("/api/Download");

            var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.GetValues(WireMediaType.InnerHeader).Single().Should().Be("text/csv");
            response.Content.Headers.ContentDisposition!.FileName.Should().Be("a.csv");
            response.Headers.CacheControl!.NoStore.Should().BeTrue();
            (await OpenAsync(response, envelope)).Should().Equal(download);
        }

        [Fact]
        public async Task AnEventStreamDeliversItsFirstEventBeforeItEndsAsync()
        {
            var response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead,
                guard.Token);

            response.Content.Headers.ContentType!.MediaType.Should().Be("text/event-stream");

            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(guard.Token));

            (await reader.ReadLineAsync(guard.Token)).Should().Be("data: one");
            release.Release();
            (await reader.ReadToEndAsync(guard.Token)).Should().Contain("data: three");
        }

        [Fact]
        public async Task ASealedEventStreamArrivesWholeAfterItEndsAsync()
        {
            var (request, envelope) = Keyed("/api/Events");

            var pending = client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, guard.Token);
            await firstSent.WaitAsync(guard.Token);

            pending.IsCompleted.Should().BeFalse();
            release.Release();

            Encoding.UTF8.GetString(await OpenAsync(await pending, envelope)).Should().Be(Events);
        }

        [Fact]
        public async Task APackedBodyToAnEndpointThatTakesNoJsonIsRefusedAs415Async()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/Upload") { Content = PackedContent() };
            request.Headers.Add(WireMediaType.SchemaHeader, Hash);

            var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        }

        [Theory]
        [InlineData("/api/Rows")]
        [InlineData("/api/Text")]
        public async Task ASealedContentTypeWithoutAKeyIsNotOpenedAndAnswers415Async(string path)
        {
            using var content = new ByteArrayContent(RandomNumberGenerator.GetBytes(64));
            content.Headers.ContentType = new MediaTypeHeaderValue(WireMediaType.Encrypted);

            var response = await client.PostAsync(path, content);

            response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        }

        [Fact]
        public async Task AStaleSchemaWinsOverACompressedPackedBodyAsync()
        {
            using var compressed = new MemoryStream();

            await using (var gzip = new GZipStream(compressed, CompressionLevel.Fastest, true))
            {
                await gzip.WriteAsync(await PackedContent().ReadAsByteArrayAsync());
            }

            var content = PackedContent(compressed.ToArray());
            content.Headers.ContentEncoding.Add("gzip");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/Rows") { Content = content };
            request.Headers.Add(WireMediaType.SchemaHeader, "stale");

            var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
        }
    }
}