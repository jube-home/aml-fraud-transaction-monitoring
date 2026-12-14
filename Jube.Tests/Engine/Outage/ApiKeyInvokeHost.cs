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
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Jube.App.Endpoints;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Models;
using Jube.App.Code;
using Jube.Service.UserState;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json.Serialization;

namespace Jube.Test.Engine.Outage
{
    public sealed class ApiKeyInvokeHost : IAsyncDisposable
    {
        private readonly WebApplication app;
        private readonly CancellationTokenProvider cancellation;
        private readonly string apiKey;
        private readonly HttpClient client;
        private readonly TaskCoordinator taskCoordinator;

        private ApiKeyInvokeHost(WebApplication app, CancellationTokenProvider cancellation,
            TaskCoordinator taskCoordinator, string apiKey)
        {
            this.app = app;
            this.cancellation = cancellation;
            this.taskCoordinator = taskCoordinator;

            client = new HttpClient
            {
                BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features
                    .Get<IServerAddressesFeature>().Required().Addresses.Single()),
                Timeout = TimeSpan.FromSeconds(120)
            };

            this.apiKey = apiKey;
        }

        public static async Task<ApiKeyInvokeHost> StartAsync(ModelEngineHost engine, string apiKey)
        {
            var environment = engine.Environment;
            var cancellation = new CancellationTokenProvider();
            var taskCoordinator = new TaskCoordinator(cancellation, engine.Log);

            var apiTokensCache =
                new Jube.Service.ApiTokensCache.ApiTokensCache(engine.Log, environment, engine.CacheService);
            _ = taskCoordinator.RunAsync("InstantiateApiTokensCache",
                _ => apiTokensCache.StartAsync(taskCoordinator));

            var userStates = new ApiKeyUserStateCache(environment, engine.Log, engine.CacheService);
            UserStateChangeSignalRegistry.Current = new RespUserStateChangeSignal(userStates, engine.CacheService);

            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ILog>(engine.Log);
            builder.Services.AddSingleton(environment);
            builder.Services.AddSingleton(engine.Engine);
            builder.Services.AddSingleton(apiTokensCache);
            builder.Services.AddSingleton(userStates);
            builder.Services.AddAuthentication("Hybrid")
                .AddScheme<HybridAuthOptions, HybridAuthHandler>("Hybrid", options =>
                {
                    options.JwtKey = environment.AppSettings("JWTKey");
                    options.JwtValidIssuer = environment.AppSettings("JWTValidIssuer");
                    options.JwtValidAudience = environment.AppSettings("JWTValidAudience");
                });
            builder.Services.AddAuthorization();
            builder.Services.AddLocalization();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddMvcCore().AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ContractResolver = new DefaultContractResolver
                {
                    NamingStrategy = new CamelCaseNamingStrategy()
                };
            });

            var app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapInvokeEndpoints();
            await app.StartAsync();

            return new ApiKeyInvokeHost(app, cancellation, taskCoordinator, apiKey);
        }

        public Task<(int Status, string Body)> InvokeAsync(Guid modelGuid, PayloadBuilder payload)
        {
            return SendAsync(HttpMethod.Post, $"/api/Invoke/EntityAnalysisModel/{modelGuid}", payload.ToBytes());
        }

        public Task<(int Status, string Body)> InvokeWithBearerAsync(Guid modelGuid, PayloadBuilder payload,
            string userName)
        {
            return SendAsync(HttpMethod.Post, $"/api/Invoke/EntityAnalysisModel/{modelGuid}", payload.ToBytes(),
                BearerFor(userName));
        }

        public Task<(int Status, string Body)> TagAsync(Guid entryGuid, string tag)
        {
            return SendAsync(HttpMethod.Put, "/api/Invoke/Archive/Tag", Encoding.UTF8.GetBytes(
                $"{{\"entityAnalysisModelInstanceEntryGuid\":\"{entryGuid}\",\"tag\":[\"{tag}\"]}}"));
        }

        public async ValueTask DisposeAsync()
        {
            UserStateChangeSignalRegistry.Current = NullUserStateChangeSignal.Instance;
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
            cancellation.Cancel();
            await taskCoordinator.WaitForAllAsync().WaitAsync(TimeSpan.FromSeconds(30));
        }

        private string BearerFor(string userName)
        {
            var settings = app.Services.GetRequiredService<Jube.DynamicEnvironment.DynamicEnvironment>();

            var token = new JwtSecurityToken(settings.AppSettings("JWTValidIssuer"),
                settings.AppSettings("JWTValidAudience"), [new Claim(ClaimTypes.Name, userName)],
                DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(10),
                new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.AppSettings("JWTKey"))),
                    SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private async Task<(int Status, string Body)> SendAsync(HttpMethod method, string path, byte[] body,
            string? bearer = null)
        {
            using var request = new HttpRequestMessage(method, path);

            if (bearer != null)
            {
                request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + bearer);
            }
            else
            {
                request.Headers.TryAddWithoutValidation("X-API-KEY", apiKey);
            }

            request.Content = new ByteArrayContent(body);
            request.Content.Headers.TryAddWithoutValidation("Content-Type", "application/json");

            using var response = await client.SendAsync(request);

            return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }
    }
}