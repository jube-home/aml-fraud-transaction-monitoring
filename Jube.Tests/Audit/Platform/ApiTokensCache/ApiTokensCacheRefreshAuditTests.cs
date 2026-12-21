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

using System.Linq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Cache.Resp.CacheUserRegistryApiKey;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.TaskCancellation;
using LinqToDB;
using Xunit;

namespace Jube.Test.Audit.Platform.ApiTokensCache
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ApiTokensCacheRefreshAuditTests(DatabaseFixture fixture)
    {
        private Jube.Service.ApiTokensCache.ApiTokensCache Build()
        {
            var cacheService = TestCacheService.Create(out var resp);
            cacheService.CacheUserRegistryApiKeyRepository = new CacheUserRegistryApiKeyRepository(resp, TestLog.NoOp);

            var environment = PlatformEnvironment.Create(fixture.ConnectionString);

            return new Jube.Service.ApiTokensCache.ApiTokensCache(TestLog.NoOp, environment, cacheService);
        }

        private static Task RefreshAsync(Jube.Service.ApiTokensCache.ApiTokensCache cache)
        {
            var method = typeof(Jube.Service.ApiTokensCache.ApiTokensCache).GetMethod("FetchKeysFromDatabaseAsync",
                BindingFlags.Instance | BindingFlags.NonPublic)!;

            return (Task)method.Invoke(cache, [CancellationToken.None])!;
        }

        [Fact]
        public async Task AKeyInTheDatabaseValidatesAfterARefreshAndNotAfterItIsSoftDeletedAndRefreshedAgainAsync()
        {
            var name = $"ZzTestApiKeyUser{Guid.NewGuid():N}";
            var userId = await AuditUsers.InsertAsync(fixture, name);
            var issued = ApiKeyHelper.Generate(name, PlatformEnvironment.ApiHmacKey);
            var keyId = await AuditUsers.InsertApiKeyAsync(fixture, userId, issued.ApiKeyHash);
            var cache = Build();

            await RefreshAsync(cache);

            cache.ValidateApiKeyAndReturnAuthenticatedUser(issued.ApiKey).Should().Be(name);

            await using (var db = fixture.GetDbContext())
            {
                await db.UserRegistryApiKey.Where(w => w.Id == keyId).Set(s => s.Deleted, (byte?)1).UpdateAsync();
            }

            await RefreshAsync(cache);

            var act = () => cache.ValidateApiKeyAndReturnAuthenticatedUser(issued.ApiKey);
            act.Should().Throw<KeyNotFoundException>();
        }

        [Fact]
        public async Task StartAsyncLoadsTheKeysOnItsFirstPassAndStopsWhenCancelledAsync()
        {
            var name = $"ZzTestApiKeyUser{Guid.NewGuid():N}";
            var userId = await AuditUsers.InsertAsync(fixture, name);
            var issued = ApiKeyHelper.Generate(name, PlatformEnvironment.ApiHmacKey);
            await AuditUsers.InsertApiKeyAsync(fixture, userId, issued.ApiKeyHash);
            var cache = Build();

            var provider = new CancellationTokenProvider();
            var coordinator = new TaskCoordinator(provider);

            var running = cache.StartAsync(coordinator);

            var deadline = DateTime.UtcNow.AddSeconds(60);
            var validated = false;

            while (!validated && DateTime.UtcNow < deadline)
            {
                try
                {
                    validated = cache.ValidateApiKeyAndReturnAuthenticatedUser(issued.ApiKey) == name;
                }
                catch (KeyNotFoundException)
                {
                    await Task.Yield();
                }
            }

            provider.Cancel();
            await running.WaitAsync(TimeSpan.FromSeconds(30));

            validated.Should().BeTrue();
        }
    }
}