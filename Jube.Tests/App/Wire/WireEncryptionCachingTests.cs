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
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code.Waf;
using Jube.App.Endpoints.Query;
using Jube.App.Middlewares;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using Jube.Cache.Resp;
using Jube.Cache.Resp.Interfaces;
using Jube.Dto.Query.WireSchema;
using Jube.Test.App.Wire.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Waf;
using MessagePack;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireEncryptionCachingTests : IAsyncLifetime
    {
        private static readonly JsonSerializerOptions web = new(JsonSerializerDefaults.Web);

        private readonly RSA serverKey = RSA.Create(2048);
        private readonly WireEncryptionEndToEndFakeTime time = new();
        private readonly FakeHybridResilientRespDatabase resp = new();

        private WebApplication app = null!;
        private HttpClient client = null!;
        private WireCipher cipher = null!;

        public async Task InitializeAsync()
        {
            cipher = new WireCipher(Pem(serverKey.ExportPkcs8PrivateKeyPem()),
                Pem(serverKey.ExportSubjectPublicKeyInfoPem()));

            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["WafEnabled"] = "True",
                ["WafMaxInspectionMilliseconds"] = "10000"
            });
            var inspector = new WafInspector(WafTestRuleSets.SeededRegistry(), environment);

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton(new WireOptions(WireMode.MessagePack, cipher.PublicKey, WireCompression.Lz4));
            builder.Services.AddSingleton<WireTypeRegistry>();
            builder.Services.AddSingleton(cipher);
            builder.Services.AddSingleton<ICacheWireReplayRepository>(
                new CacheWireReplayRepository(resp, TestLog.NoOp));
            builder.Services.AddSingleton<TimeProvider>(time);
            builder.Services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, WireEncryptionEndToEndAllowEveryone>("Test", _ => { });
            builder.Services.AddAuthorization();

            app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseMiddleware<WireEncryptionMiddleware>();
            app.UseMiddleware<MessagePackRequestMiddleware>();
            app.Use((context, next) =>
                new WafMiddleware(_ => next(), inspector, environment, TestLog.NoOp).InvokeAsync(context));
            var wire = app.MapGroup(string.Empty)
                .AddEndpointFilter<MessagePackResponseFilter>()
                .AllowMessagePack(true);

            wire.MapWireSchemaEndpoints();

            var group = wire.MapGroup("/api/Rows").RequireAuthorization();

            group.MapGet("", () => TypedResults.Ok(Rows(1))).Produces<List<WireSchemaRouteDto>>();
            group.MapGet("Large", () => TypedResults.Ok(Rows(80))).Produces<List<WireSchemaRouteDto>>();
            group.MapPost("", (WireSchemaRouteDto body) => TypedResults.Ok(body)).Produces<WireSchemaRouteDto>();
            group.MapPost("Reject", (WireSchemaRouteDto _) => TypedResults.BadRequest(new { error = "nope" }));
            wire.MapGet("/api/Tagged", Tagged).RequireAuthorization().Produces<List<WireSchemaRouteDto>>();
            wire.MapGet("/api/Seen", Seen).RequireAuthorization();
            wire.MapGet("/api/Empty", (HttpContext context) =>
            {
                context.Response.Headers.ETag = "\"e\"";

                return TypedResults.Ok();
            }).RequireAuthorization();
            wire.MapGet("/api/Gone", (HttpContext context) =>
            {
                context.Response.Headers.ETag = "\"n\"";

                return TypedResults.NoContent();
            }).RequireAuthorization();

            app.Services.GetRequiredService<WireTypeRegistry>().Attach(((IEndpointRouteBuilder)app).DataSources);

            await app.StartAsync();

            client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public async Task DisposeAsync()
        {
            client.Dispose();
            cipher.Dispose();
            serverKey.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }

        private static List<WireSchemaRouteDto> Rows(int count)
        {
            return
            [
                .. Enumerable.Range(0, count)
                    .Select(i => new WireSchemaRouteDto { Method = "GET", Template = "row-" + i % 4, Shape = "s" })
            ];
        }

        private static IResult Tagged(HttpContext context)
        {
            context.Response.Headers.ETag = "\"t1\"";
            context.Response.Headers.CacheControl = "public, max-age=3600";
            context.Response.Headers.LastModified = "Wed, 01 Jan 2025 00:00:00 GMT";

            return context.Request.Headers.IfNoneMatch == "\"t1\""
                   || context.Request.Headers.ContainsKey("If-Modified-Since")
                ? TypedResults.StatusCode(StatusCodes.Status304NotModified)
                : TypedResults.Ok(Rows(1));
        }

        private static ContentHttpResult Seen(HttpContext context)
        {
            return TypedResults.Text(JsonSerializer.Serialize(new Dictionary<string, bool>
            {
                ["ifNoneMatch"] = context.Request.Headers.ContainsKey("If-None-Match"),
                ["ifModifiedSince"] = context.Request.Headers.ContainsKey("If-Modified-Since"),
                ["ifMatch"] = context.Request.Headers.ContainsKey("If-Match")
            }), "application/json");
        }

        private static string Pem(string pem)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(pem));
        }

        private static void IfNoneMatch(HttpRequestMessage request, string tag)
        {
            request.Headers.TryAddWithoutValidation("If-None-Match", tag);
        }

        private static void IfModifiedSince(HttpRequestMessage request)
        {
            request.Headers.TryAddWithoutValidation("If-Modified-Since", "Wed, 01 Jan 2025 00:00:00 GMT");
        }

        private static void Conditionals(HttpRequestMessage request)
        {
            IfNoneMatch(request, "\"t1\"");
            IfModifiedSince(request);
            request.Headers.TryAddWithoutValidation("If-Match", "\"t1\"");
        }

        private (Func<HttpRequestMessage> Request, WireEncryptionEndToEndEnvelope Envelope) Sealed(HttpMethod method,
            string path, string inner = WireMediaType.Json, byte[]? plaintext = null,
            Action<HttpRequestMessage>? headers = null, long? sentAt = null, byte[]? wrappedKey = null)
        {
            var key = RandomNumberGenerator.GetBytes(WireCipher.KeySize);
            var stamp = (sentAt ?? time.Now.ToUnixTimeMilliseconds()).ToString();
            var wrapped = wrappedKey ?? serverKey.Encrypt(key, RSAEncryptionPadding.OaepSHA256);
            var body = plaintext == null
                ? null
                : WireCipher.Seal(key, plaintext,
                    WireCipher.RequestAssociatedData(method.Method, path, stamp, inner));

            return (Build, new WireEncryptionEndToEndEnvelope(key, stamp, inner));

            HttpRequestMessage Build()
            {
                var request = new HttpRequestMessage(method, path);
                request.Headers.Add(WireMediaType.KeyHeader, Convert.ToBase64String(wrapped));
                request.Headers.Add(WireMediaType.TimeHeader, stamp);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(WireMediaType.MessagePack));
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json", 0.9));

                if (body != null)
                {
                    request.Headers.Add(WireMediaType.InnerHeader, inner);
                    request.Content = new ByteArrayContent(body);
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue(WireMediaType.Encrypted);
                }

                headers?.Invoke(request);

                return request;
            }
        }

        private static async Task<byte[]> OpenAsync(HttpResponseMessage response,
            WireEncryptionEndToEndEnvelope envelope)
        {
            response.Content.Headers.ContentType!.MediaType.Should().Be(WireMediaType.Encrypted);

            var inner = response.Headers.GetValues(WireMediaType.InnerHeader).Single();

            return WireCipher.Open(envelope.Key, await response.Content.ReadAsByteArrayAsync(),
                WireCipher.ResponseAssociatedData(envelope.Time, (int)response.StatusCode, inner));
        }

        private static string CacheControl(HttpResponseMessage response)
        {
            return response.Headers.CacheControl?.ToString() ?? string.Empty;
        }

        private static void ShouldBeSealedAndNeverStored(HttpResponseMessage response)
        {
            response.Content.Headers.ContentType!.MediaType.Should().Be(WireMediaType.Encrypted);
            CacheControl(response).Should().Be("no-store");
            response.Headers.ETag.Should().BeNull();
        }

        private static byte[] Packed(string template)
        {
            return MessagePackSerializer.Serialize(
                new WireSchemaRouteDto { Method = "POST", Template = template, Shape = "s" }, WireSerializer.Options);
        }

        private static List<WireSchemaRouteDto> Unpack(byte[] body)
        {
            return MessagePackSerializer.Deserialize<List<WireSchemaRouteDto>>(body, WireSerializer.Lz4Options);
        }

        private string Hash => app.Services.GetRequiredService<WireTypeRegistry>().Hash;

        [Fact]
        public async Task ASealedReadWithAMatchingTagIsServedInFullSealedAndUncacheableAsync()
        {
            var (request, envelope) = Sealed(HttpMethod.Get, "/api/Tagged",
                headers: r => IfNoneMatch(r, "\"t1\""));

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            ShouldBeSealedAndNeverStored(response);
            Unpack(await OpenAsync(response, envelope)).Should().ContainSingle();
        }

        [Fact]
        public async Task TheSameReadUnsealedIsAnswered304WithItsCacheHeadersAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Tagged");
            IfNoneMatch(request, "\"t1\"");

            var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.NotModified);
            response.Headers.ETag!.ToString().Should().Be("\"t1\"");
            response.Headers.CacheControl!.Public.Should().BeTrue();
            response.Headers.CacheControl.MaxAge.Should().Be(TimeSpan.FromHours(1));
        }

        [Fact]
        public async Task ASealedReadWithIfModifiedSinceIsServedInFullAsync()
        {
            var (request, envelope) = Sealed(HttpMethod.Get, "/api/Tagged", headers: IfModifiedSince);

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            ShouldBeSealedAndNeverStored(response);
            Unpack(await OpenAsync(response, envelope)).Should().ContainSingle();
        }

        [Fact]
        public async Task ASealedEndpointDoesNotSeeTheCacheConditionalsButStillSeesIfMatchAsync()
        {
            var (request, envelope) = Sealed(HttpMethod.Get, "/api/Seen", headers: Conditionals);

            var response = await client.SendAsync(request());
            var seen = JsonSerializer.Deserialize<Dictionary<string, bool>>(await OpenAsync(response, envelope), web)!;

            seen["ifNoneMatch"].Should().BeFalse();
            seen["ifModifiedSince"].Should().BeFalse();
            seen["ifMatch"].Should().BeTrue();
        }

        [Fact]
        public async Task AnUnsealedEndpointSeesAllThreeConditionalsAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Seen");
            Conditionals(request);

            var response = await client.SendAsync(request);
            var seen = JsonSerializer.Deserialize<Dictionary<string, bool>>(
                await response.Content.ReadAsStringAsync(), web)!;

            seen.Values.Should().HaveCount(3).And.OnlyContain(value => value);
        }

        [Fact]
        public async Task ASealedSchemaReadIgnoresItsTagAndIsNotStorableAsync()
        {
            var (request, envelope) = Sealed(HttpMethod.Get, "/api/WireSchema",
                headers: r => IfNoneMatch(r, $"\"{Hash}\""));

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            ShouldBeSealedAndNeverStored(response);
            (await OpenAsync(response, envelope)).Should().NotBeEmpty();
        }

        [Fact]
        public async Task ASealedReadKeepsItsShapeAndSchemaHeadersInClearAsync()
        {
            var (request, _) = Sealed(HttpMethod.Get, "/api/Rows");

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            ShouldBeSealedAndNeverStored(response);
            response.Headers.GetValues(WireMediaType.ShapeHeader).Single().Should()
                .Be(typeof(WireSchemaRouteDto).FullName + "[]");
            response.Headers.GetValues(WireMediaType.SchemaHeader).Single().Should().Be(Hash);
            response.Headers.GetValues(WireMediaType.InnerHeader).Single().Should().Be(WireMediaType.MessagePack);
        }

        [Fact]
        public async Task ASealedErrorIsNotStorableAsync()
        {
            var (request, envelope) = Sealed(HttpMethod.Post, "/api/Rows/Reject",
                WireMediaType.MessagePack, Packed("t"));

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            ShouldBeSealedAndNeverStored(response);
            Encoding.UTF8.GetString(await OpenAsync(response, envelope)).Should().Contain("nope");
        }

        [Fact]
        public async Task ASealedNoContentAnswerIsNotSealedAsync()
        {
            var (request, _) = Sealed(HttpMethod.Get, "/api/Gone");

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
            response.Content.Headers.ContentType.Should().BeNull();
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
        }

        [Fact]
        public async Task ASealedEmptySuccessPassesThroughUnsealedAsync()
        {
            var (request, _) = Sealed(HttpMethod.Get, "/api/Empty");

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
            response.Content.Headers.ContentType?.MediaType.Should().NotBe(WireMediaType.Encrypted);
        }

        private (Func<HttpRequestMessage> Request, WireEncryptionEndToEndEnvelope Envelope) SealedWrite(string hash)
        {
            return Sealed(HttpMethod.Post, "/api/Rows", WireMediaType.MessagePack, Packed("sealed-write"),
                r => r.Headers.Add(WireMediaType.SchemaHeader, hash));
        }

        [Fact]
        public async Task ASealedWriteForAnotherSchemaIsRefusedInClearNamingTheCurrentOneAsync()
        {
            var (request, _) = SealedWrite("stale");

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
            response.Headers.GetValues(WireMediaType.SchemaHeader).Single().Should().Be(Hash);
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
            response.Content.Headers.ContentType?.MediaType.Should().NotBe(WireMediaType.Encrypted);
        }

        [Fact]
        public async Task RepeatingARefusedEnvelopeIsRefusedAsAReplayAsync()
        {
            var (request, _) = SealedWrite("stale");

            (await client.SendAsync(request())).StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
            (await client.SendAsync(request())).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task AFreshEnvelopeWithTheRightHashAfterARefusalSucceedsAsync()
        {
            var (stale, _) = SealedWrite("stale");
            (await client.SendAsync(stale())).StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
            var (request, envelope) = SealedWrite(Hash);

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            ShouldBeSealedAndNeverStored(response);
            MessagePackSerializer.Deserialize<WireSchemaRouteDto>(await OpenAsync(response, envelope),
                WireSerializer.Lz4Options).Template.Should().Be("sealed-write");
        }

        [Fact]
        public async Task ABadTimeIsRejectedBeforeAnyConditionalIsHonouredAsync()
        {
            var (request, _) = Sealed(HttpMethod.Get, "/api/Tagged", headers: r => IfNoneMatch(r, "\"t1\""),
                sentAt: 1);

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            response.Headers.ETag.Should().BeNull();
        }

        [Fact]
        public async Task AnInvalidWrappedKeyIsRejectedBeforeAnyConditionalIsHonouredAsync()
        {
            var (request, _) = Sealed(HttpMethod.Get, "/api/Tagged", headers: r => IfNoneMatch(r, "\"t1\""),
                wrappedKey: RandomNumberGenerator.GetBytes(256));

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
            response.Headers.ETag.Should().BeNull();
        }

        [Fact]
        public async Task ALargeSealedReadWithATagIsCompressedSealedAndUncacheableAsync()
        {
            var (request, envelope) = Sealed(HttpMethod.Get, "/api/Rows/Large",
                headers: r => IfNoneMatch(r, "anything"));

            var response = await client.SendAsync(request());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            ShouldBeSealedAndNeverStored(response);
            response.Headers.GetValues(WireMediaType.CompressionHeader).Single().Should().Be("lz4");

            var plain = await OpenAsync(response, envelope);

            WireSerializer.IsLz4Block(plain).Should().BeTrue();
            Unpack(plain).Should().HaveCount(80);
        }
    }
}