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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Service.Exceptions.RespMessageQueuePerformanceCounter;
using Jube.Service.Reactivity;
using Jube.Service.RespMessageQueuePerformanceCounter;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.RespMessageQueuePerformanceCounter
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RespMessageQueuePerformanceCounterServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly string instance = $"{DatabaseFixture.Prefix}Mq{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.RespMessageQueuePerformanceCounter.Where(w => w.Instance == instance).DeleteAsync();
        }

        private static Task<RespMessageQueuePerformanceCounterService> BuildServiceAsync(DbContext dbContext,
            string? userName)
        {
            return RespMessageQueuePerformanceCounterService.CreateAsync(dbContext, userName, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), TestLog.NoOp);
        }

        private async Task CreateAsync(DbContext dbContext, short queueId, long depth)
        {
            var tenantRegistryId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.LandlordUser)
                .Select(s => s.TenantRegistryId).FirstAsync();

            await dbContext.InsertAsync(new Data.Poco.RespMessageQueuePerformanceCounter
            {
                TenantRegistryId = tenantRegistryId, QueueId = queueId, Depth = depth, Enqueued = 4, Processed = 3,
                Requeued = 2, DeadLettered = 1, Instance = instance, CreatedDate = DateTime.UtcNow
            });
        }

        [Fact]
        public async Task ListProjectsTheColumnsAndNamesTheQueueAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await CreateAsync(dbContext, 3, 7);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var mine = (await service.ListAsync()).Rows.Single(r => r.Instance == instance);

            mine.QueueName.Should().Be("Activation watcher");
            mine.Depth.Should().Be(7);
            mine.Enqueued.Should().Be(4);
            mine.Processed.Should().Be(3);
            mine.Requeued.Should().Be(2);
            mine.DeadLettered.Should().Be(1);
        }

        [Fact]
        public async Task ListFiltersByQueueAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await CreateAsync(dbContext, 1, 11);
            await CreateAsync(dbContext, 2, 22);

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var mine = (await service.ListAsync(queueId: 2)).Rows.Where(r => r.Instance == instance);

            mine.Select(s => s.Depth).Should().Equal(22);
        }

        [Fact]
        public async Task EveryoneButTheLandlordIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var user in new[]
                         { fx.Seed.UserWithPermission, fx.Seed.UserWithoutPermission, fx.Seed.UserTenantB })
            {
                var service = await BuildServiceAsync(dbContext, user);

                await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
            }

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, null));
            RespMessageQueuePerformanceCounterService.RequiresLandlord.Should().BeTrue();
        }
    }
}