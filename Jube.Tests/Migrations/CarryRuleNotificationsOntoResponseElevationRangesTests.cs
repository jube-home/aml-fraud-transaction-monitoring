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
using Jube.Data.Poco;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CarryRuleNotificationsOntoResponseElevationRangesTests(DatabaseFixture fx)
    {
        private async Task<int> ModelAsync(Data.Context.DbContext db)
        {
            var tenantRegistryId = await db.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            return await db.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Carry{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenantRegistryId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private static Task<int> RuleAsync(Data.Context.DbContext db, int modelId, int? level, byte elevate,
            byte notify, string destination, byte deleted = 0)
        {
            return db.InsertWithInt32IdentityAsync(new EntityAnalysisModelActivationRule
            {
                EntityAnalysisModelId = modelId,
                Name = $"ZzRule{Guid.NewGuid():N}"[..20],
                Guid = Guid.NewGuid(),
                EnableResponseElevation = elevate,
                ResponseElevation = level,
                EnableNotification = notify,
                NotificationTypeId = 2,
                NotificationDestination = destination,
                NotificationSubject = "Subject of " + destination,
                NotificationBody = "Body of " + destination,
                Deleted = deleted,
                Version = 1,
                Active = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private static Task<int> RangeAsync(Data.Context.DbContext db, int modelId, int level, byte notify = 0,
            string? destination = null)
        {
            return db.InsertWithInt32IdentityAsync(new EntityAnalysisModelResponseElevationRange
            {
                EntityAnalysisModelId = modelId,
                Name = "Level " + level,
                Minimum = level,
                Maximum = level,
                Decline = 0,
                Hold = 0,
                Locked = 0,
                Active = 1,
                EnableHttpEndpoint = 0,
                EnableNotification = notify,
                NotificationTypeId = notify == 1 ? 1 : null,
                NotificationDestination = destination,
                Guid = Guid.NewGuid(),
                Version = 1,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private static Task<EntityAnalysisModelActivationRule> RuleOfAsync(Data.Context.DbContext db, int id)
        {
            return db.GetTable<EntityAnalysisModelActivationRule>().FirstAsync(w => w.Id == id);
        }

        private static Task<EntityAnalysisModelResponseElevationRange> ReadAsync(
            Data.Context.DbContext db, int id)
        {
            return db.GetTable<EntityAnalysisModelResponseElevationRange>().FirstAsync(w => w.Id == id);
        }

        [Fact]
        public async Task TheOnlyRuleWithANotificationAtALevelHasItCarriedOntoTheRangeOfThatLevelAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var rule = await RuleAsync(db, model, 4, 1, 1, "ops@example.com");
            await RuleAsync(db, model, 4, 1, 0, "unused@example.com");
            var range = await RangeAsync(db, model, 4);
            var other = await RangeAsync(db, model, 5);

            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);

            var carried = await ReadAsync(db, range);
            carried.EnableNotification.Should().Be(1);
            carried.NotificationTypeId.Should().Be(2);
            carried.NotificationDestination.Should().Be("ops@example.com");
            carried.NotificationSubject.Should().Be("Subject of ops@example.com");
            carried.NotificationBody.Should().Be("Body of ops@example.com");
            carried.UpdatedUser.Should().Be("Administrator");
            carried.Version.Should().Be(1);

            (await ReadAsync(db, other)).EnableNotification.Should().Be(0);
            (await RuleOfAsync(db, rule)).NotificationCarriedToRangeGuid.Should().Be(carried.Guid);

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ARuleWhoseNotificationIsNotCarriedRecordsNoCarrySoItStillSendsItselfAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var first = await RuleAsync(db, model, 11, 1, 1, "first@example.com");
            var second = await RuleAsync(db, model, 11, 1, 1, "second@example.com");
            var withoutElevation = await RuleAsync(db, model, 12, 0, 1, "plain@example.com");
            await RangeAsync(db, model, 11);

            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);

            (await RuleOfAsync(db, first)).NotificationCarriedToRangeGuid.Should().BeNull();
            (await RuleOfAsync(db, second)).NotificationCarriedToRangeGuid.Should().BeNull();
            (await RuleOfAsync(db, withoutElevation)).NotificationCarriedToRangeGuid.Should().BeNull();

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task TwoRulesWithANotificationAtOneLevelCarryNeitherAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            await RuleAsync(db, model, 6, 1, 1, "first@example.com");
            await RuleAsync(db, model, 6, 1, 1, "second@example.com");
            var range = await RangeAsync(db, model, 6);

            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);

            var untouched = await ReadAsync(db, range);
            untouched.EnableNotification.Should().Be(0);
            untouched.NotificationDestination.Should().BeNull();

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ARuleThatDoesNotElevateTheResponseOrIsDeletedCarriesNothingAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            await RuleAsync(db, model, 7, 0, 1, "no-elevation@example.com");
            await RuleAsync(db, model, 7, 1, 1, "deleted@example.com", 1);
            await RuleAsync(db, model, null, 1, 1, "no-level@example.com");
            var range = await RangeAsync(db, model, 7);

            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);

            (await ReadAsync(db, range)).EnableNotification.Should().Be(0);

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ARangeThatAlreadyNotifiesIsLeftAsItIsAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            await RuleAsync(db, model, 8, 1, 1, "rule@example.com");
            var range = await RangeAsync(db, model, 8, 1, "range@example.com");

            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);

            (await ReadAsync(db, range)).NotificationDestination.Should().Be("range@example.com");

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ARuleWithoutADestinationIsNotCarriedAndRunningTwiceChangesNothingFurtherAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            await RuleAsync(db, model, 9, 1, 1, "");
            await RuleAsync(db, model, 10, 1, 1, "once@example.com");
            var empty = await RangeAsync(db, model, 9);
            var range = await RangeAsync(db, model, 10);

            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);
            var first = await ReadAsync(db, range);
            await db.ExecuteAsync(ResponseElevationRangeData.CarryRuleNotificationsSql);
            var second = await ReadAsync(db, range);

            (await ReadAsync(db, empty)).EnableNotification.Should().Be(0);
            first.NotificationDestination.Should().Be("once@example.com");
            second.UpdatedDate.Should().Be(first.UpdatedDate);

            await db.RollbackTransactionAsync();
        }
    }
}
