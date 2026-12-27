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
using Jube.Dto.Options;
using Jube.Dto.Query.CaseAnalytics;
using Jube.Dto.Query.CaseSupervision;
using Jube.Service.Exceptions.Query.CaseSupervision;
using Jube.Service.Query.CaseSupervision;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Repository.CaseNote;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.CaseSupervision
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseTakeOverServiceTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static Task<CaseSupervisionService> BuildAsync(DbContext dbContext, string? user) =>
            CaseSupervisionService.CreateAsync(dbContext, user, TestLog.NoOp, localizers, new NullServiceChangeBus());

        private static CaseSupervisionTakeOverDto Request(CaseNoteSeed seed, string? reason = "Analyst is on leave") =>
            new() { CaseId = seed.CaseId, Reason = reason };

        private static async Task CleanAsync(DbContext db, CaseNoteSeed seed, params string[] users)
        {
            await db.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
            await db.UserNotification.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
            await db.ProcessTaskClaim.Where(w => users.Contains(w.ClaimedUser)).DeleteAsync();
        }

        [Fact]
        public async Task
            TakingOverAHeldCaseAssignsItToTheCallerInOneStepAndRecordsTheJournalAndNotifiesTheHolderAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var holder = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            var taker = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1, 18);
            await seed.LockToAsync(holder);
            await using var db = fx.GetDbContext();
            await using var app = fx.GetApplicationDbContext();

            try
            {
                var result =
                    await (await BuildAsync(app, taker)).TakeOverAsync(Request(seed, "  Analyst is on leave  "));

                result.PreviousHolder.Should().Be(holder);
                var after = await db.Case.FirstAsync(w => w.Id == seed.CaseId);
                after.Locked.Should().Be(1);
                after.LockedUser.Should().Be(taker);
                after.LockedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

                // ReSharper disable once AccessToDisposedClosure
                var events = await db.CaseEvent.Where(w => w.CaseId == seed.CaseId).ToListAsync();
                var journal = events.Should().ContainSingle().Which;
                journal.CaseEventTypeId.Should().Be(CaseEventRepository.CaseTakenOverEventTypeId);
                journal.CreatedUser.Should().Be(taker);
                journal.Before.Should().Be(holder);
                journal.After.Should().Be("Analyst is on leave");
                events.Should().NotContain(e => e.CaseEventTypeId == CaseSupervisionService.BreakLockEventTypeId);

                // ReSharper disable once AccessToDisposedClosure
                var notice = (await db.UserNotification.Where(w => w.CaseId == seed.CaseId).ToListAsync()).Should()
                    .ContainSingle().Which;
                notice.RecipientUser.Should().Be(holder);
                notice.KindId.Should().Be((short)NotificationKind.CaseTakenOver);
                notice.ActorUser.Should().Be(taker);
                notice.DedupeKey.Should().Be($"{CaseSupervisionService.TakeOverDedupePrefix}{journal.Id}");
                notice.ArgumentsJson.Should().Contain("Analyst is on leave");

                var report = await (await BuildAsync(app, taker)).WorkloadAsync(
                    new CaseAnalyticsRequestDto { CaseWorkflowGuid = seed.CaseWorkflowGuid });
                report.Analysts.Single(a => a.User == taker).Taken.Should().Be(1);
            }
            finally
            {
                await CleanAsync(db, seed);
            }
        }

        [Fact]
        public async Task TwoSimultaneousTakeOversHaveExactlyOneWinnerAndTheLoserGetsAConflictAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var holder = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            var first = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1, 18);
            var second = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1, 18);
            await seed.LockToAsync(holder);
            await using var db = fx.GetDbContext();
            await using var appFirst = fx.GetApplicationDbContext();
            await using var appSecond = fx.GetApplicationDbContext();
            var serviceFirst = await BuildAsync(appFirst, first);
            var serviceSecond = await BuildAsync(appSecond, second);

            try
            {
                var outcomes = await Task.WhenAll(
                    // ReSharper disable once AccessToDisposedClosure
                    AttemptAsync(() => serviceFirst.TakeOverAsync(Request(seed, "first"))),
                    // ReSharper disable once AccessToDisposedClosure
                    AttemptAsync(() => serviceSecond.TakeOverAsync(Request(seed, "second"))));

                outcomes.Count(o => o is null).Should().Be(1, "exactly one takeover wins");
                outcomes.Single(o => o is not null).Should().BeOfType<ConflictException>();

                var after = await db.Case.FirstAsync(w => w.Id == seed.CaseId);
                // ReSharper disable once AccessToDisposedClosure
                var events = await db.CaseEvent.Where(w => w.CaseId == seed.CaseId).ToListAsync();
                var winner = events.Should().ContainSingle().Which;
                after.LockedUser.Should().Be(winner.CreatedUser);
                winner.Before.Should().Be(holder);
                (await db.UserNotification.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(1);
            }
            finally
            {
                await CleanAsync(db, seed);
            }
        }

        private static async Task<Exception?> AttemptAsync(Func<Task> action)
        {
            await Task.Yield();

            try
            {
                await action();

                return null;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return ex;
            }
        }

        [Fact]
        public async Task AClosedCaseACaseNobodyHoldsYourOwnCaseOrAMissingReasonAreRefusedAndChangeNothingAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var holder = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            var taker = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1, 18);
            await using var db = fx.GetDbContext();
            await using var app = fx.GetApplicationDbContext();
            var service = await BuildAsync(app, taker);

            try
            {
                (await Assert.ThrowsAsync<ConflictException>(() => service.TakeOverAsync(Request(seed))))
                    .Message.Should().Contain("not held by anyone else");

                await seed.LockToAsync(taker);
                (await Assert.ThrowsAsync<ConflictException>(() => service.TakeOverAsync(Request(seed))))
                    .Message.Should().Contain("not held by anyone else");

                await seed.LockToAsync(holder);
                var missing = await Assert.ThrowsAsync<DtoValidationException>(() =>
                    service.TakeOverAsync(Request(seed, null)));
                missing.Result.Errors.Should().Contain(e => e.ErrorCode == "ReasonRequired");
                await Assert.ThrowsAsync<DtoValidationException>(() => service.TakeOverAsync(Request(seed, "   ")));
                var tooLong = await Assert.ThrowsAsync<DtoValidationException>(() =>
                    service.TakeOverAsync(Request(seed, new string('x', 501))));
                tooLong.Result.Errors.Should().Contain(e => e.ErrorCode == "ReasonMaximumLength");
                (await Assert.ThrowsAsync<DtoValidationException>(() =>
                        service.TakeOverAsync(new CaseSupervisionTakeOverDto { Reason = "x" })))
                    .Result.Errors.Should().Contain(e => e.ErrorCode == "CaseIdInvalid");
                await Assert.ThrowsAsync<ArgumentNullException>(() => service.TakeOverAsync(null));
                await Assert.ThrowsAsync<NotFoundException>(() =>
                    service.TakeOverAsync(new CaseSupervisionTakeOverDto { CaseId = int.MaxValue, Reason = "x" }));

                // ReSharper disable once AccessToDisposedClosure
                await db.Case.Where(w => w.Id == seed.CaseId).Set(s => s.ClosedStatusId, (byte)3).UpdateAsync();
                (await Assert.ThrowsAsync<ConflictException>(() => service.TakeOverAsync(Request(seed))))
                    .Message.Should().Contain("open case");

                (await db.Case.FirstAsync(w => w.Id == seed.CaseId)).LockedUser.Should().Be(holder);
                (await db.CaseEvent.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
                (await db.UserNotification.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
            }
            finally
            {
                await CleanAsync(db, seed);
            }
        }

        [Fact]
        public async Task WithoutPermission18TheCallerIsRefusedWithAPlainMessageNamingThePermissionAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var holder = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            var analyst = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            await seed.LockToAsync(holder);
            await using var db = fx.GetDbContext();
            await using var app = fx.GetApplicationDbContext();

            try
            {
                var refused = await Assert.ThrowsAsync<ForbiddenException>(async () =>
                    await (await BuildAsync(app, analyst)).TakeOverAsync(Request(seed)));
                refused.Message.Should().Contain("Read Write Case Workflow");

                await Assert.ThrowsAsync<ForbiddenException>(async () =>
                    await (await BuildAsync(app, fx.Seed.UserWithoutPermission)).TakeOverAsync(Request(seed)));

                (await db.Case.FirstAsync(w => w.Id == seed.CaseId)).LockedUser.Should().Be(holder);
                (await db.CaseEvent.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
            }
            finally
            {
                await CleanAsync(db, seed);
            }
        }

        [Fact]
        public async Task ASupervisorOfAnotherTenantCannotTakeOverTheCaseAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var holder = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            var outsider = await seed.CreateUserAsync(fx.Seed.UserTenantB, 1, 18);
            await seed.LockToAsync(holder);
            await using var db = fx.GetDbContext();
            await using var app = fx.GetApplicationDbContext();

            try
            {
                await Assert.ThrowsAsync<NotFoundException>(async () =>
                    await (await BuildAsync(app, outsider)).TakeOverAsync(Request(seed)));
                await Assert.ThrowsAsync<NotFoundException>(async () =>
                    await (await BuildAsync(app, fx.Seed.UserTenantB)).TakeOverAsync(Request(seed)));

                (await db.Case.FirstAsync(w => w.Id == seed.CaseId)).LockedUser.Should().Be(holder);
                (await db.CaseEvent.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
            }
            finally
            {
                await CleanAsync(db, seed);
            }
        }

        [Fact]
        public async Task ProcessTasksClaimedByThePreviousHolderStayTheirsAfterATakeOverAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var holder = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            var taker = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1, 18);
            await seed.LockToAsync(holder);
            await using var db = fx.GetDbContext();
            await using var app = fx.GetApplicationDbContext();
            var tenantId = await db.UserInTenant.Where(w => w.User == holder).Select(s => s.TenantRegistryId)
                .FirstAsync();
            var engineTaskId = $"takeover-{Guid.NewGuid():N}";
            await new ProcessTaskClaimRepository(db, tenantId).RecordAsync(engineTaskId, holder);

            try
            {
                await (await BuildAsync(app, taker)).TakeOverAsync(Request(seed));

                var claim = await new ProcessTaskClaimRepository(db, tenantId).GetByEngineTaskIdAsync(engineTaskId);
                claim.Should().NotBeNull();
                claim.ClaimedUser.Should().Be(holder);
            }
            finally
            {
                await CleanAsync(db, seed, holder);
            }
        }
    }
}