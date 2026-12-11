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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Jube.ApiTokensCache;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Models;
using Jube.Service.Invoke.Models;
using Jube.Test.AskJooby;
using Jube.Test.Infrastructure;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Jube.Test.Security.Identity;

public sealed class DatabaseOutageHost : IAsyncDisposable
{
    public const string InvokePath = "/api/Invoke/Probe";
    public const string OtherPath = "/api/Other/Probe";
    private const string HmacKey = "an-adequately-long-outage-test-hmac-key-0123456789";
    private const string JwtKey = "an-adequately-long-outage-test-signing-key-0123456789";

    public const string UnreachableConnectionString =
        "Host=127.0.0.1;Port=1;Database=postgres;Username=postgres;Password=unused;Timeout=2";

    private readonly WebApplication app;
    private readonly HttpClient client;
    private readonly ConcurrentDictionary<string, byte> apiKeys;

    private DatabaseOutageHost(WebApplication app, ConcurrentDictionary<string, byte> apiKeys,
        ApiKeyUserStateCache userStates)
    {
        this.app = app;
        this.apiKeys = apiKeys;
        UserStates = userStates;

        client = new HttpClient
        {
            BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>().Required().Addresses.Single())
        };
    }

    public static async Task<DatabaseOutageHost> StartAsync(string connectionString,
        Func<string, Task<InvokeUserState>>? loader = null, ManualTimeProvider? time = null)
    {
        var dynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
        {
            ["ConnectionString"] = connectionString,
            ["JWTKey"] = JwtKey,
            ["ApiHmacKey"] = HmacKey,
            ["ApiKeyUserStateCacheSeconds"] = "5"
        });

        var userStates = new ApiKeyUserStateCache(dynamicEnvironment, TestLog.NoOp, null, time, loader);

        var apiKeys = new ConcurrentDictionary<string, byte>();
        var tokens = (ApiTokensCache.ApiTokensCache)RuntimeHelpers.GetUninitializedObject(
            typeof(ApiTokensCache.ApiTokensCache));
        Set(tokens, "apiKeys", apiKeys);
        Set(tokens, "dynamicEnvironment", dynamicEnvironment);

        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<ILog>(TestLog.NoOp);
        builder.Services.AddSingleton(dynamicEnvironment);
        builder.Services.AddSingleton(tokens);
        builder.Services.AddSingleton(userStates);
        builder.Services.AddAuthentication("Hybrid")
            .AddScheme<HybridAuthOptions, HybridAuthHandler>("Hybrid", options =>
            {
                options.JwtKey = JwtKey;
                options.JwtValidIssuer = dynamicEnvironment.AppSettings("JWTValidIssuer");
                options.JwtValidAudience = dynamicEnvironment.AppSettings("JWTValidAudience");
            });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet(InvokePath, () => Results.Ok()).RequireAuthorization();
        app.MapGet(OtherPath, () => Results.Ok()).RequireAuthorization();
        await app.StartAsync();

        return new DatabaseOutageHost(app, apiKeys, userStates);
    }

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).Required()
            .SetValue(target, value);
    }

    public ApiKeyUserStateCache UserStates { get; }

    public (string Name, string Value) ApiKeyFor(string userName)
    {
        var generated = ApiKeyHelper.Generate(userName, HmacKey);
        apiKeys.TryAdd(generated.ApiKeyHash, 0);

        return ("X-API-KEY", generated.ApiKey);
    }

    public static (string Name, string Value) UnregisteredApiKeyFor(string userName)
    {
        return ("X-API-KEY", ApiKeyHelper.Generate(userName, HmacKey).ApiKey);
    }

    public (string Name, string Value) BearerFor(string userName, string signingKey = JwtKey,
        int expiresInMinutes = 10)
    {
        var settings = app.Services.GetRequiredService<Jube.DynamicEnvironment.DynamicEnvironment>();

        var token = new JwtSecurityToken(settings.AppSettings("JWTValidIssuer"),
            settings.AppSettings("JWTValidAudience"), [new Claim(ClaimTypes.Name, userName)],
            DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddMinutes(expiresInMinutes),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256));

        return ("Authorization", "Bearer " + new JwtSecurityTokenHandler().WriteToken(token));
    }

    public async Task<int> GetAsync(string path, (string Name, string Value) header)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation(header.Name, header.Value);

        using var response = await client.SendAsync(request).WaitAsync(TimeSpan.FromSeconds(30));

        return (int)response.StatusCode;
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
    }
}
