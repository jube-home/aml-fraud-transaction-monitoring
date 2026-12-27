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

using System.Security.Claims;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code.Waf;
using Jube.App.Middlewares;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using Jube.Dto.Query.WireSchema;
using Jube.Test.App.Wire.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Waf;
using MessagePack;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireSchemaRefusalTests
    {
        private readonly WireTypeRegistry registry = new();

        private static byte[] Body(string template = "x")
        {
            return MessagePackSerializer.Serialize(
                new WireSchemaRouteDto { Method = "GET", Template = template, Shape = "x" }, WireSerializer.Options);
        }

        private static DefaultHttpContext Context(byte[] body, string contentType = WireMediaType.MessagePack,
            bool takesBody = true)
        {
            var context = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity("Test")),
                Request =
                {
                    Method = "POST",
                    Path = "/api/Test",
                    Body = new MemoryStream(body),
                    ContentLength = body.Length,
                    ContentType = contentType
                },
                Response =
                {
                    Body = new MemoryStream()
                }
            };

            var metadata = takesBody
                ? new EndpointMetadataCollection(new AcceptsMetadata(["application/json"],
                    typeof(WireSchemaRouteDto)))
                : new EndpointMetadataCollection();

            context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, metadata, "test"));

            return context;
        }

        private static MessagePackRequestMiddleware Transcoder(WireTypeRegistry over, RequestDelegate next)
        {
            return new MessagePackRequestMiddleware(next, over, Options.Create(new JsonOptions()));
        }

        private async Task<(DefaultHttpContext Context, bool Reached)> InvokeAsync(DefaultHttpContext context,
            string? sent, WireTypeRegistry? over = null)
        {
            var reached = false;

            if (sent != null)
            {
                context.Request.Headers[WireMediaType.SchemaHeader] = sent;
            }

            await Transcoder(over ?? registry, _ =>
            {
                reached = true;

                return Task.CompletedTask;
            }).InvokeAsync(context);

            return (context, reached);
        }

        private static string Answered(DefaultHttpContext context)
        {
            return context.Response.Headers[WireMediaType.SchemaHeader].ToString();
        }

        [Fact]
        public async Task AStaleHashIsAnswered412NamingTheCurrentOneWithNoBodyAsync()
        {
            var (context, reached) = await InvokeAsync(Context(Body()), "stale");

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            Answered(context).Should().Be(registry.Hash);
            context.Response.Body.Length.Should().Be(0);
            reached.Should().BeFalse();
        }

        [Fact]
        public async Task TheCurrentHashIsDecodedAndHandedOnAsJsonAsync()
        {
            var (context, reached) = await InvokeAsync(Context(Body()), registry.Hash);

            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            reached.Should().BeTrue();
            context.Request.ContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task APackedBodyWithNoSchemaHeaderIsStillDecodedAsync()
        {
            var (context, reached) = await InvokeAsync(Context(Body()), null);

            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            reached.Should().BeTrue();
        }

        [Fact]
        public async Task TheHashIsComparedOrdinallySoItsLowerCaseFormIsRefusedAsync()
        {
            var (context, reached) = await InvokeAsync(Context(Body()), registry.Hash.ToLowerInvariant());

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            reached.Should().BeFalse();
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AHashWithSurroundingSpaceIsRefusedAsync(bool trailing)
        {
            var sent = trailing ? registry.Hash + " " : " " + registry.Hash;

            var (context, reached) = await InvokeAsync(Context(Body()), sent);

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            reached.Should().BeFalse();
        }

        [Fact]
        public async Task TheRightHashSentTwiceIsRefusedAsync()
        {
            var context = Context(Body());
            context.Request.Headers.Append(WireMediaType.SchemaHeader, registry.Hash);
            context.Request.Headers.Append(WireMediaType.SchemaHeader, registry.Hash);

            var (_, reached) = await InvokeAsync(context, null);

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            reached.Should().BeFalse();
        }

        public static IEnumerable<object[]> HostileValues()
        {
            yield return ["\r\nSet-Cookie: x=1"];
            yield return [new string('a', 8192)];
            yield return ["<script>"];
            yield return ["\u00e9"];
            yield return ["*"];
        }

        [Theory]
        [MemberData(nameof(HostileValues))]
        public async Task AHostileHashIsRefusedAndNeverReflectedAsync(string sent)
        {
            var (context, reached) = await InvokeAsync(Context(Body()), sent);

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            reached.Should().BeFalse();
            context.Response.Headers.Select(header => header.Value.ToString())
                .Should().NotContain(value => value.Contains(sent));
            Answered(context).Should().Be(registry.Hash);
        }

        [Fact]
        public async Task TheBodyOfARefusedRequestIsNotReadAsync()
        {
            var context = Context(Body());
            context.Request.Body = new WireSchemaRefusalUnreadableStream();

            var (_, reached) = await InvokeAsync(context, "stale");

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            reached.Should().BeFalse();
        }

        [Fact]
        public async Task AStaleHashWinsOverGarbageBytesAsync()
        {
            var (context, _) = await InvokeAsync(Context([0xC1]), "stale");

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
        }

        [Fact]
        public async Task AStaleHashWinsOverAnEndpointThatTakesNoBodyAsync()
        {
            var (context, _) = await InvokeAsync(Context(Body(), takesBody: false), "stale");

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
        }

        [Theory]
        [InlineData(WireMode.Json)]
        [InlineData(WireMode.Mixed)]
        public async Task AServerNotInMessagePackModeAnswers415WithoutNamingItsSchemaAsync(WireMode mode)
        {
            var (context, reached) = await InvokeAsync(Context(Body()), "stale",
                new WireTypeRegistry(new WireOptions(mode)));

            context.Response.StatusCode.Should().Be(StatusCodes.Status415UnsupportedMediaType);
            context.Response.Headers.ContainsKey(WireMediaType.SchemaHeader).Should().BeFalse();
            reached.Should().BeFalse();
        }

        [Fact]
        public async Task AJsonBodyIsNotSubjectToTheSchemaCheckAsync()
        {
            const string json = "{\"template\":\"a\"}";
            var context = Context(Encoding.UTF8.GetBytes(json), "application/json");

            var (_, reached) = await InvokeAsync(context, "stale");

            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            reached.Should().BeTrue();
            using var reader = new StreamReader(context.Request.Body);

            (await reader.ReadToEndAsync()).Should().Be(json);
        }

        [Fact]
        public async Task AContentTypeWithParametersIsStillCheckedAsync()
        {
            var (context, _) = await InvokeAsync(Context(Body(), WireMediaType.MessagePack + "; charset=utf-8"),
                "stale");

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
        }

        [Fact]
        public async Task ARefusedRequestNeverReachesTheWafAsync()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["WafEnabled"] = "True",
                ["WafMaxInspectionMilliseconds"] = "10000"
            });
            var waf = new WafMiddleware(_ => Task.CompletedTask,
                new WafInspector(WafTestRuleSets.SeededRegistry(), environment), environment, TestLog.NoOp);
            var calls = 0;
            var context = Context(Body("<script>alert(1)</script>"));
            context.Request.Headers[WireMediaType.SchemaHeader] = "stale";

            await Transcoder(registry, inner =>
            {
                calls++;

                return waf.InvokeAsync(inner);
            }).InvokeAsync(context);

            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            calls.Should().Be(0);
        }

        [Fact]
        public async Task AHashFromADifferentlyConfiguredServerIsAnsweredWithThisServersOwnAsync()
        {
            var other = new WireTypeRegistry(new WireOptions(WireMode.MessagePack, generatedDecoders: false));

            var (context, reached) = await InvokeAsync(Context(Body()), registry.Hash, other);

            other.Hash.Should().NotBe(registry.Hash);
            context.Response.StatusCode.Should().Be(StatusCodes.Status412PreconditionFailed);
            Answered(context).Should().Be(other.Hash);
            reached.Should().BeFalse();
        }

        [Fact]
        public async Task TheHashIsStableAcrossCallsOnOneRegistryAsync()
        {
            var hash = registry.Hash;

            var (first, firstReached) = await InvokeAsync(Context(Body()), hash);
            var (second, secondReached) = await InvokeAsync(Context(Body()), hash);

            first.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            second.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            firstReached.Should().BeTrue();
            secondReached.Should().BeTrue();
        }
    }
}