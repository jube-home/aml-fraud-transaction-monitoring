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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Middlewares;
using Jube.App.Wire;
using Jube.App.Wire.Models;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.Code;

[Trait("Category", "Unit")]
public sealed class ClientPrecompressedAssetMiddlewareTests : IDisposable
{
    private const string Bundle = "/assets/index-AbCdEf12.js";

    private static readonly string script = string.Concat(Enumerable.Repeat("function f(){return 'jube';}\n", 600));

    private readonly string root = Path.Join(Path.GetTempPath(), "jube-pre-" + Guid.NewGuid().ToString("N"));

    public ClientPrecompressedAssetMiddlewareTests()
    {
        Directory.CreateDirectory(Path.Join(root, "assets"));
        Directory.CreateDirectory(Path.Join(root, "css"));
        File.WriteAllText(Path.Join(root, "build-id.txt"), "300");
        File.WriteAllText(Path.Join(root, "assets/index-AbCdEf12.js"), script);
        File.WriteAllText(Path.Join(root, "css/site.css"), script);
        File.WriteAllBytes(Path.Join(root, "assets/font-AbCdEf12.woff2"), new byte[4096]);
    }

    public void Dispose()
    {
        Directory.Delete(root, true);
    }

    private async Task<(WebApplication App, HttpClient Client)> StartAsync(bool compress, bool precompressed = true,
        bool enabled = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = root });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddWireHttpCompression(WireHttpCompressionKind.Gzip, CompressionLevel.Fastest, true);

        var app = builder.Build();

        var compressor = new ClientAssetCompressor(
            app.Services.GetRequiredService<IWebHostEnvironment>(),
            LogManager.GetLogger(typeof(ClientPrecompressedAssetMiddlewareTests)), enabled);

        if (precompressed)
        {
            await compressor.CompressAsync();
        }

        if (compress)
        {
            app.UseResponseCompression();
        }

        app.UseMiddleware<ClientPrecompressedAssetMiddleware>(compressor);
        app.UseStaticFiles();
        app.MapGet("/api/data", () => Results.Text("{\"v\":\"" + new string('x', 4000) + "\"}", "application/json"));

        await app.StartAsync();

        // codeql[cs/local-not-disposed]
        var client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.None })
        {
            BaseAddress = new Uri(app.Urls.First())
        };

        return (app, client);
    }

    private static async Task<HttpResponseMessage> GetAsync(HttpClient client, string path, string? acceptEncoding,
        Action<HttpRequestMessage>? configure = null, HttpMethod? method = null)
    {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Get, path);

        if (acceptEncoding != null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Encoding", acceptEncoding);
        }

        configure?.Invoke(request);

        var response = await client.SendAsync(request);

        await response.Content.LoadIntoBufferAsync();

        return response;
    }

    private static byte[] Decode(byte[] bytes, string encoding)
    {
        using var input = new MemoryStream(bytes);
        using Stream decoder = encoding == "br"
            ? new BrotliStream(input, CompressionMode.Decompress)
            : new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();

        decoder.CopyTo(output);

        return output.ToArray();
    }

    [Theory]
    [InlineData("br, gzip", "br")]
    [InlineData("gzip, br", "br")]
    [InlineData("gzip", "gzip")]
    [InlineData("gzip;q=1.0, br;q=0.5", "gzip")]
    [InlineData("br;q=0, gzip", "gzip")]
    public async Task TheBestAcceptedVariantIsServedAndDecodesToTheOriginalAsync(string accept, string expected)
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, accept);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentEncoding.Should().Equal(expected);
            response.Content.Headers.ContentType!.MediaType.Should().Be("text/javascript");
            response.Content.Headers.ContentLength.Should().Be((await response.Content.ReadAsByteArrayAsync()).Length);
            Encoding.UTF8.GetString(Decode(await response.Content.ReadAsByteArrayAsync(), expected)).Should()
                .Be(script);
        }
    }

    [Fact]
    public async Task TheBrotliVariantIsSmallerThanTheGzipVariantAndBothAreSmallerThanTheSourceAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var br = await (await GetAsync(client, Bundle, "br")).Content.ReadAsByteArrayAsync();
            var gz = await (await GetAsync(client, Bundle, "gzip")).Content.ReadAsByteArrayAsync();

            br.Length.Should().BeLessThan(gz.Length);
            gz.Length.Should().BeLessThan(script.Length / 4);
        }
    }

    [Fact]
    public async Task AHashedAssetIsImmutableAndEveryResponseVariesOnAcceptEncodingAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, "br");

            response.Headers.CacheControl!.ToString().Should().Be("public, max-age=31536000, immutable");
            response.Headers.Vary.Should().Contain("Accept-Encoding");
            response.Headers.ETag.Should().NotBeNull();
            response.Content.Headers.LastModified.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task OnlyAssetsAreCompressedOnceSoOtherFilesAreServedByTheNormalPathAsync()
    {
        var (app, client) = await StartAsync(false);

        await using (app)
        {
            (await GetAsync(client, "/css/site.css", "br")).Content.Headers.ContentEncoding.Should().BeEmpty();
            (await GetAsync(client, "/assets/font-AbCdEf12.woff2", "br")).Content.Headers.ContentEncoding
                .Should().BeEmpty();
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("identity")]
    [InlineData("deflate")]
    [InlineData("br;q=0, gzip;q=0")]
    public async Task AClientThatAcceptsNeitherVariantGetsTheOriginalBytesAsync(string? accept)
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, accept);

            response.Content.Headers.ContentEncoding.Should().BeEmpty();
            (await response.Content.ReadAsStringAsync()).Should().Be(script);
        }
    }

    [Fact]
    public async Task ARepeatedRequestHasTheSameBytesAndValidatorBecauseNothingIsRecompressedAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var first = await GetAsync(client, Bundle, "br");
            var second = await GetAsync(client, Bundle, "br");

            (await second.Content.ReadAsByteArrayAsync()).Should().Equal(await first.Content.ReadAsByteArrayAsync());
            second.Headers.ETag.Should().Be(first.Headers.ETag);
            second.Content.Headers.ContentLength.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task EachEncodingHasItsOwnValidatorAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var br = await GetAsync(client, Bundle, "br");
            var gz = await GetAsync(client, Bundle, "gzip");

            br.Headers.ETag.Should().NotBe(gz.Headers.ETag);
        }
    }

    [Fact]
    public async Task AMatchingEntityTagGetsANotModifiedWithNoBodyAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var first = await GetAsync(client, Bundle, "br");
            var tag = first.Headers.ETag!.ToString();

            var second = await GetAsync(client, Bundle, "br",
                r => r.Headers.TryAddWithoutValidation("If-None-Match", tag));

            second.StatusCode.Should().Be(HttpStatusCode.NotModified);
            (await second.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
            second.Headers.ETag!.ToString().Should().Be(tag);
            second.Headers.CacheControl!.ToString().Should().Contain("immutable");
        }
    }

    [Fact]
    public async Task AnEntityTagFromAnotherEncodingDoesNotMatchAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var gzTag = (await GetAsync(client, Bundle, "gzip")).Headers.ETag!.ToString();

            var response = await GetAsync(client, Bundle, "br",
                r => r.Headers.TryAddWithoutValidation("If-None-Match", gzTag));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task ANotModifiedSinceTheLastModifiedGetsANotModifiedAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var first = await GetAsync(client, Bundle, "gzip");
            var modified = first.Content.Headers.LastModified!.Value.ToString("R");

            var second = await GetAsync(client, Bundle, "gzip",
                r => r.Headers.TryAddWithoutValidation("If-Modified-Since", modified));

            second.StatusCode.Should().Be(HttpStatusCode.NotModified);
        }
    }

    [Fact]
    public async Task AHeadRequestCarriesTheHeadersAndNoBodyAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, "br", null, HttpMethod.Head);

            response.Content.Headers.ContentEncoding.Should().Equal("br");
            response.Content.Headers.ContentLength.Should().BeGreaterThan(0);
            (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
        }
    }

    [Fact]
    public async Task ARangeRequestIsLeftToTheNormalStaticFilesAsync()
    {
        var (app, client) = await StartAsync(false);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, "br",
                r => r.Headers.TryAddWithoutValidation("Range", "bytes=0-9"));

            response.StatusCode.Should().Be(HttpStatusCode.PartialContent);
            response.Content.Headers.ContentEncoding.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task AVariantThatIsNotReadyFallsBackToDynamicCompressionOfTheOriginalAsync()
    {
        var (app, client) = await StartAsync(true, false);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, "gzip");

            response.Content.Headers.ContentEncoding.Should().Equal("gzip");
            response.Headers.ETag!.Tag.Should().NotEndWith("-gzip\"");
            Encoding.UTF8.GetString(Decode(await response.Content.ReadAsByteArrayAsync(), "gzip")).Should().Be(script);
        }
    }

    [Fact]
    public async Task WhenCompressionIsConfiguredOffNothingIsPrecompressedAndTheOriginalIsServedAsync()
    {
        var (app, client) = await StartAsync(false, true, false);

        await using (app)
        {
            var response = await GetAsync(client, Bundle, "br, gzip");

            response.Content.Headers.ContentEncoding.Should().BeEmpty();
            (await response.Content.ReadAsStringAsync()).Should().Be(script);
        }
    }

    [Fact]
    public async Task ApiResponsesAreStillCompressedDynamicallyAsync()
    {
        var (app, client) = await StartAsync(true);

        await using (app)
        {
            var response = await GetAsync(client, "/api/data", "gzip");

            response.Content.Headers.ContentEncoding.Should().Equal("gzip");
            response.Headers.ETag.Should().BeNull();
        }
    }
}