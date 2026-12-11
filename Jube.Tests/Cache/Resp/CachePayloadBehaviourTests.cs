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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dictionary;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache.Resp
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CachePayloadBehaviourTests : IAsyncLifetime
    {
        private readonly List<CacheService> services = [];
        private readonly List<Guid> modelGuids = [];
        private readonly CancellationTokenProvider cancellationTokenProvider = new();

        private static string ConnectionString =>
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ??
            "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=SuperSecretPasswordToChangeForPg;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            cancellationTokenProvider.Cancel();

            foreach (var service in services)
            {
                await service.DisposeAsync();
            }

            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(ConnectionString, TestLog.NoOp);

            var batchIds = await dbContext.GetTable<CachePayloadRemovalBatch>()
                .Where(w => modelGuids.Contains(w.EntityAnalysisModelGuid))
                .Select(s => s.Id).ToListAsync();

            await dbContext.GetTable<CachePayloadRemovalBatchEntry>()
                .Where(w => batchIds.Contains(w.CachePayloadRemovalBatchId)).DeleteAsync();
            await dbContext.GetTable<CachePayloadRemovalBatchResponseTime>()
                .Where(w => batchIds.Contains(w.CachePayloadRemovalBatchId)).DeleteAsync();
            await dbContext.GetTable<CachePayloadRemovalBatch>()
                .Where(w => batchIds.Contains(w.Id)).DeleteAsync();
        }

        private async Task<CacheService> StartAsync(bool localCache = false, bool fill = false,
            bool compression = false, bool countsAndBytes = true, bool publishSubscribe = false,
            bool offload = false)
        {
            var cacheService = new CacheService(Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!,
                () => ConnectionString,
                new ConcurrentDictionary<Guid, TaskCompletionSource<Jube.Cache.Resp.Callback.Callback>>(), 1000,
                localCache, fill, 100_000_000, compression, countsAndBytes, publishSubscribe, offload,
                TimeSpan.FromHours(1), false, TestLog.NoOp);

            services.Add(cacheService);

            await cacheService.StartAsync(new TaskCoordinator(cancellationTokenProvider), (_, _) => { });

            return cacheService;
        }

        private (int Tenant, Guid Model) NewModel()
        {
            var model = Guid.NewGuid();
            modelGuids.Add(model);

            return (Random.Shared.Next(1_000_000, int.MaxValue), model);
        }

        private static DictionaryNoBoxing<int> Payload(string value)
        {
            var payload = new DictionaryNoBoxing<int>();
            payload.Add(1, value);
            payload.Add(2, 42);
            payload.Add(3, 1.5d);

            return payload;
        }

        private static Task<Dictionary<string, DictionaryNoBoxing<int>>> ReadAsync(CacheService cacheService,
            int tenant, Guid model, params Guid[] entries)
        {
            return cacheService.CachePayloadRepository.GetPayloadBatchAsync(tenant, model,
                [.. entries.Select(s => new RedisValue(s.ToString("N")))], Guid.NewGuid());
        }

        private static async Task<long> CounterAsync(CacheService cacheService, string name, int tenant, Guid model)
        {
            var value = await cacheService.ResilientRespResilientRespDatabase.HashGetAsync($"{name}:{tenant}",
                model.ToString("N"));

            return value.IsNull ? 0 : long.Parse(value.ToString(), CultureInfo.InvariantCulture);
        }

        private static async Task EventuallyAsync(Func<bool> condition)
        {
            for (var i = 0; i < 200 && !condition(); i++)
            {
                await Task.Delay(50);
            }

            condition().Should().BeTrue();
        }

        [RespTheory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public async Task StoredPayloadsAreReadBackAndAMissingOneIsSkippedAsync(bool compression, bool offload)
        {
            var writer = await StartAsync(compression: compression, offload: offload);
            var reader = await StartAsync(compression: compression, offload: offload);
            var (tenant, model) = NewModel();
            var first = Guid.NewGuid();
            var missing = Guid.NewGuid();
            var second = Guid.NewGuid();

            await writer.CachePayloadRepository.InsertAsync(tenant, model, Payload("first"), DateTime.UtcNow, first);
            await writer.CachePayloadRepository.InsertAsync(tenant, model, Payload("second"), DateTime.UtcNow, second);

            var result = await ReadAsync(reader, tenant, model, first, missing, second);

            result.Keys.Should().BeEquivalentTo(first.ToString("N"), second.ToString("N"));
            result[first.ToString("N")][1].AsString().Should().Be("first");
            result[second.ToString("N")][1].AsString().Should().Be("second");
            result[second.ToString("N")][2].AsInt().Should().Be(42);
            result[second.ToString("N")][3].AsDouble().Should().Be(1.5d);
        }

        [RespFact]
        public async Task AnotherModelDoesNotSeeThePayloadAsync()
        {
            var cacheService = await StartAsync();
            var (tenant, model) = NewModel();
            var entry = Guid.NewGuid();

            await cacheService.CachePayloadRepository.InsertAsync(tenant, model, Payload("mine"), DateTime.UtcNow,
                entry);

            (await ReadAsync(cacheService, tenant, Guid.NewGuid(), entry)).Should().BeEmpty();
            (await ReadAsync(cacheService, tenant + 1, model, entry)).Should().BeEmpty();
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ASecondWriteOfOneEntryReplacesTheFirstAsync(bool offload)
        {
            var cacheService = await StartAsync(offload: offload);
            var (tenant, model) = NewModel();
            var entry = Guid.NewGuid();

            await cacheService.CachePayloadRepository.InsertAsync(tenant, model, Payload("before"), DateTime.UtcNow,
                entry);
            await cacheService.CachePayloadRepository.UpsertAsync(tenant, model, Payload("after"), DateTime.UtcNow,
                entry);

            (await ReadAsync(cacheService, tenant, model, entry))[entry.ToString("N")][1].AsString()
                .Should().Be("after");
        }

        [RespFact]
        public async Task APayloadOfSeveralMegabytesIsReadBackWholeAsync()
        {
            var cacheService = await StartAsync();
            var (tenant, model) = NewModel();
            var entry = Guid.NewGuid();
            var large = new string('x', 3 * 1024 * 1024) + "end";

            await cacheService.CachePayloadRepository.InsertAsync(tenant, model, Payload(large), DateTime.UtcNow,
                entry);

            (await ReadAsync(cacheService, tenant, model, entry))[entry.ToString("N")][1].AsString()
                .Should().Be(large);
        }

        [RespTheory]
        [InlineData(true, false)]
        [InlineData(false, false)]
        [InlineData(true, true)]
        [InlineData(false, true)]
        public async Task APruneRemovesExpiredPayloadsAndKeepsTheRestAsync(bool countsAndBytes, bool offload)
        {
            var cacheService = await StartAsync(countsAndBytes: countsAndBytes, offload: offload);
            var (tenant, model) = NewModel();
            var expired = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
            var survivor = Guid.NewGuid();

            await cacheService.CachePayloadRepository.InsertAsync(tenant, model, Payload("survivor"),
                new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc), survivor);

            var survivorBytes = await CounterAsync(cacheService, "PayloadBytes", tenant, model);

            foreach (var entry in expired)
            {
                await cacheService.CachePayloadRepository.InsertAsync(tenant, model, Payload("expired " + entry),
                    new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), entry);
            }

            if (countsAndBytes)
            {
                survivorBytes.Should().BePositive();
                (await CounterAsync(cacheService, "PayloadCount", tenant, model)).Should().Be(4);
                (await CounterAsync(cacheService, "PayloadBytes", tenant, model)).Should().BeGreaterThan(survivorBytes);
            }

            await cacheService.CachePayloadRepository.DeleteByReferenceDatePreferReplicaAsync(tenant, model,
                new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), 2);

            var result = await ReadAsync(cacheService, tenant, model, [.. expired, survivor]);

            result.Keys.Should().BeEquivalentTo(survivor.ToString("N"));

            if (countsAndBytes)
            {
                (await CounterAsync(cacheService, "PayloadCount", tenant, model)).Should().Be(1);
                (await CounterAsync(cacheService, "PayloadBytes", tenant, model)).Should().Be(survivorBytes);
            }
        }

        [RespFact]
        public async Task APayloadPublishedByOneInstanceReachesTheLocalCacheOfAnotherAndAPruneRemovesItAsync()
        {
            var writer = await StartAsync(true, publishSubscribe: true);
            var other = await StartAsync(true, publishSubscribe: true);
            var (tenant, model) = NewModel();
            var entry = Guid.NewGuid();
            var localCache = other.CachePayloadRepository.GetLocalCacheEntry($"Payload:{tenant}:{model:N}");

            await writer.CachePayloadRepository.InsertAsync(tenant, model, Payload("published"),
                new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), entry);

            await EventuallyAsync(() => localCache.HashSetSubscriptions == 1 &&
                                        localCache.LruCacheConcurrentSizedDictionary.TryGetValue(
                                            entry.ToString("N"), out _));

            (await ReadAsync(other, tenant, model, entry))[entry.ToString("N")][1].AsString().Should().Be("published");
            localCache.Misses.Should().Be(0);

            await writer.CachePayloadRepository.InsertPayloadJournalAndLedgerAsync(tenant, model, "AccountId", "A",
                new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), entry);
            await writer.CachePayloadRepository.DeleteByReferenceDatePreferReplicaAsync(tenant, model,
                new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), 100);

            await EventuallyAsync(() => localCache.HashRemoveSubscription >= 1);

            (await ReadAsync(other, tenant, model, entry)).Should().BeEmpty();
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TheStartupFillLoadsStoredPayloadsIntoTheLocalCacheAsync(bool offload)
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(ConnectionString, TestLog.NoOp);

            var model = await dbContext.EntityAnalysisModel
                .Where(w => w.Deleted == null || w.Deleted == 0).OrderBy(o => o.Id).FirstAsync();

            var tenant = model.TenantRegistryId.GetValueOrDefault();
            var writer = await StartAsync(offload: offload);
            var entries = Enumerable.Range(0, 450).Select(_ => Guid.NewGuid()).ToArray();
            var searchValue = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;

            foreach (var entry in entries)
            {
                await writer.CachePayloadRepository.InsertAsync(tenant, model.Guid, Payload(entry.ToString("N")), now,
                    entry);
                await writer.CachePayloadRepository.InsertPayloadJournalAndLedgerAsync(tenant, model.Guid,
                    "AccountId", searchValue, now, entry);
            }

            await writer.CachePayloadRepository.GetSortedSetKeysAsync(tenant, model.Guid, "AccountId", searchValue,
                1000, Guid.NewGuid());

            var filled = await StartAsync(true, true, offload: offload);

            await filled.CachePayloadRepository.FillTask.WaitAsync(TimeSpan.FromMinutes(2));

            var result = await ReadAsync(filled, tenant, model.Guid, entries);

            result.Should().HaveCount(entries.Length);
            result.Should().OnlyContain(o => o.Value[1].AsString() == o.Key);
            filled.CachePayloadRepository.GetLocalCacheEntry($"Payload:{tenant}:{model.Guid:N}").Misses.Should().Be(0);

            await writer.CachePayloadRepository.DeleteByReferenceDatePreferReplicaAsync(tenant, model.Guid,
                now.AddSeconds(1), 1000);
        }
    }
}
