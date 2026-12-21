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

using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class HybridAuthHandlerApiKeyAuditTests
    {
        private static DefaultHttpContext WithApiKey(string key)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers["X-API-KEY"] = key;

            return context;
        }

        [Fact]
        public async Task AKnownApiKeyAuthenticatesAsItsUserWithTheApiHmacKeyMethodAsync()
        {
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), new TestLog());
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", PlatformEnvironment.ApiHmacKey);
            host.KnowApiKeyHash(issued.ApiKeyHash);

            var result = await host.AuthenticateAsync(WithApiKey(issued.ApiKey));

            result.Succeeded.Should().BeTrue();
            result.Principal!.Identity!.Name.Should().Be("ZzTestApiUser");
            result.Principal.FindFirst(ClaimTypes.AuthenticationMethod)!.Value.Should().Be("ApiHmacKey");
        }

        [Fact]
        public async Task AWellFormedApiKeyUnknownToTheCacheFailsAsNotFoundWithoutAnErrorLogAsync()
        {
            var log = new TestLog();
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), log);
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", PlatformEnvironment.ApiHmacKey);

            var result = await host.AuthenticateAsync(WithApiKey(issued.ApiKey));

            result.Succeeded.Should().BeFalse();
            result.Failure!.Message.Should().Be("API Key Not Found.");
            log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task AMalformedApiKeyFailsAsTheServiceBeingUnavailableAndIsLoggedAsAnErrorAsync()
        {
            var log = new TestLog();
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), log);

            var result = await host.AuthenticateAsync(WithApiKey("not-a-key"));

            result.Succeeded.Should().BeFalse();
            result.Failure!.Message.Should().Be("ValidateApiKeyAsync Authentication service unavailable.");
            log.Entries.Should().Contain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task AKnownApiKeyOfABlockedUserFailsAsNotFoundAsync()
        {
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), new TestLog(),
                _ => Task.FromResult(new Jube.Service.Invoke.Models.InvokeUserState(true, false,
                    new System.Collections.Generic.HashSet<int>(), new System.Collections.Generic.List<int>())));
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", PlatformEnvironment.ApiHmacKey);
            host.KnowApiKeyHash(issued.ApiKeyHash);

            var result = await host.AuthenticateAsync(WithApiKey(issued.ApiKey));

            result.Failure!.Message.Should().Be("API Key Not Found.");
        }

        [Fact]
        public async Task AFailedApiKeyIsFinalAndAValidBearerTokenDoesNotRescueTheRequestAsync()
        {
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), new TestLog());
            var context = WithApiKey("not-a-key");

            context.Request.Headers.Authorization = "Bearer " + Jube.App.Code.Jwt.CreateToken("ZzTestUser",
                PlatformEnvironment.JwtKey, PlatformEnvironment.Issuer, PlatformEnvironment.Audience);

            var result = await host.AuthenticateAsync(context);

            result.Succeeded.Should().BeFalse();
        }

        [Fact]
        public async Task ARequestWithNoCredentialsProducesNoResultAsync()
        {
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), new TestLog());

            var result = await host.AuthenticateAsync(new DefaultHttpContext());

            result.None.Should().BeTrue();
        }
    }
}