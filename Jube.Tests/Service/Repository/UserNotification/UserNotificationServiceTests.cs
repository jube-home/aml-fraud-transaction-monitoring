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
using Jube.Data.Repository;
using Jube.Service.Reactivity;
using Jube.Service.Repository.UserNotification;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.UserNotification
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class UserNotificationServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly string marker = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.UserNotification.Where(w => w.DedupeKey.StartsWith(marker)).DeleteAsync();
        }

        private static Task<UserNotificationService> BuildAsync(DbContext dbContext, string user)
        {
            return UserNotificationService.CreateAsync(dbContext, user, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private static async Task<int> TenantAsync(DbContext dbContext, string user)
        {
            return (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user))!.Value;
        }

        private async Task<Data.Poco.UserNotification> InsertAsync(DbContext dbContext, int tenant, string recipient,
            string key, short kind = 1, DateTime? createdDate = null)
        {
            var row = new Data.Poco.UserNotification
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenant,
                RecipientUser = recipient,
                KindId = kind,
                PriorityId = 2,
                DedupeKey = $"{marker}:{key}",
                CreatedDate = createdDate ?? DateTime.UtcNow
            };

            row.Id = await dbContext.InsertWithInt64IdentityAsync(row);

            return row;
        }

        [Fact]
        public async Task ListReturnsTheCallersActiveRowsNewestFirstAndNothingResolvedOrDismissedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(dbContext, user);
            var old = await InsertAsync(dbContext, tenant, user, "old", createdDate: DateTime.UtcNow.AddMinutes(-10));
            var recent = await InsertAsync(dbContext, tenant, user, "recent");
            var resolved = await InsertAsync(dbContext, tenant, user, "resolved");
            var dismissed = await InsertAsync(dbContext, tenant, user, "dismissed");
            await dbContext.UserNotification.Where(w => w.Id == resolved.Id)
                .Set(s => s.ResolvedDate, DateTime.UtcNow).UpdateAsync();
            await dbContext.UserNotification.Where(w => w.Id == dismissed.Id)
                .Set(s => s.DismissedDate, DateTime.UtcNow).UpdateAsync();

            var listed = await (await BuildAsync(dbContext, user)).ListAsync();

            listed.Where(w => w.Guid == old.Guid || w.Guid == recent.Guid || w.Guid == resolved.Guid
                              || w.Guid == dismissed.Guid).Select(s => s.Guid).Should().Equal(recent.Guid, old.Guid);
        }

        [Fact]
        public async Task ListNeverShowsAnotherUsersRowsOrARowOfAnotherTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(dbContext, user);
            var tenantB = await TenantAsync(dbContext, fx.Seed.UserTenantB);
            var mine = await InsertAsync(dbContext, tenant, user, "mine");
            var someoneElses = await InsertAsync(dbContext, tenant, fx.Seed.UserWithoutPermission, "someoneelses");
            var otherTenant = await InsertAsync(dbContext, tenantB, user, "othertenant");

            var listed = (await (await BuildAsync(dbContext, user)).ListAsync()).Select(s => s.Guid).ToList();

            listed.Should().Contain(mine.Guid);
            listed.Should().NotContain(someoneElses.Guid);
            listed.Should().NotContain(otherTenant.Guid);
        }

        [Fact]
        public async Task ListMapsTheRowAndReportsWhetherItWasReadAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(dbContext, user);
            var row = await InsertAsync(dbContext, tenant, user, "mapped", 5);
            var service = await BuildAsync(dbContext, user);

            var before = (await service.ListAsync()).Single(w => w.Guid == row.Guid);
            before.KindId.Should().Be(5);
            before.PriorityId.Should().Be(2);
            before.Read.Should().BeFalse();
            before.CreatedDate.Offset.Should().Be(TimeSpan.Zero);

            await service.MarkReadAsync(row.Guid);

            (await service.ListAsync()).Single(w => w.Guid == row.Guid).Read.Should().BeTrue();
        }

        [Fact]
        public async Task CaseReportNotificationsAreHiddenFromSomeoneWhoHoldsNoReportPermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithoutPermission;
            var tenant = await TenantAsync(dbContext, user);
            var plain = await InsertAsync(dbContext, tenant, user, "plain", 5);
            var report = await InsertAsync(dbContext, tenant, user, "report", 6);

            var listed = (await (await BuildAsync(dbContext, user)).ListAsync()).Select(s => s.Guid).ToList();

            listed.Should().Contain(plain.Guid);
            listed.Should().NotContain(report.Guid);
        }

        [Fact]
        public async Task ListIsBoundedToFiftyRowsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(dbContext, user);

            for (var i = 0; i < 55; i++)
            {
                await InsertAsync(dbContext, tenant, user, $"bulk{i}", createdDate: DateTime.UtcNow.AddSeconds(i));
            }

            (await (await BuildAsync(dbContext, user)).ListAsync()).Count.Should().BeLessOrEqualTo(50);
        }

        [Fact]
        public async Task MarkReadMarksOnlyTheCallersOwnRowAndLeavesAnotherUsersRowUnreadAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(dbContext, user);
            var mine = await InsertAsync(dbContext, tenant, user, "mine");
            var theirs = await InsertAsync(dbContext, tenant, fx.Seed.UserWithoutPermission, "theirs");
            var service = await BuildAsync(dbContext, user);

            await service.MarkReadAsync(theirs.Guid);
            await service.MarkReadAsync(Guid.NewGuid());
            await service.MarkReadAsync(mine.Guid);

            (await dbContext.UserNotification.SingleAsync(w => w.Id == mine.Id)).ReadDate.Should().NotBeNull();
            (await dbContext.UserNotification.SingleAsync(w => w.Id == theirs.Id)).ReadDate.Should().BeNull();
        }

        [Fact]
        public async Task MarkAllReadMarksTheCallersUnreadRowsAndNobodyElsesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(dbContext, user);
            var first = await InsertAsync(dbContext, tenant, user, "first");
            var second = await InsertAsync(dbContext, tenant, user, "second");
            var theirs = await InsertAsync(dbContext, tenant, fx.Seed.UserWithoutPermission, "theirs");
            var service = await BuildAsync(dbContext, user);

            var changed = await service.MarkAllReadAsync();
            var again = await service.MarkAllReadAsync();

            changed.Should().BeGreaterThanOrEqualTo(2);
            again.Should().Be(0);
            (await dbContext.UserNotification.Where(w => w.Id == first.Id || w.Id == second.Id).ToListAsync())
                .Should().OnlyContain(w => w.ReadDate != null);
            (await dbContext.UserNotification.SingleAsync(w => w.Id == theirs.Id)).ReadDate.Should().BeNull();
        }

        [Fact]
        public async Task AUserOfAnotherTenantCannotMarkAllTheCallersRowsReadAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant = await TenantAsync(dbContext, fx.Seed.UserWithPermission);
            var row = await InsertAsync(dbContext, tenant, fx.Seed.UserWithPermission, "foreign-all");

            await (await BuildAsync(dbContext, fx.Seed.UserTenantB)).MarkAllReadAsync();

            (await dbContext.UserNotification.SingleAsync(w => w.Id == row.Id)).ReadDate.Should().BeNull();
        }

        [Fact]
        public async Task AUserOfAnotherTenantCannotMarkTheCallersRowReadAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant = await TenantAsync(dbContext, fx.Seed.UserWithPermission);
            var row = await InsertAsync(dbContext, tenant, fx.Seed.UserWithPermission, "foreign");

            await (await BuildAsync(dbContext, fx.Seed.UserTenantB)).MarkReadAsync(row.Guid);

            (await dbContext.UserNotification.SingleAsync(w => w.Id == row.Id)).ReadDate.Should().BeNull();
        }

        [Fact]
        public async Task APreCancelledTokenStopsEveryOperationWithOperationCancelledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, fx.Seed.UserWithPermission);
            using var cancellation = new System.Threading.CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ListAsync(cancellation.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.MarkReadAsync(Guid.NewGuid(), cancellation.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.MarkAllReadAsync(cancellation.Token));
        }
    }
}
