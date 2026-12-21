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
using System.Threading.Tasks;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Models;
using Jube.Cache.Resp.CacheUserRegistryApiKey;
using Jube.Service.Invoke.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Service.Authentication;
using log4net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;

namespace Jube.Test.Audit.Platform.Support
{
    public sealed class HybridAuthHandlerHost
    {
        public const string SchemeName = "Hybrid";

        private readonly Jube.DynamicEnvironment.DynamicEnvironment environment;
        private readonly Func<string, Task<InvokeUserState>> loader;
        private readonly ILog log;
        private readonly CacheUserRegistryApiKeyRepository repository;
        private readonly Jube.Service.ApiTokensCache.ApiTokensCache tokens;

        public HybridAuthHandlerHost(Jube.DynamicEnvironment.DynamicEnvironment environment, TestLog log,
            Func<string, Task<InvokeUserState>>? loader = null)
        {
            this.environment = environment;
            this.log = log;
            this.loader = loader ?? DefaultLoaderAsync;

            var cacheService = TestCacheService.Create(out var resp);
            repository = new CacheUserRegistryApiKeyRepository(resp, TestLog.NoOp);
            cacheService.CacheUserRegistryApiKeyRepository = repository;
            tokens = new Jube.Service.ApiTokensCache.ApiTokensCache(TestLog.NoOp, environment, cacheService);
        }

        private static Task<InvokeUserState> DefaultLoaderAsync(string user)
        {
            return Task.FromResult(new InvokeUserState(false, true, new HashSet<int>(), new List<int>()));
        }

        public void KnowApiKeyHash(string hash)
        {
            repository.HandleSetMessage(new RedisValue(hash));
        }

        public async Task<AuthenticateResult> AuthenticateAsync(HttpContext context)
        {
            var options = new HybridAuthOptions
            {
                JwtKey = environment.AppSettings("JWTKey"),
                JwtValidIssuer = environment.AppSettings("JWTValidIssuer"),
                JwtValidAudience = environment.AppSettings("JWTValidAudience")
            };

            var apiKeyState = new ApiKeyUserStateCache(environment, log, null, null, loader);

            var handler = new HybridAuthHandler(new StaticOptionsMonitor<HybridAuthOptions>(options),
                NullLoggerFactory.Instance, System.Text.Encodings.Web.UrlEncoder.Default, tokens, apiKeyState,
                environment, log);

            await handler.InitializeAsync(new AuthenticationScheme(SchemeName, null, typeof(HybridAuthHandler)),
                context);

            return await handler.AuthenticateAsync();
        }
    }
}