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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Service.CachePayloadRemovalBatch;
using Jube.Service.Exceptions.CachePayloadRemovalBatch;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.CachePayloadRemovalBatch
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CachePayloadRemovalBatchServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<long> createdIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var id in createdIds)
            {
                await dbContext.CachePayloadRemovalBatch.Where(w => w.Id == id).DeleteAsync();
            }
        }

        private static Task<CachePayloadRemovalBatchService> BuildServiceAsync(DbContext dbContext, string? userName)
        {
            return CachePayloadRemovalBatchService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(),
                TestLog.NoOp);
        }

        private async Task<long> CreateAsync(DbContext dbContext, string key, DateTime? createdDate = null,
            long first = 5)
        {
            var id = await dbContext.InsertWithInt64IdentityAsync(new Data.Poco.CachePayloadRemovalBatch
            {
                EntityAnalysisModelGuid = Guid.Parse(key),
                CreatedDate = createdDate ?? DateTime.UtcNow,
                ExpiredSortedSetCount = (int)first,
                FinishedDate = (createdDate ?? DateTime.UtcNow).AddMilliseconds(250)
            }).ConfigureAwait(false);

            createdIds.Add(id);

            return id;
        }

        private static string Mine => Guid.NewGuid().ToString();

        [Fact]
        public async Task ListReturnsMostRecentFirstAndProjectsTheColumnsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var key = Mine;

            var firstId = await CreateAsync(dbContext, key, first: 3);
            var secondId = await CreateAsync(dbContext, key, first: 9);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var result = await service.ListAsync(search: key);

            result.Rows.Select(r => r.Id).Should().Equal(secondId, firstId);
            result.Rows[0].ExpiredSortedSetCount.Should().Be(9);
            result.Total.Should().Be(2);
        }

        [Fact]
        public async Task ASoftDeletedTwinOfTheModelNeitherMultipliesTheRowNorNamesItAndADeletedModelStillListsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenantId = (await dbContext.UserInTenant.FirstAsync(u => u.User == fx.Seed.UserWithPermission))
                .TenantRegistryId;
            var twinKey = Mine;
            var deletedOnlyKey = Mine;

            await ModelAsync(twinKey, "Live", 0);
            await ModelAsync(twinKey, "Dead", 1);
            await ModelAsync(deletedOnlyKey, "Gone", 1);

            var twinBatch = await CreateAsync(dbContext, twinKey);
            var deletedOnlyBatch = await CreateAsync(dbContext, deletedOnlyKey);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var twin = (await service.ListAsync(search: twinKey)).Rows;

            twin.Should().ContainSingle(r => r.Id == twinBatch,
                "a soft-deleted twin sharing the Guid must not double the row");
            twin.Single().ModelName.Should().Contain("Live");

            var gone = (await service.ListAsync(search: deletedOnlyKey)).Rows;

            gone.Should().ContainSingle(r => r.Id == deletedOnlyBatch, "a batch whose model was deleted still lists");
            gone.Single().ModelName.Should().BeNull();

            return;

            async Task ModelAsync(string guid, string name, byte deleted)
            {
                // ReSharper disable once AccessToDisposedClosure
                await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}{name}{Guid.NewGuid():N}"[..40], Guid = Guid.Parse(guid),
                    TenantRegistryId = tenantId, Active = 1, Locked = 0, Deleted = deleted, Version = 1,
                    CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
                });
            }
        }

        [Fact]
        public async Task ListFiltersBySearchTextIgnoringCaseAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var keyA = Mine;
            var keyB = Mine;

            var a = await CreateAsync(dbContext, keyA);
            var b = await CreateAsync(dbContext, keyB);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(search: keyA.ToUpperInvariant())).Rows.Select(r => r.Id).Should().Equal(a);
            (await service.ListAsync(search: keyB.ToLowerInvariant())).Rows.Select(r => r.Id).Should().Equal(b);
        }

        [Fact]
        public async Task ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var key = Mine;

            var oldId = await CreateAsync(dbContext, key, DateTime.UtcNow.AddHours(-3));
            var newId = await CreateAsync(dbContext, key);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(search: key)).Rows.Select(r => r.Id).Should().Equal(newId);
            (await service.ListAsync(search: key, from: DateTime.UtcNow.AddHours(-4))).Rows.Select(r => r.Id)
                .Should().Contain([oldId, newId]);
        }

        [Fact]
        public async Task ListSortsAscendingAndDescendingByAColumnAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var key = Mine;

            var low = await CreateAsync(dbContext, key, first: 1);
            var high = await CreateAsync(dbContext, key, first: 50);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(search: key, sortField: "expiredSortedSetCount", sortDirection: "asc")).Rows
                .Select(r => r.Id).Should().Equal(low, high);
            (await service.ListAsync(search: key, sortField: "expiredSortedSetCount", sortDirection: "desc")).Rows
                .Select(r => r.Id).Should().Equal(high, low);
        }

        [Fact]
        public async Task ANonLandlordIsForbiddenEvenWithEveryPermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission)).ListAsync());
            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission)).ListAsync());
        }

        [Fact]
        public async Task AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, null));
            CachePayloadRemovalBatchService.RequiresLandlord.Should().BeTrue();
            CachePayloadRemovalBatchService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task ATenantlessUserIsRefusedBeforeAnyQueryAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UserNoTenant));
        }

        [Fact]
        public async Task AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
        }

        [Fact]
        public async Task APreCancelledTokenStopsTheListWithOperationCancelledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ListAsync(token: cancellation.Token));
        }
    }
}