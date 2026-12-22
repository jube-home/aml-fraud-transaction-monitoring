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
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Cache.Resp.CacheUserRegistryApiKey;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Audit.Platform.ApiTokensCache
{
    [Trait("Category", "Unit")]
    public sealed class ApiTokensCacheAuditTests
    {
        private const string Secret = "ZzTestHmacSecret0123456789";

        private static (Jube.Service.ApiTokensCache.ApiTokensCache Cache, CacheUserRegistryApiKeyRepository Repository)
            Build()
        {
            var cacheService = TestCacheService.Create(out var resp);
            cacheService.CacheUserRegistryApiKeyRepository = new CacheUserRegistryApiKeyRepository(resp, TestLog.NoOp);

            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string> { ["ApiHmacKey"] = Secret });

            return (new Jube.Service.ApiTokensCache.ApiTokensCache(TestLog.NoOp, environment, cacheService),
                cacheService.CacheUserRegistryApiKeyRepository);
        }

        [Fact]
        public void AWellFormedKeyWhoseHashWasNeverAddedIsNotFound()
        {
            var (cache, _) = Build();
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", Secret);

            var act = () => cache.ValidateApiKeyAndReturnAuthenticatedUser(issued.ApiKey);

            act.Should().Throw<KeyNotFoundException>().WithMessage("Not found");
        }

        [Fact]
        public void AMalformedKeyAndAKeyUnderAnotherSecretBothFailAsAParseError()
        {
            var (cache, _) = Build();
            var otherSecret = ApiKeyHelper.Generate("ZzTestApiUser", "ZzTestAnotherSecret0123456789");

            foreach (var key in new[] { "not-a-key", otherSecret.ApiKey })
            {
                var act = () => cache.ValidateApiKeyAndReturnAuthenticatedUser(key);

                var thrown = act.Should().Throw<Exception>().WithMessage("Parse Error.").Which;
                thrown.Should().NotBeOfType<KeyNotFoundException>();
            }
        }

        [Fact]
        public void TheSetAndRemoveEventsAddAndRemoveAKeyAndRemovingAnUnknownHashIsHarmless()
        {
            var (cache, repository) = Build();
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", Secret);

            repository.HandleSetMessage(new RedisValue(issued.ApiKeyHash));

            cache.ValidateApiKeyAndReturnAuthenticatedUser(issued.ApiKey).Should().Be("ZzTestApiUser");

            repository.HandleRemoveMessage(new RedisValue(issued.ApiKeyHash));

            var act = () => cache.ValidateApiKeyAndReturnAuthenticatedUser(issued.ApiKey);
            act.Should().Throw<KeyNotFoundException>();

            var removeUnknown = () => repository.HandleRemoveMessage(new RedisValue("ZzTestUnknownHash"));
            removeUnknown.Should().NotThrow();
        }
    }
}