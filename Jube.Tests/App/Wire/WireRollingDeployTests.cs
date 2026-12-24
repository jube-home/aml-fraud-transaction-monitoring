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
using System.Text;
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
    public sealed class WireRollingDeployTests : IAsyncLifetime
    {
        private static readonly JsonSerializerOptions web = new(JsonSerializerDefaults.Web);

        private WireNode a = null!;
        private WireNode b = null!;

        public async Task InitializeAsync()
        {
            a = await WireNode.StartAsync(new WireOptions(WireMode.MessagePack));
            b = await WireNode.StartAsync(new WireOptions(WireMode.MessagePack, generatedDecoders: false));
        }

        public async Task DisposeAsync()
        {
            await a.DisposeAsync();
            await b.DisposeAsync();
        }

        private static async Task<string> SchemaHashAsync(WireNode node)
        {
            var schema = JsonSerializer.Deserialize<WireSchemaDto>(
                await node.Client.GetStringAsync("/api/WireSchema"), web)!;

            return schema.Hash;
        }

        private static async Task<HttpResponseMessage> ClientAsync(WireNode node, string hash, HttpMethod? method = null,
            string path = "/api/Rows")
        {
            using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(WireMediaType.MessagePack));
            request.Headers.Add(WireMediaType.SchemaHeader, hash);
            request.Content = new ByteArrayContent(MessagePackSerializer.Serialize(
                new WireSchemaRouteDto { Method = "POST", Template = "t", Shape = "s" }, WireSerializer.Options));
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(WireMediaType.MessagePack);

            return await node.Client.SendAsync(request);
        }

        private static string Header(HttpResponseMessage response, string name)
        {
            return response.Headers.TryGetValues(name, out var values) ? values.Single() : string.Empty;
        }

        private static Task<string> HitsAsync(WireNode node)
        {
            return node.Client.GetStringAsync("/api/Hits");
        }

        private static async Task<HttpResponseMessage> ConditionalAsync(WireNode node, string tag)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/WireSchema");
            request.Headers.TryAddWithoutValidation("If-None-Match", tag);

            return await node.Client.SendAsync(request);
        }

        [Fact]
        public async Task ASchemaFromANodeIsAcceptedByThatNodeAsync()
        {
            var response = await ClientAsync(a, await SchemaHashAsync(a));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            MessagePackSerializer.Deserialize<WireSchemaRouteDto>(await response.Content.ReadAsByteArrayAsync(),
                WireSerializer.Options).Template.Should().Be("t");
            (await HitsAsync(a)).Should().Be("1");
        }

        [Fact]
        public async Task ASchemaFromTheOtherNodeIsRefusedAndTheHandlerDoesNotRunAsync()
        {
            var response = await ClientAsync(b, await SchemaHashAsync(a));

            response.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
            Header(response, WireMediaType.SchemaHeader).Should().Be(b.Hash);
            (await HitsAsync(b)).Should().Be("0");
        }

        [Fact]
        public async Task RefetchingAfterTheRefusalRunsTheHandlerExactlyOnceAsync()
        {
            (await ClientAsync(b, await SchemaHashAsync(a))).StatusCode.Should()
                .Be(HttpStatusCode.PreconditionFailed);

            var response = await ClientAsync(b, await SchemaHashAsync(b));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await HitsAsync(b)).Should().Be("1");
        }

        [Fact]
        public async Task AReadFromTheOtherNodeNamesThatNodesSchemaAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Rows");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(WireMediaType.MessagePack));

            var response = await b.Client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            Header(response, WireMediaType.SchemaHeader).Should().Be(b.Hash).And.NotBe(a.Hash);
        }

        [Fact]
        public async Task ATagFromTheOtherNodeGetsTheNewSchemaAsync()
        {
            var response = await ConditionalAsync(b, $"\"{a.Hash}\"");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.ETag!.ToString().Should().Be($"\"{b.Hash}\"");
            JsonSerializer.Deserialize<WireSchemaDto>(await response.Content.ReadAsStringAsync(), web)!.Hash
                .Should().Be(b.Hash);
        }

        [Fact]
        public async Task ItsOwnTagIsAnswered304WithItsCacheHeadersAsync()
        {
            var response = await ConditionalAsync(b, $"\"{b.Hash}\"");

            response.StatusCode.Should().Be(HttpStatusCode.NotModified);
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
            response.Headers.ETag!.ToString().Should().Be($"\"{b.Hash}\"");
            response.Headers.CacheControl!.Private.Should().BeTrue();
            response.Headers.CacheControl.NoCache.Should().BeTrue();
        }

        [Fact]
        public async Task NeitherNodeEverAcceptsTheOthersLayoutAsync()
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var toB = await ClientAsync(b, a.Hash);
                var toA = await ClientAsync(a, b.Hash);

                toB.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
                Header(toB, WireMediaType.SchemaHeader).Should().Be(b.Hash);
                toA.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
                Header(toA, WireMediaType.SchemaHeader).Should().Be(a.Hash);
            }

            (await HitsAsync(a)).Should().Be("0");
            (await HitsAsync(b)).Should().Be("0");
        }

        [Fact]
        public async Task ThePutIsCheckedAsThePostIsAsync()
        {
            var response = await ClientAsync(b, a.Hash, HttpMethod.Put, "/api/Rows/7");

            response.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
        }

        [Fact]
        public async Task AJsonBodyIsPortableAcrossNodesWhateverTheHeaderSaysAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/Rows")
            {
                Content = new StringContent("{\"method\":\"POST\",\"template\":\"t\",\"shape\":\"s\"}",
                    Encoding.UTF8, "application/json")
            };
            request.Headers.Add(WireMediaType.SchemaHeader, a.Hash);

            var response = await b.Client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ANodeInJsonModeAnswers415ToAPackedBodyAsync()
        {
            await using var c = await WireNode.StartAsync(new WireOptions(WireMode.Json));

            var response = await ClientAsync(c, a.Hash);

            response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        }

        [Theory]
        [InlineData("mode")]
        [InlineData("generated decoders")]
        [InlineData("public key present")]
        [InlineData("public key rotated")]
        public void ASettingThatChangesWhatTheBrowserMustDoChangesTheHash(string setting)
        {
            var (first, second) = setting switch
            {
                "mode" => (new WireOptions(WireMode.MessagePack), new WireOptions(WireMode.Mixed)),
                "generated decoders" => (new WireOptions(WireMode.MessagePack),
                    new WireOptions(WireMode.MessagePack, generatedDecoders: false)),
                "public key present" => (new WireOptions(WireMode.MessagePack),
                    new WireOptions(WireMode.MessagePack, "key-one")),
                _ => (new WireOptions(WireMode.MessagePack, "key-one"),
                    new WireOptions(WireMode.MessagePack, "key-two"))
            };

            new WireTypeRegistry(second).Hash.Should().NotBe(new WireTypeRegistry(first).Hash);
        }

        [Fact]
        public void CompressionDoesNotChangeTheHashBecauseItRidesAResponseHeader()
        {
            var plain = new WireTypeRegistry(new WireOptions(WireMode.MessagePack));
            var compressed =
                new WireTypeRegistry(new WireOptions(WireMode.MessagePack, compression: WireCompression.Lz4));

            compressed.Hash.Should().Be(plain.Hash);
        }
    }
}
