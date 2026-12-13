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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache;
using Jube.Cache.Resp.Interfaces;
using Jube.Cache.Resp.Models;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache.Resp
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CacheInvokeIdempotencyBehaviourTests : IAsyncLifetime
    {
        private static readonly TimeSpan lease = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan minimumRetention = TimeSpan.FromHours(1);
        private readonly List<CacheService> services = [];
        private readonly List<(int Tenant, Guid Model)> models = [];
        private readonly CancellationTokenProvider cancellationTokenProvider = new();
        private readonly DateTime now = DateTime.UtcNow;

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
            if (services.Count > 0)
            {
                foreach (var (tenant, model) in models)
                {
                    await services[0].CacheInvokeIdempotencyRepository.DeleteByReferenceDateAsync(tenant, model,
                        now.AddYears(1), 1000, TimeSpan.Zero, now.AddYears(1));
                }
            }

            cancellationTokenProvider.Cancel();

            foreach (var service in services)
            {
                await service.DisposeAsync();
            }
        }

        private async Task<CacheService> StartServiceAsync(bool offload)
        {
            var cacheService = new CacheService(Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!,
                () => ConnectionString,
                new ConcurrentDictionary<Guid, TaskCompletionSource<Jube.Cache.Resp.Callback.Callback>>(), 1000,
                false, false, 100_000_000, false, true, false, offload, TimeSpan.FromHours(1), false,
                TestLog.NoOp);

            services.Add(cacheService);

            await cacheService.StartAsync(new TaskCoordinator(cancellationTokenProvider), (_, _) => { });

            return cacheService;
        }

        private async Task<ICacheInvokeIdempotencyRepository> StartAsync(bool offload)
        {
            return (await StartServiceAsync(offload)).CacheInvokeIdempotencyRepository;
        }

        private (int Tenant, Guid Model) NewModel()
        {
            var model = (Random.Shared.Next(1_000_000, int.MaxValue), Guid.NewGuid());
            models.Add(model);

            return model;
        }

        private static string NewHash()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        }

        private Task<InvokeIdempotencyClaim> ClaimAsync(ICacheInvokeIdempotencyRepository repository,
            (int Tenant, Guid Model) model, string hash, Guid entry, DateTime? at = null, string? key = null,
            DateTime? reference = null)
        {
            return repository.TryClaimAsync(model.Tenant, model.Model, hash, entry, reference ?? now, lease,
                at ?? now, key!);
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AClaimARepeatACompletionAndAReplayAreSeenByAnotherNodeAsync(bool offload)
        {
            var first = await StartAsync(offload);
            var second = await StartAsync(offload);
            var model = NewModel();
            var hash = NewHash();
            var key = NewHash();
            var entry = Guid.NewGuid();

            (await ClaimAsync(first, model, hash, entry, key: key)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed, entry, key));
            (await ClaimAsync(second, model, hash, Guid.NewGuid(), key: key)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight, entry));
            (await ClaimAsync(second, model, NewHash(), Guid.NewGuid(), key: key)).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.KeyMismatch);

            await first.CompleteAsync(model.Tenant, model.Model, hash, entry, [1, 2, 3], "application/json",
                TimeSpan.FromMinutes(5), now, key);

            (await ClaimAsync(second, model, hash, Guid.NewGuid(), now.AddDays(1), key)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Completed, entry));
            (await second.GetResponseAsync(model.Tenant, model.Model, entry)).Body.Should().Equal(1, 2, 3);
            (await ClaimAsync(second, (model.Tenant + 1, model.Model), hash, Guid.NewGuid())).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.Claimed);
            models.Add((model.Tenant + 1, model.Model));
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AFailedOrAbandonedRequestIsTakenOverAndAReleasedOneIsClaimedAfreshAsync(bool offload)
        {
            var repository = await StartAsync(offload);
            var model = NewModel();
            var hash = NewHash();
            var key = NewHash();
            var entry = Guid.NewGuid();

            await ClaimAsync(repository, model, hash, entry, key: key);
            await repository.FailAsync(model.Tenant, model.Model, hash, entry, now, key);

            (await ClaimAsync(repository, model, hash, Guid.NewGuid(), now.AddSeconds(1))).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver, entry, key));
            (await ClaimAsync(repository, model, hash, Guid.NewGuid(), now.AddSeconds(60))).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.InFlight);
            (await ClaimAsync(repository, model, hash, Guid.NewGuid(), now.AddSeconds(62))).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.TakenOver);

            await repository.ReleaseAsync(model.Tenant, model.Model, hash, key);

            var next = Guid.NewGuid();
            var other = NewHash();

            (await ClaimAsync(repository, model, other, next, key: key)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed, next, key));
            (await ClaimAsync(repository, model, hash, next)).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.Claimed);
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ConcurrentClaimsOfOneRequestHaveExactlyOneWinnerAsync(bool offload)
        {
            var first = await StartAsync(offload);
            var second = await StartAsync(offload);
            var model = NewModel();

            for (var round = 0; round < 10; round++)
            {
                var hash = NewHash();

                var claims = await Task.WhenAll(Enumerable.Range(0, 20).Select(index => Task.Run(() =>
                    ClaimAsync(index % 2 == 0 ? first : second, model, hash, Guid.NewGuid()))));

                var winner = claims.Should().ContainSingle(claim => claim.Outcome == InvokeIdempotencyOutcome.Claimed)
                    .Which;

                claims.Where(claim => claim != winner).Should().OnlyContain(claim =>
                    claim.Outcome == InvokeIdempotencyOutcome.InFlight &&
                    claim.EntityAnalysisModelInstanceEntryGuid == winner.EntityAnalysisModelInstanceEntryGuid);
            }
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ConcurrentBodiesUnderOneKeyHaveExactlyOneWinnerAndTheOthersStayFreeAsync(bool offload)
        {
            var repository = await StartAsync(offload);
            var model = NewModel();
            var key = NewHash();
            var hashes = Enumerable.Range(0, 20).Select(_ => NewHash()).ToArray();

            var claims = await Task.WhenAll(hashes.Select(hash => Task.Run(() =>
                ClaimAsync(repository, model, hash, Guid.NewGuid(), key: key))));

            claims.Count(claim => claim.Outcome == InvokeIdempotencyOutcome.Claimed).Should().Be(1);
            claims.Count(claim => claim.Outcome == InvokeIdempotencyOutcome.KeyMismatch).Should().Be(19);

            for (var i = 0; i < hashes.Length; i++)
            {
                (await ClaimAsync(repository, model, hashes[i], Guid.NewGuid())).Outcome.Should().Be(
                    claims[i].Outcome == InvokeIdempotencyOutcome.Claimed
                        ? InvokeIdempotencyOutcome.InFlight
                        : InvokeIdempotencyOutcome.Claimed);
            }
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ThePruneRemovesOnlyWhatIsPastTheThresholdAndTheMinimumRetentionAsync(bool offload)
        {
            var repository = await StartAsync(offload);
            var model = NewModel();
            var old = Enumerable.Range(0, 25).Select(_ => (Hash: NewHash(), Key: NewHash())).ToArray();
            var backDated = NewHash();
            var recent = NewHash();

            foreach (var (hash, key) in old)
            {
                await ClaimAsync(repository, model, hash, Guid.NewGuid(), now.AddDays(-10), key,
                    now.AddDays(-10));
            }

            await ClaimAsync(repository, model, backDated, Guid.NewGuid(), reference: now.AddDays(-10));
            await ClaimAsync(repository, model, recent, Guid.NewGuid());

            (await repository.DeleteByReferenceDateAsync(model.Tenant, model.Model, now.AddDays(-1), 10,
                minimumRetention, now)).Should().Be(25);

            (await ClaimAsync(repository, model, backDated, Guid.NewGuid())).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.InFlight);
            (await ClaimAsync(repository, model, recent, Guid.NewGuid())).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.InFlight);

            foreach (var (_, key) in old)
            {
                (await ClaimAsync(repository, model, NewHash(), Guid.NewGuid(), key: key)).Outcome.Should()
                    .Be(InvokeIdempotencyOutcome.Claimed);
            }
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task OnlyTheResponseAndTheTakeoverLockExpireAndTheClaimOutlivesBothAsync(bool offload)
        {
            var cacheService = await StartServiceAsync(offload);
            var repository = cacheService.CacheInvokeIdempotencyRepository;
            var database = cacheService.ConnectionMultiplexer.GetDatabase();
            var model = NewModel();
            var hash = NewHash();
            var failed = NewHash();
            var entry = Guid.NewGuid();
            var failedEntry = Guid.NewGuid();
            var shortLease = TimeSpan.FromSeconds(2);

            await ClaimAsync(repository, model, hash, entry);
            await repository.CompleteAsync(model.Tenant, model.Model, hash, entry, [7], "text/plain",
                TimeSpan.FromSeconds(2), now);

            await ClaimAsync(repository, model, failed, failedEntry);
            await repository.FailAsync(model.Tenant, model.Model, failed, failedEntry, now);
            await repository.TryClaimAsync(model.Tenant, model.Model, failed, Guid.NewGuid(), now, shortLease,
                now.AddSeconds(1));

            var responseKey = $"InvokeIdempotencyResponse:{model.Tenant}:{model.Model:N}:{entry:N}";
            var takeoverKey =
                $"InvokeIdempotencyTakeover:{model.Tenant}:{model.Model:N}:{failed}:{new DateTimeOffset(now).ToUnixTimeMilliseconds()}";

            (await database.KeyTimeToLiveAsync(responseKey)).Should().BeGreaterThan(TimeSpan.Zero).And
                .BeLessThanOrEqualTo(TimeSpan.FromSeconds(2));
            (await database.KeyTimeToLiveAsync(takeoverKey)).Should().BeGreaterThan(TimeSpan.Zero).And
                .BeLessThanOrEqualTo(shortLease);

            await Task.Delay(TimeSpan.FromSeconds(3.5));

            (await repository.GetResponseAsync(model.Tenant, model.Model, entry)).Should().BeNull();
            (await database.KeyExistsAsync(takeoverKey)).Should().BeFalse();
            (await ClaimAsync(repository, model, hash, Guid.NewGuid())).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.Completed);
            (await ClaimAsync(repository, model, failed, Guid.NewGuid(), now.AddSeconds(2))).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.InFlight);
        }

        [RespFact]
        public async Task ClaimRepeatCompletionReleaseAndPruneLeaveOnlyStringKeysAndRecordsHaveNoExpiryAsync()
        {
            var cacheService = await StartServiceAsync(false);
            var repository = cacheService.CacheInvokeIdempotencyRepository;
            var multiplexer = cacheService.ConnectionMultiplexer;
            var database = multiplexer.GetDatabase();
            var server = multiplexer.GetServer(multiplexer.GetEndPoints()[0]);
            var model = NewModel();
            var records = $"InvokeIdempotency:{model.Tenant}:{model.Model:N}";
            var keys = $"InvokeIdempotencyKey:{model.Tenant}:{model.Model:N}";
            var hash = NewHash();
            var key = NewHash();
            var released = NewHash();
            var releasedKey = NewHash();
            var entry = Guid.NewGuid();

            await ClaimAsync(repository, model, hash, entry, now.AddDays(-10), key, now.AddDays(-10));
            await ClaimAsync(repository, model, hash, Guid.NewGuid(), now.AddDays(-10), key);
            await repository.CompleteAsync(model.Tenant, model.Model, hash, entry, [1], "text/plain",
                TimeSpan.FromMinutes(1), now.AddDays(-10), key);
            await ClaimAsync(repository, model, released, Guid.NewGuid(), key: releasedKey);

            (await HeldAsync()).Should().BeEquivalentTo($"{records}:{hash}", $"{keys}:{key}",
                $"{records}:{released}", $"{keys}:{releasedKey}");
            ((string?)await database.StringGetAsync($"{keys}:{key}")).Should().Be(hash);

            await repository.ReleaseAsync(model.Tenant, model.Model, released, releasedKey);

            (await HeldAsync()).Should().BeEquivalentTo($"{records}:{hash}", $"{keys}:{key}");

            (await repository.DeleteByReferenceDateAsync(model.Tenant, model.Model, now.AddDays(-1), 10,
                minimumRetention, now)).Should().Be(1);

            (await HeldAsync()).Should().BeEmpty();

            return;

            async Task<List<string>> HeldAsync()
            {
                var held = new List<string>();

                foreach (var prefix in new[] { records, keys })
                {
                    await foreach (var found in server.KeysAsync(database.Database, $"{prefix}*", 1000))
                    {
                        (await database.KeyTypeAsync(found)).Should().Be(RedisType.String);
                        (await database.KeyTimeToLiveAsync(found)).Should().BeNull();
                        held.Add(found.ToString());
                    }
                }

                return held;
            }
        }
    }
}