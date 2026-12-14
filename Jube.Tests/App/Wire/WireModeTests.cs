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

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using Jube.Dto.Query.CaseKeyJournal;
using Jube.Dto.Query.WireSchema;
using MessagePack;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireModeTests
    {
        private static readonly List<WireSchemaRouteDto> plain =
            [new() { Method = "GET", Template = "a", Shape = "b" }];

        private static WireTypeRegistry Registry(WireMode mode)
        {
            var registry = new WireTypeRegistry(new WireOptions(mode));
            registry.Attach([]);

            return registry;
        }

        private static async Task<object> RespondAsync(WireMode mode, object endpointResult)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Accept = WireMediaType.MessagePack;

            var filter = new MessagePackResponseFilter(Registry(mode));

            return await filter.InvokeAsync(EndpointFilterInvocationContext.Create(context),
                _ => ValueTask.FromResult<object?>(endpointResult));
        }

        private static async Task<(DefaultHttpContext Context, bool Reached)> SendAsync(WireMode mode)
        {
            var body = MessagePackSerializer.Serialize(plain[0], WireSerializer.Options);
            var context = new DefaultHttpContext
            {
                Request =
                {
                    Method = "POST",
                    Body = new MemoryStream(body),
                    ContentLength = body.Length,
                    ContentType = WireMediaType.MessagePack
                }
            };

            context.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
                new EndpointMetadataCollection(new AcceptsMetadata(["application/json"], typeof(WireSchemaRouteDto))),
                "test"));

            var reached = false;
            var middleware = new MessagePackRequestMiddleware(_ =>
            {
                reached = true;

                return Task.CompletedTask;
            }, Registry(mode), Options.Create(new JsonOptions()));

            await middleware.InvokeAsync(context);

            return (context, reached);
        }

        [Fact]
        public async Task JsonModeNeverWritesMessagePackEvenWhenAskedAsync()
        {
            var rows = TypedResults.Ok(new CaseKeyJournalDto());

            (await RespondAsync(WireMode.Json, rows)).Should().BeSameAs(rows);
            (await RespondAsync(WireMode.Json, TypedResults.Ok(plain))).Should().NotBeOfType<MessagePackHttpResult>();
        }

        [Fact]
        public async Task MixedModeWritesMessagePackOnlyForResponsesThatCarryRowGridsAsync()
        {
            (await RespondAsync(WireMode.Mixed, TypedResults.Ok(new CaseKeyJournalDto())))
                .Should().BeOfType<MessagePackHttpResult>();
            (await RespondAsync(WireMode.Mixed, TypedResults.Ok(plain))).Should().NotBeOfType<MessagePackHttpResult>();
        }

        [Fact]
        public async Task MessagePackModeWritesMessagePackForEveryEncodableResponseAsync()
        {
            (await RespondAsync(WireMode.MessagePack, TypedResults.Ok(new CaseKeyJournalDto())))
                .Should().BeOfType<MessagePackHttpResult>();
            (await RespondAsync(WireMode.MessagePack, TypedResults.Ok(plain))).Should()
                .BeOfType<MessagePackHttpResult>();
        }

        [Theory]
        [InlineData(WireMode.Json)]
        [InlineData(WireMode.Mixed)]
        public async Task ARequestBodyInMessagePackIsRejectedBeforeItIsParsedUnlessTheModeIsMessagePackAsync(
            WireMode mode)
        {
            var (context, reached) = await SendAsync(mode);

            context.Response.StatusCode.Should().Be(StatusCodes.Status415UnsupportedMediaType);
            reached.Should().BeFalse();
        }

        [Fact]
        public async Task MessagePackModeAcceptsAMessagePackRequestBodyAsync()
        {
            var (context, reached) = await SendAsync(WireMode.MessagePack);

            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            reached.Should().BeTrue();
        }

        [Fact]
        public void TheSchemaNamesTheModeAndTheHashChangesWithItSoTheClientRefetchesAfterARestart()
        {
            var json = Registry(WireMode.Json).GetSchema();
            var mixed = Registry(WireMode.Mixed).GetSchema();

            json.ModeId.Should().Be((int)WireMode.Json);
            mixed.ModeId.Should().Be((int)WireMode.Mixed);
            json.Hash.Should().NotBe(mixed.Hash);
        }

        [Fact]
        public void ARegistryBuiltWithoutOptionsDefaultsToMessagePack()
        {
            new WireTypeRegistry().Mode.Should().Be(WireMode.MessagePack);
        }

        [Fact]
        public void OnlyTypesWhoseGraphContainsRowGridsCarryRows()
        {
            var registry = Registry(WireMode.Mixed);

            registry.CarriesRows(registry.ShapeOf(typeof(CaseKeyJournalDto))).Should().BeTrue();
            registry.CarriesRows(registry.ShapeOf(typeof(List<CaseKeyJournalDto>))).Should().BeTrue();
            registry.CarriesRows(registry.ShapeOf(typeof(WireSchemaRouteDto))).Should().BeFalse();
        }

        [Theory]
        [InlineData("Json", true, WireMode.Json)]
        [InlineData("mixed", true, WireMode.Mixed)]
        [InlineData("MESSAGEPACK", true, WireMode.MessagePack)]
        [InlineData("Protobuf", false, WireMode.Json)]
        [InlineData("7", false, WireMode.Json)]
        [InlineData("1", false, WireMode.Json)]
        [InlineData("", false, WireMode.Json)]
        public void OnlyTheThreeNamedModesParse(string value, bool valid, WireMode expected)
        {
            WireOptions.TryParse(value, out var mode).Should().Be(valid);

            if (valid)
            {
                mode.Should().Be(expected);
            }
        }
    }
}