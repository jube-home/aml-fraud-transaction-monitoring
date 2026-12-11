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
using System.Net.Http;
using System.Threading.Tasks;
using Jube.App.Code;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jube.Test.Audit.Platform.Support
{
    public sealed class AntiforgeryFilterHost : IAsyncDisposable
    {
        private readonly WebApplication app;
        private readonly HttpClient client;

        private AntiforgeryFilterHost(WebApplication app, HttpClient client, Func<int> handlerRuns)
        {
            this.app = app;
            this.client = client;
            HandlerRuns = handlerRuns;
        }

        public Func<int> HandlerRuns { get; }

        public static async Task<AntiforgeryFilterHost> StartAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddAntiforgery(o => o.HeaderName = "X-XSRF-TOKEN");

            var app = builder.Build();
            var runs = 0;

            app.MapPost("/t", () =>
            {
                runs++;

                return Results.Ok("ran");
            }).ValidateAntiforgeryForCookieSessions();

            await app.StartAsync();

            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!
                .Addresses.Single();

            return new AntiforgeryFilterHost(app, new HttpClient { BaseAddress = new Uri(address) }, () => runs);
        }

        public async Task<(int Status, string Body)> PostAsync(params (string Name, string Value)[] headers)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/t");

            foreach (var (name, value) in headers)
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }

            using var response = await client.SendAsync(request);

            return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
