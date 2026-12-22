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
using Jube.Service.Exceptions.PostgresStatementStatistics;
using Jube.Service.PostgresStatementStatistics;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.PostgresStatementStatistics
{
    using PostgresStatementStatisticsService = PostgresStatementStatisticsService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PostgresStatementStatisticsServiceTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly string connectionString =
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ??
            "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=SuperSecretPasswordToChangeForPg;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;";

        private static Task<PostgresStatementStatisticsService> BuildServiceAsync(
            DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return PostgresStatementStatisticsService.CreateAsync(
                dbContext, connectionString, userName, log ?? TestLog.NoOp, localizers,
                serviceChangeBus ?? new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        [Fact]
        public async Task ListWithoutPermissionThrowsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
        }

        [Fact]
        public async Task NonLandlordHoldingEverySpecificationIsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
        }

        [Fact]
        public async Task CreateWithNullUserNameThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, null));
        }

        [Fact]
        public async Task CreateWithUnknownTenantThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UnknownUser));
        }

        [Fact]
        public async Task ListTotalReflectsRowCountAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var result = await service.ListAsync();

            result.Total.Should().Be(result.Rows.Count);
        }

        [Fact]
        public async Task ListIsNotTenantScopedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var serviceA = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var serviceB = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var agreed = false;
            long totalA = 0;
            long totalB = 0;

            for (var attempt = 0; attempt < 10 && !agreed; attempt++)
            {
                totalA = (await serviceA.ListAsync()).Total;
                totalB = (await serviceB.ListAsync()).Total;
                agreed = totalA == totalB;
            }

            agreed.Should().BeTrue(
                "the statement statistics are one set for the whole database, so two reads agree whenever no statement was recorded or evicted between them, and {0} then {1} never agreed in ten attempts",
                totalA, totalB);
        }

        [Fact]
        public async Task ListFiltersBySearchToNothingWhenNoMatchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var result = await service.ListAsync($"no-such-value-{Guid.NewGuid():N}");

            result.Rows.Should().BeEmpty();
        }

        [Fact]
        public async Task ListSortsByCallsAscendingAndDescendingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var ascending = await service.ListAsync(sortField: "calls", sortDirection: "asc");
            ascending.Rows.Select(r => r.Calls).Should().BeInAscendingOrder();

            var descending = await service.ListAsync(sortField: "calls", sortDirection: "desc");
            descending.Rows.Select(r => r.Calls).Should().BeInDescendingOrder();
        }

        [Fact]
        public async Task ListStatisticsIncludesEveryContinuousMeasuredColumnAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var result = await service.ListAsync();

            result.Statistics.Columns.Keys.Should().BeEquivalentTo(
                "calls", "rows", "totalExecTimeMilliseconds", "meanExecTimeMilliseconds",
                "minExecTimeMilliseconds", "maxExecTimeMilliseconds", "stddevExecTimeMilliseconds",
                "sharedBlksHitBytes", "sharedBlksReadBytes", "tempBlksReadBytes", "tempBlksWrittenBytes",
                "walBytes");
        }
    }
}