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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Endpoints.Query;
using Jube.App.Wire;
using Jube.Dto.Query.WireSchema;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jube.Test.App.Wire.Models
{
    public sealed class WireNode : IAsyncDisposable
    {
        private readonly WebApplication app;
        private int hits;

        private WireNode(WebApplication app)
        {
            this.app = app;
        }

        public HttpClient Client { get; private set; } = null!;

        public string Hash => app.Services.GetRequiredService<WireTypeRegistry>().Hash;

        public static async Task<WireNode> StartAsync(WireOptions options,
            Action<IServiceCollection>? services = null,
            Action<WebApplication>? afterRouting = null,
            Action<IEndpointRouteBuilder>? map = null)
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton(options);
            builder.Services.AddSingleton(new WireTypeRegistry(options));
            builder.Services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, WireEndToEndAllowEveryone>("Test", _ => { });
            builder.Services.AddAuthorization();
            services?.Invoke(builder.Services);

            var app = builder.Build();
            var node = new WireNode(app);
            app.UseRouting();
            afterRouting?.Invoke(app);
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseMiddleware<MessagePackRequestMiddleware>();

            var wire = app.MapGroup(string.Empty)
                .AddEndpointFilter<MessagePackResponseFilter>()
                .AllowMessagePack();

            wire.MapWireSchemaEndpoints();

            var rows = wire.MapGroup("/api/Rows").RequireAuthorization();

            rows.MapGet("", GetAll).Produces<List<WireSchemaRouteDto>>();
            rows.MapPost("", node.Echo).Produces<WireSchemaRouteDto>();
            rows.MapPut("{id:int}", EchoWithId).Produces<WireSchemaRouteDto>();
            app.MapGet("/api/Hits", () => Results.Text(Volatile.Read(ref node.hits).ToString()));

            map?.Invoke(wire);

            app.Services.GetRequiredService<WireTypeRegistry>().Attach(((IEndpointRouteBuilder)app).DataSources);

            await app.StartAsync();

            node.Client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            return node;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }

        private static Ok<List<WireSchemaRouteDto>> GetAll()
        {
            return TypedResults.Ok(new List<WireSchemaRouteDto>
            {
                new() { Method = "GET", Template = "a", Shape = "b" }
            });
        }

        private Ok<WireSchemaRouteDto> Echo(WireSchemaRouteDto body)
        {
            Interlocked.Increment(ref hits);

            return TypedResults.Ok(body);
        }

        private static Ok<WireSchemaRouteDto> EchoWithId(int id, WireSchemaRouteDto body)
        {
            body.Template += "#" + id;

            return TypedResults.Ok(body);
        }
    }
}