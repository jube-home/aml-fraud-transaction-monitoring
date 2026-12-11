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
using FluentAssertions;
using Jube.Cache.Resp;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.AbstractionRuleCaching;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Xunit;
using Model = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Workers.AbstractionRuleCaching
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class AbstractionRuleCachingCacheServiceAuditTests
    {
        private static readonly Guid modelGuid = Guid.Parse("11112222-3333-4444-5555-666677778888");

        private static (Model Model, FakeHybridResilientRespDatabase Resp) NewModel()
        {
            var cache = TestCacheService.Create(out var resp);
            cache.CacheAbstractionRepository = new CacheAbstractionRepository(resp, TestLog.NoOp);
            var model = new Model
            {
                Instance = { TenantRegistryId = 7, Guid = modelGuid },
                Services = { Log = TestLog.NoOp, CacheService = cache }
            };

            return (model, resp);
        }

        private static KeyValuePair<int, List<DictionaryNoBoxing<string>>> NoMatches() => new(1, []);

        private static EntityAnalysisModelAbstractionRule Rule() => new() { Name = "ZzTestRule" };

        private static DistinctSearchKey SearchKey(string ttlInterval) => new()
        {
            SearchKey = "AccountId",
            SearchKeyCacheTtlInterval = ttlInterval,
            SearchKeyCacheTtlValue = 10
        };

        [Fact]
        public async Task AZeroAbstractionWithNothingCachedStoresNothingAsync()
        {
            var (model, _) = NewModel();
            var service = new AbstractionRuleCachingCacheService(model);

            await service.CacheServiceUpsertOrDeleteSearchKeyValueAsync(SearchKey("h"), "ZzTestWp3Acc3", NoMatches(),
                Rule(), 0);

            (await model.Services.CacheService.CacheAbstractionRepository.GetPreferReplicaAsync(7, modelGuid,
                "ZzTestRule", "AccountId", "ZzTestWp3Acc3")).Should().BeNull();
        }

        [Fact]
        public async Task APositiveAbstractionWithNothingCachedIsInsertedAsync()
        {
            var (model, _) = NewModel();
            var service = new AbstractionRuleCachingCacheService(model);

            await service.CacheServiceUpsertOrDeleteSearchKeyValueAsync(SearchKey("h"), "ZzTestWp3Acc3", NoMatches(),
                Rule(), 2.5);

            (await model.Services.CacheService.CacheAbstractionRepository.GetPreferReplicaAsync(7, modelGuid,
                "ZzTestRule", "AccountId", "ZzTestWp3Acc3")).Should().Be(2.5);
        }

        [Fact]
        public async Task AZeroAbstractionOverACachedValueDeletesItAsync()
        {
            var (model, _) = NewModel();
            var service = new AbstractionRuleCachingCacheService(model);
            await service.CacheServiceUpsertOrDeleteSearchKeyValueAsync(SearchKey("h"), "ZzTestWp3Acc3", NoMatches(),
                Rule(), 2.5);

            await service.CacheServiceUpsertOrDeleteSearchKeyValueAsync(SearchKey("h"), "ZzTestWp3Acc3", NoMatches(),
                Rule(), 0);

            (await model.Services.CacheService.CacheAbstractionRepository.GetPreferReplicaAsync(7, modelGuid,
                "ZzTestRule", "AccountId", "ZzTestWp3Acc3")).Should().BeNull();
        }

        [Fact]
        public async Task APositiveAbstractionOverACachedValueReplacesItAsync()
        {
            var (model, _) = NewModel();
            var service = new AbstractionRuleCachingCacheService(model);
            await service.CacheServiceUpsertOrDeleteSearchKeyValueAsync(SearchKey("h"), "ZzTestWp3Acc3", NoMatches(),
                Rule(), 2.5);

            await service.CacheServiceUpsertOrDeleteSearchKeyValueAsync(SearchKey("h"), "ZzTestWp3Acc3", NoMatches(),
                Rule(), 7);

            (await model.Services.CacheService.CacheAbstractionRepository.GetPreferReplicaAsync(7, modelGuid,
                "ZzTestRule", "AccountId", "ZzTestWp3Acc3")).Should().Be(7);
        }

        [Fact]
        public async Task ASearchKeyNeverCachedHasNoExpiredKeysAndMakesNoCacheCallAsync()
        {
            var (model, resp) = NewModel();
            var calls = 0;
            resp.OnCall = _ => calls++;
            var service = new AbstractionRuleCachingCacheService(model);

            var expired = await service.CacheServiceGetExpiredCacheKeysAsync(SearchKey("h"));

            expired.Should().BeEmpty();
            calls.Should().Be(0);
        }

        [Theory]
        [InlineData("s")]
        [InlineData("n")]
        [InlineData("h")]
        [InlineData("x")]
        public async Task OnlyKeysNotUpdatedSinceTheTtlThresholdAreExpiredAsync(string interval)
        {
            var (model, _) = NewModel();
            await model.Services.CacheService.CachePayloadLatestRepository.UpsertAsync(7, modelGuid,
                DateTime.UtcNow, Guid.NewGuid(), "AccountId", "A1");
            var service = new AbstractionRuleCachingCacheService(model);
            var unit = interval switch
            {
                "s" => TimeSpan.FromSeconds(1),
                "n" => TimeSpan.FromMinutes(1),
                "h" => TimeSpan.FromHours(1),
                _ => TimeSpan.FromDays(1)
            };

            model.Dependencies.LastAbstractionRuleCache["AccountId"] = DateTime.UtcNow + unit * 30;
            var expiredWhenThresholdIsInTheFuture = await service.CacheServiceGetExpiredCacheKeysAsync(
                SearchKey(interval));
            model.Dependencies.LastAbstractionRuleCache["AccountId"] = DateTime.UtcNow + unit * 5;
            var expiredWhenThresholdIsInThePast = await service.CacheServiceGetExpiredCacheKeysAsync(
                SearchKey(interval));

            expiredWhenThresholdIsInTheFuture.Should().Equal("A1");
            expiredWhenThresholdIsInThePast.Should().BeEmpty();
        }
    }
}
