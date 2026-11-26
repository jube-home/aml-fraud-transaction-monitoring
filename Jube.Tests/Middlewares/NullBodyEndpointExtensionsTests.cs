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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Dto.Query.WireSchema;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class NullBodyEndpointExtensionsTests : IAsyncLifetime
    {
        private WebApplication app = null!;
        private HttpClient client = null!;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            app = builder.Build();
            app.UseRouting();
            var group = app.MapGroup("/api/Rows").RefuseNullBody();
            group.MapPost("", (WireRouteDto? body) => TypedResults.Ok(body?.Template ?? "reached-with-null"));
            group.MapGet("", () => TypedResults.Ok("read"));

            await app.StartAsync();
            client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public async Task DisposeAsync()
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }

        private static StringContent Json(string body)
        {
            return new StringContent(body, Encoding.UTF8, "application/json");
        }

        [Fact]
        public async Task ABodyThatBindsToNullNeverReachesTheHandlerEvenWhenItHidesBehindPaddingAsync()
        {
            var padded = await client.PostAsync("/api/Rows", Json(new string(' ', 1100) + "null"));

            padded.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await padded.Content.ReadAsStringAsync()).Should().NotContain("reached-with-null");
        }

        [Fact]
        public async Task ARealBodyAndABodylessReadPassThroughTheFilterAsync()
        {
            var good = await client.PostAsync("/api/Rows", Json("{\"method\":\"GET\",\"template\":\"t\",\"shape\":\"s\"}"));
            var read = await client.GetAsync("/api/Rows");

            good.StatusCode.Should().Be(HttpStatusCode.OK);
            (await good.Content.ReadAsStringAsync()).Should().Contain("t");
            read.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
