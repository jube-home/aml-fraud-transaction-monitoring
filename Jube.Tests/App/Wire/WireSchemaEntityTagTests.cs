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

using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using Jube.Dto.Query.WireSchema;
using Jube.Test.App.Wire.Models;
using MessagePack;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireSchemaEntityTagTests : IAsyncLifetime
    {
        private static readonly JsonSerializerOptions web = new(JsonSerializerDefaults.Web);

        private WireNode node = null!;

        public async Task InitializeAsync()
        {
            node = await WireNode.StartAsync(new WireOptions(WireMode.MessagePack));
        }

        public async Task DisposeAsync()
        {
            await node.DisposeAsync();
        }

        private string Tag => $"\"{node.Hash}\"";

        private Task<HttpResponseMessage> GetAsync(string? ifNoneMatch = null, string? accept = null)
        {
            // codeql[cs/local-not-disposed]
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/WireSchema");

            if (ifNoneMatch != null)
            {
                request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
            }

            if (accept != null)
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
            }

            return node.Client.SendAsync(request);
        }

        private static async Task<WireSchemaDto> SchemaAsync(HttpResponseMessage response)
        {
            return JsonSerializer.Deserialize<WireSchemaDto>(await response.Content.ReadAsStringAsync(), web)!;
        }

        [Fact]
        public async Task TheTagIsTheQuotedSchemaHashAndTheResponseMustBeRevalidatedAsync()
        {
            var response = await GetAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.ETag!.ToString().Should().Be($"\"{(await SchemaAsync(response)).Hash}\"");
            response.Headers.CacheControl!.Private.Should().BeTrue();
            response.Headers.CacheControl.NoCache.Should().BeTrue();
        }

        [Fact]
        public async Task TheSchemaHashIsTheOneAMessagePackResponseNamesAsync()
        {
            var schema = await SchemaAsync(await GetAsync(accept: "application/json"));
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Rows");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(WireMediaType.MessagePack));

            var rows = await node.Client.SendAsync(request);

            rows.Headers.GetValues(WireMediaType.SchemaHeader).Single().Should().Be(schema.Hash);
        }

        [Fact]
        public async Task TheExactTagIsAnswered304WithoutABodyAsync()
        {
            var response = await GetAsync(Tag);

            response.StatusCode.Should().Be(HttpStatusCode.NotModified);
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
            response.Headers.ETag!.ToString().Should().Be(Tag);
            response.Headers.CacheControl!.NoCache.Should().BeTrue();
        }

        [Fact]
        public async Task AnotherTagGetsTheSchemaAsync()
        {
            (await GetAsync("\"other\"")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task TheUnquotedHashIsNotTheTagAsync()
        {
            (await GetAsync(node.Hash)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task TwoReadsGiveTheSameTagAndTheSameBytesAsync()
        {
            var first = await GetAsync();
            var second = await GetAsync();

            second.Headers.ETag!.ToString().Should().Be(first.Headers.ETag!.ToString());
            (await second.Content.ReadAsByteArrayAsync()).Should().Equal(await first.Content.ReadAsByteArrayAsync());
        }

        [Fact]
        public async Task TheWeakFormOfTheTagIsAnswered304Async()
        {
            (await GetAsync("W/" + Tag)).StatusCode.Should().Be(HttpStatusCode.NotModified);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AListOfTagsOrAStarThatMatchesIsAnswered304Async(bool list)
        {
            (await GetAsync(list ? "\"x\", " + Tag : "*")).StatusCode.Should().Be(HttpStatusCode.NotModified);
        }

        [Fact]
        public async Task TheBodyCarriesTheRoutesTheTypesAndTheWireSettingsAsync()
        {
            var schema = await SchemaAsync(await GetAsync());

            schema.Routes.Select(route => (route.Method, route.Template)).Should()
                .Contain([("POST", "api/Rows"), ("PUT", "api/Rows/{id:int}")]);
            schema.Types.Should().ContainKey(typeof(WireSchemaRouteDto).FullName!);
            schema.ModeId.Should().Be((int)WireMode.MessagePack);
            schema.Encryption.Should().BeFalse();
            schema.EncryptionPublicKey.Should().BeEmpty();
        }

        [Fact]
        public async Task AMessagePackRequestForTheSchemaKeepsTheSameTagAsync()
        {
            var response = await GetAsync(accept: WireMediaType.MessagePack);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.ETag!.ToString().Should().Be(Tag);

            if (response.Content.Headers.ContentType!.MediaType != WireMediaType.MessagePack)
            {
                return;
            }

            response.Headers.GetValues(WireMediaType.SchemaHeader).Single().Should().Be(node.Hash);
            response.Headers.Vary.Should().Contain("Accept");
            MessagePackSerializer.Deserialize<WireSchemaDto>(await response.Content.ReadAsByteArrayAsync(),
                WireSerializer.Options).Hash.Should().Be(node.Hash);
        }
    }
}
