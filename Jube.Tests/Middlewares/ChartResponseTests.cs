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
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class ChartResponseTests : IAsyncLifetime
    {
        private const string Drawing = "<svg xmlns=\"http://www.w3.org/2000/svg\"><text>£</text></svg>";

        private WebApplication app = null!;
        private HttpClient client = null!;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            app = builder.Build();
            app.MapGet("/svg", (HttpContext httpContext) => ChartResponse.Svg(httpContext, Drawing));
            app.MapGet("/json", (HttpContext httpContext) =>
            {
                ChartResponse.Harden(httpContext);

                return TypedResults.Ok(new { Value = 1 });
            });

            await app.StartAsync();
            client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public async Task DisposeAsync()
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }

        [Fact]
        public async Task AnSvgAnswersAsUtf8SvgThatCannotBeSniffedScriptedOrCachedAsync()
        {
            var response = await client.GetAsync("/svg");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be("image/svg+xml");
            response.Content.Headers.ContentType.CharSet.Should().Be("utf-8");
            response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
            response.Headers.GetValues("Content-Security-Policy").Should().Equal("default-src 'none'");
            response.Headers.CacheControl!.NoStore.Should().BeTrue();
            (await response.Content.ReadAsStringAsync()).Should().Be(Drawing);
        }

        [Fact]
        public async Task AHardenedJsonAnswerCarriesTheSameHeadersAsync()
        {
            var response = await client.GetAsync("/json");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
            response.Headers.GetValues("Content-Security-Policy").Should().Equal("default-src 'none'");
            response.Headers.CacheControl!.NoStore.Should().BeTrue();
        }
    }
}
