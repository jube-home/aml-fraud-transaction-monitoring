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
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Endpoints.Query;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using Jube.Dto.Forms;
using Jube.Service.Query.FormModel;
using Jube.Test.App.Wire.Models;
using Jube.Validations.EntityAnalysisModelTag;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed partial class WireFormModelEntityTagTests : IAsyncLifetime
    {
        [GeneratedRegex("^\"[0-9A-F]{16}-[0-9A-F]+\"$")]
        private static partial Regex EntityTagShape();

        private static readonly FormModelRegistry forms =
            FormModelRegistry.Build(typeof(FormEndpointAttribute).Assembly,
                typeof(EntityAnalysisModelTagDtoValidator).Assembly);

        private WireNode a = null!;
        private WireNode b = null!;

        public async Task InitializeAsync()
        {
            a = await StartAsync(new WireOptions(WireMode.MessagePack));
            b = await StartAsync(new WireOptions(WireMode.MessagePack, generatedDecoders: false));
        }

        public async Task DisposeAsync()
        {
            await a.DisposeAsync();
            await b.DisposeAsync();
        }

        private static Task<WireNode> StartAsync(WireOptions options)
        {
            return WireNode.StartAsync(options,
                services =>
                {
                    services.AddLocalization();
                    services.AddSingleton(forms);
                },
                app => app.UseRequestLocalization(RequestLocalisation.Options()),
                wire => wire.MapFormModelEndpoints());
        }

        private static async Task<HttpResponseMessage> GetAsync(WireNode node, string? language = null,
            string? ifNoneMatch = null, string? accept = null, string? cookie = null, string query = "")
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/FormModel" + query);

            if (language != null)
            {
                request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(language));
            }

            if (ifNoneMatch != null)
            {
                request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
            }

            if (accept != null)
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
            }

            if (cookie != null)
            {
                request.Headers.Add("Cookie", cookie);
            }

            return await node.Client.SendAsync(request);
        }

        private static async Task<string> TagAsync(WireNode node, string? language = null)
        {
            var response = await GetAsync(node, language);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            return response.Headers.ETag!.ToString();
        }

        private static string Prefix(string tag)
        {
            return tag.Trim('"').Split('-')[0];
        }

        private static string Suffix(string tag)
        {
            return tag.Trim('"').Split('-')[1];
        }

        [Fact]
        public async Task TheTagJoinsTheModelHashToTheWireSchemaHashAsync()
        {
            var response = await GetAsync(a);
            var tag = response.Headers.ETag!.ToString();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            EntityTagShape().IsMatch(tag).Should().BeTrue(tag);
            Suffix(tag).Should().Be(a.Hash);
            response.Headers.CacheControl!.Private.Should().BeTrue();
            response.Headers.CacheControl.NoCache.Should().BeTrue();
            response.Headers.Vary.Should().Contain("Accept").And.Contain("Accept-Language");
        }

        [Fact]
        public async Task AMessagePackResponseNamesTheSchemaThatItsTagEndsWithAsync()
        {
            var response = await GetAsync(a, accept: WireMediaType.MessagePack);

            response.Content.Headers.ContentType!.MediaType.Should().Be(WireMediaType.MessagePack);
            response.Headers.GetValues(WireMediaType.SchemaHeader).Single().Should()
                .Be(Suffix(response.Headers.ETag!.ToString()));
        }

        [Fact]
        public async Task TheExactTagIsAnswered304WithItsCacheHeadersAsync()
        {
            var tag = await TagAsync(a);

            var response = await GetAsync(a, ifNoneMatch: tag);

            response.StatusCode.Should().Be(HttpStatusCode.NotModified);
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
            response.Headers.ETag!.ToString().Should().Be(tag);
            response.Headers.CacheControl!.NoCache.Should().BeTrue();
            response.Headers.Vary.Should().Contain("Accept").And.Contain("Accept-Language");
        }

        [Fact]
        public async Task TheTagFormWithoutTheSchemaHashIsNoLongerCurrentAsync()
        {
            var tag = await TagAsync(a);

            (await GetAsync(a, ifNoneMatch: $"\"{Prefix(tag)}\"")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task TwoNodesShareTheModelHashAndDifferInTheSchemaHashAsync()
        {
            var first = await TagAsync(a);
            var second = await TagAsync(b);

            Prefix(second).Should().Be(Prefix(first));
            Suffix(second).Should().NotBe(Suffix(first));
            second.Should().NotBe(first);
        }

        [Fact]
        public async Task ABodyCachedFromTheOtherNodeIsNeverRevalidatedAsCurrentAsync()
        {
            var response = await GetAsync(b, ifNoneMatch: await TagAsync(a));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.ETag!.ToString().Should().Be(await TagAsync(b));
        }

        [Fact]
        public async Task TheLanguageChangesTheModelHashOnlyAsync()
        {
            var english = await TagAsync(a, "en");
            var polish = await TagAsync(a, "pl");

            Prefix(polish).Should().NotBe(Prefix(english));
            Suffix(polish).Should().Be(Suffix(english));
        }

        [Fact]
        public async Task TheWeakFormOfTheTagIsAnswered304Async()
        {
            (await GetAsync(a, ifNoneMatch: "W/" + await TagAsync(a))).StatusCode.Should()
                .Be(HttpStatusCode.NotModified);
        }

        [Fact]
        public async Task AListOfTagsThatContainsTheCurrentOneIsAnswered304Async()
        {
            (await GetAsync(a, ifNoneMatch: "\"x\", " + await TagAsync(a))).StatusCode.Should()
                .Be(HttpStatusCode.NotModified);
        }

        [Fact]
        public async Task TheCultureCookieWinsOverTheAcceptLanguageHeaderAsync()
        {
            var response = await GetAsync(a, "en", cookie: ".AspNetCore.Culture=c%3Dpl%7Cuic%3Dpl");

            response.Headers.ETag!.ToString().Should().Be(await TagAsync(a, "pl"));
        }

        [Fact]
        public async Task TheCultureQueryWinsOverTheAcceptLanguageHeaderAsync()
        {
            var response = await GetAsync(a, "en", query: "?culture=pl&ui-culture=pl");

            response.Headers.ETag!.ToString().Should().Be(await TagAsync(a, "pl"));
        }

        [Fact]
        public async Task AnEnglishTagIsNotCurrentForAPolishRequestAsync()
        {
            (await GetAsync(a, "pl", await TagAsync(a, "en"))).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task AnUnsupportedLanguageGetsTheEnglishTagAsync()
        {
            (await TagAsync(a, "xx")).Should().Be(await TagAsync(a, "en"));
        }

        [Fact]
        public async Task ConcurrentFirstReadsAllGetOneTagAsync()
        {
            var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => GetAsync(a)));

            responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
            responses.Select(response => response.Headers.ETag!.ToString()).Distinct().Should().ContainSingle();
        }

        [Fact]
        public async Task TheJsonAndMessagePackRepresentationsShareOneTagSeparatedByVaryAcceptAsync()
        {
            var json = await GetAsync(a, accept: "application/json");
            var packed = await GetAsync(a, accept: WireMediaType.MessagePack);

            packed.Content.Headers.ContentType!.MediaType.Should().Be(WireMediaType.MessagePack);
            json.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
            packed.Headers.ETag!.ToString().Should().Be(json.Headers.ETag!.ToString());
            packed.Headers.Vary.Should().Contain("Accept");
            json.Headers.Vary.Should().Contain("Accept");
        }
    }
}