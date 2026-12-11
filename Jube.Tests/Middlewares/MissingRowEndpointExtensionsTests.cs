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
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class MissingRowEndpointExtensionsTests : IAsyncLifetime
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

            var group = app.MapGroup("/api/Rows").NotFoundForMissingRow();
            group.MapGet("{id:int}", (int id) => TypedResults.Ok(id == 1 ? "row" : null)).WithName("RowGet");
            group.MapGet("", () => TypedResults.Ok(Array.Empty<string>())).WithName("RowList");
            group.MapGet("Nothing", () => TypedResults.Ok<string?>(null)).WithName("RowNothing");
            group.MapPost("{id:int}", (int id) => TypedResults.Ok(id == 1 ? "written" : null)).WithName("RowPost");

            group.MapGet("{id:int}/Child/{childId:int}",
                    (int id, int childId) => TypedResults.Ok(id == childId ? "child" : null))
                .WithName("RowChild");

            group.MapGet("ByParent/{parentId:int}",
                    (int parentId) => TypedResults.Ok(parentId == 1 ? "children" : null))
                .AllowMissingRow()
                .WithName("RowByParent");

            await app.StartAsync();
            client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public async Task DisposeAsync()
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }

        private bool DeclaresNotFound(string name)
        {
            return app.Services.GetRequiredService<EndpointDataSource>().Endpoints
                .Single(s => s.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == name)
                .Metadata.OfType<IProducesResponseTypeMetadata>()
                .Any(a => a.StatusCode == StatusCodes.Status404NotFound);
        }

        [Fact]
        public async Task AGetByIdentityOfAMissingRowAnswersNotFoundAndAPresentRowAnswersOkAsync()
        {
            var missing = await client.GetAsync("/api/Rows/2");
            var present = await client.GetAsync("/api/Rows/1");

            missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await missing.Content.ReadAsStringAsync()).Should().BeEmpty();
            present.StatusCode.Should().Be(HttpStatusCode.OK);
            (await present.Content.ReadAsStringAsync()).Should().Contain("row");
        }

        [Fact]
        public async Task AListARouteWithoutIdentityAndAWriteAreLeftAloneAsync()
        {
            var list = await client.GetAsync("/api/Rows");
            var nothing = await client.GetAsync("/api/Rows/Nothing");
            var write = await client.PostAsync("/api/Rows/2", null);

            list.StatusCode.Should().Be(HttpStatusCode.OK);
            (await list.Content.ReadAsStringAsync()).Should().Be("[]");
            nothing.StatusCode.Should().Be(HttpStatusCode.OK);
            write.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ARouteCarryingMoreThanTheRowIdentityIsLeftAloneAsync()
        {
            (await client.GetAsync("/api/Rows/2/Child/3")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task AParentKeyLookupThatOptsOutStillAnswersOkWithNothingAsync()
        {
            (await client.GetAsync("/api/Rows/ByParent/9")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public void OnlyTheRowLookupsDeclareTheNotFoundResponse()
        {
            DeclaresNotFound("RowGet").Should().BeTrue();
            DeclaresNotFound("RowList").Should().BeFalse();
            DeclaresNotFound("RowNothing").Should().BeFalse();
            DeclaresNotFound("RowPost").Should().BeFalse();
            DeclaresNotFound("RowChild").Should().BeFalse();
            DeclaresNotFound("RowByParent").Should().BeFalse();
        }
    }
}
