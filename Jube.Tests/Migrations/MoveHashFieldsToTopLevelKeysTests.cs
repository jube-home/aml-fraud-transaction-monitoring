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
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using Jube.Cache;
using Jube.Cache.Resp.Models;
using Jube.Cache.Resp.Serialization;
using Jube.Cache.Resp.Serialization.DictionaryNoBoxing.MessagePack.Models;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Data.Schema;
using Jube.Dictionary;
using Jube.Migrations.Baseline;
using Jube.Migrations.Branches.VueVapor;
using Jube.Migrations.Branches.VueVapor.Helpers;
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
    public sealed class MoveHashFieldsToTopLevelKeysTests : IAsyncLifetime
    {
        private const long Version = 2026120212000400;
        private static readonly TimeSpan lease = TimeSpan.FromSeconds(60);

        private static readonly string[] families =
        [
            "Payload", "InvokeIdempotency", "InvokeIdempotencyKey", "InvokeIdempotencyReferenceDate",
            "InvokeIdempotencyResponse", "InvokeIdempotencyTakeover"
        ];

        private readonly DatabaseFixture fx = new();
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
                    Name = $"{DatabaseFixture.Prefix}HashFieldMove{Guid.NewGuid():N}",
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

            foreach (var (tenant, model) in models.Append((tenants[0], unknownModel)))
            {
                foreach (var family in families)
                {
                    await RespHashSnapshot.DeleteAsync(cacheService.ConnectionMultiplexer,
                        $"{family}:{tenant}:{model:N}");
                }
            }

            await using (var db = fx.GetDbContext())
            {
                await db.EntityAnalysisModel.Where(w => tenants.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
                await db.GetTable<TenantRegistry>().Where(w => tenants.Contains(w.Id)).DeleteAsync();
            }

            await cacheService.DisposeAsync();
            await rowLock!.DisposeAsync();
        }

        private static string PayloadKey((int Tenant, Guid Model) model)
        {
            return $"Payload:{model.Tenant}:{model.Model:N}";
        }

        private static string RecordKey((int Tenant, Guid Model) model)
        {
            return $"InvokeIdempotency:{model.Tenant}:{model.Model:N}";
        }

        private static string BindingKey((int Tenant, Guid Model) model)
        {
            return $"InvokeIdempotencyKey:{model.Tenant}:{model.Model:N}";
        }

        private static string NewHash()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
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
            new MoveHashFieldsToTopLevelKeys(cacheService!, MigrationEnvironment(offload), TestLog.NoOp).Up();
        }

        private static HashEntry[] Records(int count)
        {
            return
            [
                .. Enumerable.Range(0, count).Select(index => new HashEntry(
                    index < 20 ? $"{new string('0', 58)}E{index:D5}" : NewHash(),
                    new InvokeIdempotencyRecord(Guid.NewGuid(), (InvokeIdempotencyState)(index % 3), index,
                        index % 2 == 0 ? NewHash() : null).ToBytes()))
            ];
        }

        private static HashEntry[] Bindings(int count)
        {
            return
            [
                .. Enumerable.Range(0, count)
                    .Select(_ => new HashEntry(NewHash(), Encoding.UTF8.GetBytes(NewHash())))
            ];
        }

        private async Task<Dictionary<string, Dictionary<string, string>>> SeedPayloadsAsync()
        {
            int[] counts = [0, 1, 1000, 2500, 1001, 7, 0, 3];
            var expected = new Dictionary<string, Dictionary<string, string>>();

            for (var i = 0; i < models.Count; i++)
            {
                expected[PayloadKey(models[i])] = await RespHashSnapshot.SeedAsync(Database, PayloadKey(models[i]),
                    RespHashSnapshot.Entries(counts[i], i == 3 ? 4 * 1024 * 1024 : 0));
            }

            return expected;
        }

        private async Task<Dictionary<string, Dictionary<string, string>>> SeedIdempotencyAsync()
        {
            int[] counts = [0, 1, 9999, 25000, 10001, 10000, 0, 3];
            var expected = new Dictionary<string, Dictionary<string, string>>();

            for (var i = 0; i < models.Count; i++)
            {
                expected[RecordKey(models[i])] = await RespHashSnapshot.SeedAsync(Database, RecordKey(models[i]),
                    Records(counts[i]));
                expected[BindingKey(models[i])] = await RespHashSnapshot.SeedAsync(Database, BindingKey(models[i]),
                    Bindings(counts[(i + 3) % counts.Length]));
            }

            return expected;
        }

        private async Task ShouldAllHaveMovedAsync(Dictionary<string, Dictionary<string, string>> expected)
        {
            foreach (var (key, fields) in expected)
            {
                await RespHashSnapshot.ShouldHaveMovedAsync(cacheService!.ConnectionMultiplexer, key, fields);

                foreach (var field in fields.Keys.Take(3))
                {
                    (await Database.KeyTimeToLiveAsync($"{key}:{field}")).Should().BeNull();
                }
            }
        }

        private async Task ShouldAllBeUntouchedAsync(Dictionary<string, Dictionary<string, string>> expected)
        {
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

        private async Task<PlatformHold> HoldAsync()
        {
            await using var db = fx.GetDbContext();

            return await new PlatformHoldRepository(db).GetAsync();
        }

        [RespFact]
        public async Task OneHoldCoversThePayloadsAndTheIdempotencyRecordsAndIsReleasedWhenBothHaveMovedAsync()
        {
            var field = Guid.NewGuid().ToString("N");
            var hash = NewHash();
            await Database.HashSetAsync(PayloadKey(models[0]), field, "payload");
            await Database.HashSetAsync(RecordKey(models[0]), hash, "record");

            Migrate();

            ((string?)await Database.StringGetAsync($"{PayloadKey(models[0])}:{field}")).Should().Be("payload");
            ((string?)await Database.StringGetAsync($"{RecordKey(models[0])}:{hash}")).Should().Be("record");
            (await Database.KeyExistsAsync(PayloadKey(models[0]))).Should().BeFalse();
            (await Database.KeyExistsAsync(RecordKey(models[0]))).Should().BeFalse();
            (await HoldAsync()).Held.Should().BeFalse();
        }

        [RespFact]
        public async Task AHoldLeftByAnEarlierRunOfTheMoveIsReleasedWhenNothingIsLeftToMoveAsync()
        {
            await using (var db = fx.GetDbContext())
            {
                var holds = new PlatformHoldRepository(db);
                var hold = await holds.GetAsync();

                (await holds.SetAsync(true, TopLevelKeyMove.HoldReason, hold.Version, "Administrator")).Should()
                    .Be(PlatformHoldWriteOutcome.Written);
            }

            Migrate();

            (await HoldAsync()).Held.Should().BeFalse();
        }

        [RespFact]
        public async Task EveryPayloadHashOfEveryTenantIsMovedAndAHashOfAnUnknownModelIsLeftAsync()
        {
            var expected = await SeedPayloadsAsync();
            var unknownKey = PayloadKey((tenants[0], unknownModel));
            await Database.HashSetAsync(unknownKey, "field", "value");

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
            ((string?)await Database.HashGetAsync(unknownKey, "field")).Should().Be("value");
            (await Database.KeyExistsAsync($"{unknownKey}:field")).Should().BeFalse();

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
        }

        [RespFact]
        public async Task EveryIdempotencyHashOfEveryTenantIsMovedAndAHashOfAnUnknownModelIsLeftAsync()
        {
            var expected = await SeedIdempotencyAsync();
            var unknown = RecordKey((tenants[0], unknownModel));
            var index = $"InvokeIdempotencyReferenceDate:{models[0].Tenant}:{models[0].Model:N}";
            await Database.HashSetAsync(unknown, "field", "value");
            await Database.SortedSetAddAsync(index, "member", 1);

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
            ((string?)await Database.HashGetAsync(unknown, "field")).Should().Be("value");
            (await Database.KeyExistsAsync($"{unknown}:field")).Should().BeFalse();
            (await Database.SortedSetScoreAsync(index, "member")).Should().Be(1);

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
        }

        [RespFact]
        public async Task AMovePartlyDoneByAnEarlierRunIsFinishedToTheSameEndAsync()
        {
            var expected = await SeedIdempotencyAsync();
            var key = RecordKey(models[3]);
            var fields = (await Database.HashGetAllAsync(key)).Take(12000).ToArray();

            foreach (var field in fields)
            {
                await Database.StringSetAsync($"{key}:{field.Name}", field.Value);
            }

            await Database.HashDeleteAsync(key, [.. fields.Take(10000).Select(field => field.Name)]);

            Migrate();

            await ShouldAllHaveMovedAsync(expected);
        }

        [RespFact]
        public async Task WithTheOffloadOnNothingChangesAsync()
        {
            var payloads = await SeedPayloadsAsync();
            var idempotency = await SeedIdempotencyAsync();

            Migrate(true);

            await ShouldAllBeUntouchedAsync(payloads);
            await ShouldAllBeUntouchedAsync(idempotency);
        }

        [Fact]
        public void WithNoRespConnectionTheMigrationDoesNothing()
        {
            var inert = TestCacheService.Create(out _);

            var up = () => new MoveHashFieldsToTopLevelKeys(inert, MigrationEnvironment(), TestLog.NoOp).Up();

            up.Should().NotThrow();
        }

        [RespFact]
        public async Task AFailedPayloadMoveIsNotRecordedAsAppliedAndTheNextRunFinishesAsync()
        {
            var expected = await SeedPayloadsAsync();

            await AFailedRunIsNotRecordedAndTheNextRunFinishesAsync(expected, PayloadKey(models[5]));
        }

        [RespFact]
        public async Task AFailedIdempotencyMoveIsNotRecordedAsAppliedAndTheNextRunFinishesAsync()
        {
            var expected = await SeedIdempotencyAsync();

            await AFailedRunIsNotRecordedAndTheNextRunFinishesAsync(expected, BindingKey(models[5]));
        }

        private async Task AFailedRunIsNotRecordedAndTheNextRunFinishesAsync(
            Dictionary<string, Dictionary<string, string>> expected, string blocked)
        {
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

                await Database.HashSetAsync(PayloadKey(models[0]), entry.ToString("N"), stream.ToArray());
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

        [RespFact]
        public async Task ARequestClaimedBeforeTheMoveIsRefusedAsARepeatAfterItAsync()
        {
            await cacheService!.StartAsync(new TaskCoordinator(cancellationTokenProvider), (_, _) => { });
            var model = models[0];
            var repository = cacheService.CacheInvokeIdempotencyRepository;
            var now = DateTime.UtcNow;
            var completed = (Hash: NewHash(), Key: NewHash(), Entry: Guid.NewGuid());
            var inFlight = (Hash: NewHash(), Entry: Guid.NewGuid());
            var failed = (Hash: NewHash(), Entry: Guid.NewGuid());
            var old = (Hash: NewHash(), Key: NewHash());

            await SeedOldLayoutAsync(completed.Hash, completed.Entry, InvokeIdempotencyState.Completed, now,
                completed.Key);
            await SeedOldLayoutAsync(inFlight.Hash, inFlight.Entry, InvokeIdempotencyState.InFlight, now);
            await SeedOldLayoutAsync(failed.Hash, failed.Entry, InvokeIdempotencyState.Failed, now);
            await SeedOldLayoutAsync(old.Hash, Guid.NewGuid(), InvokeIdempotencyState.Completed, now.AddDays(-10),
                old.Key);

            Migrate();

            (await ClaimAsync(completed.Hash, completed.Key)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Completed, completed.Entry));
            (await ClaimAsync(NewHash(), completed.Key)).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.KeyMismatch);
            (await ClaimAsync(inFlight.Hash)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight, inFlight.Entry));
            (await ClaimAsync(failed.Hash)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver, failed.Entry));

            (await repository.DeleteByReferenceDateAsync(model.Tenant, model.Model, now.AddDays(-1), 100,
                TimeSpan.FromHours(1), now)).Should().Be(1);

            (await ClaimAsync(NewHash(), old.Key)).Outcome.Should().Be(InvokeIdempotencyOutcome.Claimed);
            (await ClaimAsync(old.Hash)).Outcome.Should().Be(InvokeIdempotencyOutcome.Claimed);
            return;

            async Task SeedOldLayoutAsync(string hash, Guid entry, InvokeIdempotencyState state, DateTime at,
                string? key = null)
            {
                await Database.HashSetAsync(RecordKey(model), hash,
                    new InvokeIdempotencyRecord(entry, state, new DateTimeOffset(at).ToUnixTimeMilliseconds(), key!)
                        .ToBytes());
                await Database.SortedSetAddAsync($"InvokeIdempotencyReferenceDate:{model.Tenant}:{model.Model:N}",
                    hash, new DateTimeOffset(at).ToUnixTimeMilliseconds());

                if (key != null)
                {
                    await Database.HashSetAsync(BindingKey(model), key, hash);
                }
            }

            Task<InvokeIdempotencyClaim> ClaimAsync(string hash, string? key = null)
            {
                return repository.TryClaimAsync(model.Tenant, model.Model, hash, Guid.NewGuid(), now, lease, now,
                    key!);
            }
        }
    }
}