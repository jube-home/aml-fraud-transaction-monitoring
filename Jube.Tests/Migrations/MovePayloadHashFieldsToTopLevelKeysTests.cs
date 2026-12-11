/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using Jube.Cache;
using Jube.Cache.Resp.Serialization;
using Jube.Cache.Resp.Serialization.DictionaryNoBoxing.MessagePack.Models;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Schema;
using Jube.Dictionary;
using Jube.Migrations.Baseline;
using Jube.Migrations.Branches.VueVapor;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Data;
using log4net;
using MessagePack;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class MovePayloadHashFieldsToTopLevelKeysTests : IAsyncLifetime
    {
        private readonly DatabaseFixture fx = new();
        private const long Version = 2026120212000400;
        private readonly List<(int Tenant, Guid Model)> models = [];
        private readonly List<int> tenants = [];
        private readonly Guid unknownModel = Guid.NewGuid();
        private readonly CancellationTokenProvider cancellationTokenProvider = new();
        private CacheService? cacheService;
        private PlatformHoldRowLock? rowLock;

        private IDatabase Database => cacheService!.ConnectionMultiplexer.GetDatabase();

        public async Task InitializeAsync()
        {
            var respConnectionString = Environment.GetEnvironmentVariable(RespFactAttribute.Variable);

            if (string.IsNullOrWhiteSpace(respConnectionString))
            {
                return;
            }

            rowLock = await PlatformHoldRowLock.EnterAsync(fx.ConnectionString);

            cacheService = new CacheService(respConnectionString, () => fx.ApplicationConnectionString,
                new ConcurrentDictionary<Guid, TaskCompletionSource<Jube.Cache.Resp.Callback.Callback>>(), 1000,
                false, false, 100_000_000, false, true, false, false, TimeSpan.FromHours(1), false, TestLog.NoOp);

            await using var db = fx.GetDbContext();

            for (var tenant = 0; tenant < 2; tenant++)
            {
                var tenantRegistryId = await db.InsertWithInt32IdentityAsync(new TenantRegistry
                {
                    Name = $"{DatabaseFixture.Prefix}PayloadMove{Guid.NewGuid():N}",
                    CreatedDate = DateTime.UtcNow
                });

                tenants.Add(tenantRegistryId);

                for (var model = 0; model < 4; model++)
                {
                    var guid = Guid.NewGuid();

                    await db.InsertAsync(new EntityAnalysisModel
                    {
                        Name = $"{DatabaseFixture.Prefix}Move{guid:N}"[..40], Guid = guid,
                        TenantRegistryId = tenantRegistryId, Active = 1, Deleted = model == 3 ? (byte)1 : (byte)0,
                        CreatedDate = DateTime.UtcNow
                    });

                    models.Add((tenantRegistryId, guid));
                }
            }
        }

        public async Task DisposeAsync()
        {
            cancellationTokenProvider.Cancel();

            if (cacheService == null)
            {
                return;
            }

            foreach (var (tenant, model) in models)
            {
                await RespHashSnapshot.DeleteAsync(cacheService.ConnectionMultiplexer, $"Payload:{tenant}:{model:N}");
            }

            await RespHashSnapshot.DeleteAsync(cacheService.ConnectionMultiplexer,
                $"Payload:{tenants[0]}:{unknownModel:N}");

            await using (var db = fx.GetDbContext())
            {
                await db.EntityAnalysisModel.Where(w => tenants.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
                await db.GetTable<TenantRegistry>().Where(w => tenants.Contains(w.Id)).DeleteAsync();
            }

            await cacheService.DisposeAsync();
            await rowLock!.DisposeAsync();
        }

        private static string Key((int Tenant, Guid Model) model)
        {
            return $"Payload:{model.Tenant}:{model.Model:N}";
        }

        private Jube.DynamicEnvironment.DynamicEnvironment MigrationEnvironment(bool offload = false)
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ApplicationConnectionString,
                ["RespHsetOffloadToPostgres"] = offload ? "True" : "False"
            });
        }

        private void Migrate(bool offload = false)
        {
            new MovePayloadHashFieldsToTopLevelKeys(cacheService!, MigrationEnvironment(offload), TestLog.NoOp).Up();
        }

        private async Task<Dictionary<string, Dictionary<string, string>>> SeedAsync()
        {
            int[] counts = [0, 1, 1000, 2500, 1001, 7, 0, 3];
            var expected = new Dictionary<string, Dictionary<string, string>>();

            for (var i = 0; i < models.Count; i++)
            {
                expected[Key(models[i])] = await RespHashSnapshot.SeedAsync(Database, Key(models[i]),
                    RespHashSnapshot.Entries(counts[i], i == 3 ? 4 * 1024 * 1024 : 0));
            }

            return expected;
        }

        private async Task ShouldAllHaveMovedAsync(Dictionary<string, Dictionary<string, string>> expected)
        {
            foreach (var (key, fields) in expected)
            {
                await RespHashSnapshot.ShouldHaveMovedAsync(cacheService!.ConnectionMultiplexer, key, fields);
            }
        }

        [RespFact]
        public async Task EveryModelOfEveryTenantIsMovedAndAHashOfAnUnknownModelIsLeftAsync()
        {
            var expected = await SeedAsync();
            var unknownKey = $"Payload:{tenants[0]}:{unknownModel:N}";
            await Database.HashSetAsync(unknownKey, "field", "value");

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
            ((string?)await Database.HashGetAsync(unknownKey, "field")).Should().Be("value");
            (await Database.KeyExistsAsync($"{unknownKey}:field")).Should().BeFalse();

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
        }

        [RespFact]
        public async Task WithTheOffloadOnNothingChangesAsync()
        {
            var expected = await SeedAsync();

            Migrate(true);

            foreach (var (key, fields) in expected)
            {
                (await Database.HashLengthAsync(key)).Should().Be(fields.Count);
                await RespHashSnapshot.ShouldHaveLostNothingAsync(Database, key, fields);

                foreach (var field in fields.Keys.Take(5))
                {
                    (await Database.KeyExistsAsync($"{key}:{field}")).Should().BeFalse();
                }
            }
        }

        [Fact]
        public void WithNoRespConnectionTheMigrationDoesNothing()
        {
            var inert = TestCacheService.Create(out _);

            var up = () => new MovePayloadHashFieldsToTopLevelKeys(inert, MigrationEnvironment(), TestLog.NoOp).Up();

            up.Should().NotThrow();
        }

        [RespFact]
        public async Task AFailedRunIsNotRecordedAsAppliedAndTheNextRunFinishesAsync()
        {
            var expected = await SeedAsync();
            var blocked = Key(models[5]);
            await Database.KeyDeleteAsync(blocked);
            await Database.StringSetAsync(blocked, "not a hash");
            expected.Remove(blocked);

            await using var db = fx.GetDbContext();
            await db.ExecuteAsync($"delete from \"VersionInfo\" where \"Version\" = {Version}");

            try
            {
                var failing = RunMigrator;

                failing.Should().Throw<Exception>();
                (await AppliedAsync()).Should().Be(0);
                (await new PlatformHoldRepository(db).GetAsync()).Held.Should().BeTrue();
            }
            finally
            {
                await Database.KeyDeleteAsync(blocked);
                RunMigrator();
            }

            (await AppliedAsync()).Should().Be(1);
            (await new PlatformHoldRepository(db).GetAsync()).Held.Should().BeFalse();
            await ShouldAllHaveMovedAsync(expected);
            return;

            Task<long> AppliedAsync()
            {
                return db.ExecuteAsync<long>($"select count(*) from \"VersionInfo\" where \"Version\" = {Version}");
            }
        }

        private void RunMigrator()
        {
            var environment = MigrationEnvironment();

            using var services = new ServiceCollection().AddFluentMigratorCore()
                .AddSingleton<IConventionSet>(new DefaultConventionSet(ApplicationSchema.Name, null))
                .AddSingleton(environment)
                .AddSingleton(cacheService!)
                .AddSingleton<ILog>(TestLog.NoOp)
                .ConfigureRunner(runner => runner
                    .AddPostgres11_0()
                    .WithGlobalConnectionString(fx.ConnectionString)
                    .ScanIn(typeof(AddActivationWatcherTableIndex).Assembly).For.Migrations())
                .BuildServiceProvider(false);

            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp(Version);
        }

        [RespFact]
        public async Task PayloadsCachedBeforeTheMoveAreFetchedAndPrunedAfterItAsync()
        {
            await cacheService!.StartAsync(new TaskCoordinator(cancellationTokenProvider), (_, _) => { });
            var (tenant, model) = models[0];
            var repository = cacheService.CachePayloadRepository;
            var old = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var recent = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
            var entries = new[] { (Guid.NewGuid(), old), (Guid.NewGuid(), recent) };
            var survivorBytes = 0;

            foreach (var (entry, referenceDate) in entries)
            {
                var payload = new DictionaryNoBoxing<int>();
                payload.Add(1, entry.ToString("N"));

                using var stream = new MemoryStream();

                await MessagePackSerializer.SerializeAsync(stream,
                    new EnvelopeDictionaryNoBoxing<int> { Version = 1, Data = payload },
                    MessagePackSerializerOptionsHelper.EnveloperMessagePackSerializerWithCompressionOptions(false));

                survivorBytes = stream.ToArray().Length;

                await Database.HashSetAsync(Key(models[0]), entry.ToString("N"), stream.ToArray());
                await Database.SortedSetAddAsync($"ReferenceDate:{tenant}:{model:N}", entry.ToString("N"),
                    new DateTimeOffset(referenceDate).ToUnixTimeMilliseconds());
                await Database.HashIncrementAsync($"PayloadCount:{tenant}", model.ToString("N"));
                await Database.HashIncrementAsync($"PayloadBytes:{tenant}", model.ToString("N"), survivorBytes);
                await repository.InsertPayloadJournalAndLedgerAsync(tenant, model, "AccountId", "A", referenceDate,
                    entry);
            }

            Migrate();

            var keys = await repository.GetSortedSetKeysAsync(tenant, model, "AccountId", "A", 100, Guid.NewGuid());
            var fetched = await repository.GetPayloadBatchAsync(tenant, model, keys, Guid.NewGuid());

            fetched.Should().HaveCount(2);
            fetched.Should().OnlyContain(pair => pair.Value[1].AsString() == pair.Key);

            await repository.DeleteByReferenceDatePreferReplicaAsync(tenant, model,
                new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), 100);

            (await repository.GetPayloadBatchAsync(tenant, model, keys, Guid.NewGuid())).Keys.Should()
                .Equal(entries[1].Item1.ToString("N"));
            ((string?)await Database.HashGetAsync($"PayloadCount:{tenant}", model.ToString("N"))).Should().Be("1");
            ((string?)await Database.HashGetAsync($"PayloadBytes:{tenant}", model.ToString("N"))).Should()
                .Be(survivorBytes.ToString(CultureInfo.InvariantCulture));
        }
    }
}
