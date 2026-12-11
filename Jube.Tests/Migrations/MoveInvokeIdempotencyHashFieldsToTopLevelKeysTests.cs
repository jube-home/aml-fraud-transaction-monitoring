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
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using Jube.Cache;
using Jube.Cache.Resp.Models;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Schema;
using Jube.Migrations.Baseline;
using Jube.Migrations.Branches.VueVapor;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Data;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class MoveInvokeIdempotencyHashFieldsToTopLevelKeysTests : IAsyncLifetime
    {
        private const long Version = 2026120212000500;
        private static readonly TimeSpan lease = TimeSpan.FromSeconds(60);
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
                    Name = $"{DatabaseFixture.Prefix}IdempotencyMove{Guid.NewGuid():N}",
                    CreatedDate = DateTime.UtcNow
                });

                tenants.Add(tenantRegistryId);

                for (var model = 0; model < 4; model++)
                {
                    var guid = Guid.NewGuid();

                    await db.InsertAsync(new EntityAnalysisModel
                    {
                        Name = $"{DatabaseFixture.Prefix}Idem{guid:N}"[..40], Guid = guid,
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
                foreach (var family in new[]
                         {
                             "InvokeIdempotency", "InvokeIdempotencyKey", "InvokeIdempotencyReferenceDate",
                             "InvokeIdempotencyResponse", "InvokeIdempotencyTakeover"
                         })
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
            new MoveInvokeIdempotencyHashFieldsToTopLevelKeys(cacheService!, MigrationEnvironment(offload),
                TestLog.NoOp).Up();
        }

        private static HashEntry[] Records(int count)
        {
            return [.. Enumerable.Range(0, count).Select(index => new HashEntry(
                index < 20 ? $"{new string('0', 58)}E{index:D5}" : NewHash(),
                new InvokeIdempotencyRecord(Guid.NewGuid(), (InvokeIdempotencyState)(index % 3), index,
                    index % 2 == 0 ? NewHash() : null).ToBytes()))];
        }

        private static HashEntry[] Bindings(int count)
        {
            return [.. Enumerable.Range(0, count)
                .Select(_ => new HashEntry(NewHash(), Encoding.UTF8.GetBytes(NewHash())))];
        }

        private async Task<Dictionary<string, Dictionary<string, string>>> SeedAsync()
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

        [RespFact]
        public async Task TheHoldEngagedForThePayloadMoveIsCarriedUntilTheIdempotencyRecordsHaveMovedAsync()
        {
            var payload = $"Payload:{models[0].Tenant}:{models[0].Model:N}";
            var field = Guid.NewGuid().ToString("N");
            await Database.HashSetAsync(payload, field, "payload");
            await Database.HashSetAsync(RecordKey(models[0]), NewHash(), "record");

            new MovePayloadHashFieldsToTopLevelKeys(cacheService!, MigrationEnvironment(), TestLog.NoOp).Up();

            var between = await HoldAsync();
            Migrate();
            var after = await HoldAsync();
            await Database.KeyDeleteAsync($"{payload}:{field}");

            between.Held.Should().BeTrue("the idempotency records have not moved yet");
            after.Held.Should().BeFalse();
        }

        [RespFact]
        public async Task ACarriedHoldIsReleasedWhenTheIdempotencyMigrationHasNothingLeftToMoveAsync()
        {
            var payload = $"Payload:{models[0].Tenant}:{models[0].Model:N}";
            var field = Guid.NewGuid().ToString("N");
            await Database.HashSetAsync(payload, field, "payload");
            await Database.HashSetAsync(RecordKey(models[0]), NewHash(), "record");

            new MovePayloadHashFieldsToTopLevelKeys(cacheService!, MigrationEnvironment(), TestLog.NoOp).Up();

            await Database.KeyDeleteAsync(RecordKey(models[0]));
            Migrate();
            await Database.KeyDeleteAsync($"{payload}:{field}");

            (await HoldAsync()).Held.Should().BeFalse();
        }

        private async Task<PlatformHold> HoldAsync()
        {
            await using var db = fx.GetDbContext();

            return await new PlatformHoldRepository(db).GetAsync();
        }

        [RespFact]
        public async Task EveryModelOfEveryTenantIsMovedAndAHashOfAnUnknownModelIsLeftAsync()
        {
            var expected = await SeedAsync();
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
            var expected = await SeedAsync();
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

            var up = () => new MoveInvokeIdempotencyHashFieldsToTopLevelKeys(inert, MigrationEnvironment(),
                TestLog.NoOp).Up();

            up.Should().NotThrow();
        }

        [RespFact]
        public async Task AFailedRunIsNotRecordedAsAppliedAndTheNextRunFinishesAsync()
        {
            var expected = await SeedAsync();
            var blocked = BindingKey(models[5]);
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
