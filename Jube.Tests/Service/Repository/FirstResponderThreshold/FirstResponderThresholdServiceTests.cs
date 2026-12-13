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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Dto.Repository.FirstResponderThreshold;
using Jube.Service.Exceptions.Repository.FirstResponderThreshold;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Reactivity;
using Jube.Service.Repository.FirstResponderThreshold;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.FirstResponderThreshold
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderThresholdServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string CountKey = "Runtime.ThreadPoolQueueLengthMean";
        private const string PercentKey = "Runtime.GcPauseShare";
        private const string FailedKey = "Runtime.Failed";
        private const string OrphanKey = "Retired.CheckThatNoLongerExists";

        private static readonly string[] keys = [CountKey, PercentKey, FailedKey, OrphanKey];

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        public Task InitializeAsync()
        {
            return CleanAsync();
        }

        public Task DisposeAsync()
        {
            return CleanAsync();
        }

        private async Task CleanAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.FirstResponderThresholdVersion.Where(w => keys.Contains(w.Key)).DeleteAsync();
            await dbContext.FirstResponderThreshold.Where(w => keys.Contains(w.Key)).DeleteAsync();
        }

        private static Task<FirstResponderThresholdService> ServiceAsync(DbContext dbContext, string? userName)
        {
            return FirstResponderThresholdService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private Task<FirstResponderThresholdService> LandlordAsync(DbContext dbContext)
        {
            return ServiceAsync(dbContext, fx.Seed.LandlordUser);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task AServiceIsRefusedWithoutAnAuthenticatedUserAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => ServiceAsync(dbContext, userName);

            await act.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task EveryOperationIsForTheLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var change = new FirstResponderThresholdChangeDto { OverrideValue = 1, Active = true };

            await ((Func<Task>)(() => service.ListAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.VersionsAsync(CountKey))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.SetAsync(CountKey, change))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ResetAsync(CountKey, change))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.RevertAsync(CountKey,
                new FirstResponderThresholdRevertDto { Version = 1 }))).Should().ThrowAsync<ForbiddenException>();

            FirstResponderThresholdService.RequiresLandlord.Should().BeTrue();
            FirstResponderThresholdService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task TheListHoldsEveryCatalogueCheckWithItsDefaultInForceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var list = await service.ListAsync();

            list.Thresholds.Where(w => !w.Orphaned).Select(s => s.Key).Should()
                .Equal(FirstResponderCatalogue.All.Select(s => s.Key));

            var row = list.Thresholds.Single(s => s.Key == CountKey);
            FirstResponderCatalogue.TryGet(CountKey, out var check).Should().BeTrue();

            row.IsSet.Should().BeFalse();
            row.SourceId.Should().Be((int)FirstResponderThresholdSource.Default);
            row.EffectiveValue.Should().Be(check.DefaultThreshold);
            row.Default.Should().Be(check.DefaultThreshold);
            row.Active.Should().BeTrue();
            row.ValueEditable.Should().BeTrue();
            row.Version.Should().Be(0);
            row.Title.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public async Task ASetOverridesTheThresholdAndAResetThenASetContinueTheVersionsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var set = await service.SetAsync(CountKey,
                new FirstResponderThresholdChangeDto { OverrideValue = 7, Active = true, ChangeNote = "Batch hours" });

            set.EffectiveValue.Should().Be(7);
            set.OverrideValue.Should().Be(7);
            set.SourceId.Should().Be((int)FirstResponderThresholdSource.Override);
            set.IsSet.Should().BeTrue();
            set.Version.Should().Be(1);
            set.UpdatedUser.Should().Be(fx.Seed.LandlordUser);

            var reset = await service.ResetAsync(CountKey,
                new FirstResponderThresholdChangeDto { ChangeNote = "Back to normal", ExpectedVersion = 1 });

            reset.IsSet.Should().BeFalse();
            reset.SourceId.Should().Be((int)FirstResponderThresholdSource.Default);
            reset.Version.Should().Be(2);

            var again = await service.SetAsync(CountKey,
                new FirstResponderThresholdChangeDto { OverrideValue = 3, Active = true, ExpectedVersion = 2 });

            again.Version.Should().Be(3);

            var history = await service.VersionsAsync(CountKey);

            history.Select(s => (s.Version, s.ActionId)).Should().Equal(
                (3, (int)FirstResponderThresholdAction.Set),
                (2, (int)FirstResponderThresholdAction.Reset),
                (1, (int)FirstResponderThresholdAction.Set));
            history.Last().ChangeNote.Should().Be("Batch hours");
        }

        [Fact]
        public async Task AChangeBasedOnAStaleVersionIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            await service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { OverrideValue = 5, Active = true });

            var act = () => service.SetAsync(CountKey,
                new FirstResponderThresholdChangeDto { OverrideValue = 6, Active = true, ExpectedVersion = 0 });

            await act.Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task ARevertRestoresTheThresholdOfAnEarlierVersionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            await service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { OverrideValue = 5, Active = true });
            await service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { Active = false });

            var reverted = await service.RevertAsync(CountKey,
                new FirstResponderThresholdRevertDto { Version = 1, ChangeNote = "Switched off by mistake" });

            reverted.EffectiveValue.Should().Be(5);
            reverted.Active.Should().BeTrue();
            reverted.Version.Should().Be(3);

            var history = await service.VersionsAsync(CountKey);

            history.First().ActionId.Should().Be((int)FirstResponderThresholdAction.Revert);
            history.First().RevertedFromVersion.Should().Be(1);
        }

        [Fact]
        public async Task ARevertToAResetIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            await service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { OverrideValue = 5, Active = true });
            await service.ResetAsync(CountKey, null);

            var act = () => service.RevertAsync(CountKey, new FirstResponderThresholdRevertDto { Version = 2 });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .ContainSingle(c => c.ErrorCode == "VersionWasReset");
        }

        [Fact]
        public async Task ASwitchedOffCheckIsInactiveAndKeepsItsDefaultThresholdAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var muted = await service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { Active = false });

            FirstResponderCatalogue.TryGet(CountKey, out var check).Should().BeTrue();

            muted.Active.Should().BeFalse();
            muted.EffectiveValue.Should().Be(check.DefaultThreshold);

            (await service.ListAsync()).MutedCount.Should().BeGreaterThanOrEqualTo(1);
        }

        [Theory]
        [InlineData(-1, "ValueBelowMinimum")]
        [InlineData(100.5, "ValueAboveMaximum")]
        [InlineData(double.NaN, "ValueNotFinite")]
        [InlineData(double.PositiveInfinity, "ValueNotFinite")]
        public async Task AThresholdOutsideItsLimitsIsRefusedAsync(double value, string errorCode)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var act = () => service.SetAsync(PercentKey,
                new FirstResponderThresholdChangeDto { OverrideValue = value, Active = true });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .Contain(c => c.ErrorCode == errorCode);
        }

        [Fact]
        public async Task AChangeThatLeavesTheDefaultIsRefusedWithResetInsteadAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var act = () => service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { Active = true });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .ContainSingle(c => c.ErrorCode == "NothingToChange");
        }

        [Fact]
        public async Task TheCheckThatReportsASourceCouldNotBeReadCanOnlyBeSwitchedOffAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var act = () => service.SetAsync(FailedKey,
                new FirstResponderThresholdChangeDto { OverrideValue = 2, Active = true });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .Contain(c => c.ErrorCode == "ValueNotEditable");

            var muted = await service.SetAsync(FailedKey, new FirstResponderThresholdChangeDto { Active = false });

            muted.Active.Should().BeFalse();
            muted.ValueEditable.Should().BeFalse();
        }

        [Fact]
        public async Task AnUnknownKeyIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var act = () => service.SetAsync("No.SuchCheck",
                new FirstResponderThresholdChangeDto { OverrideValue = 1, Active = true });

            await act.Should().ThrowAsync<NotFoundException>();

            var versions = () => service.VersionsAsync("No.SuchCheck");

            await versions.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task AnOrphanedOverrideIsListedIgnoredAndCanOnlyBeResetAsync()
        {
            await using (var seedContext = fx.GetDbContext())
            {
                await new Data.Repository.FirstResponderThresholdRepository(seedContext, fx.Seed.LandlordUser)
                    .SetAsync(OrphanKey, 4, true, "Before the check was retired", FirstResponderThresholdAction.Set,
                        null, null);
            }

            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var orphan = (await service.ListAsync()).Thresholds.Single(s => s.Key == OrphanKey);

            orphan.Orphaned.Should().BeTrue();
            orphan.ValueEditable.Should().BeFalse();
            (await service.VersionsAsync(OrphanKey)).Should().ContainSingle();

            var set = () => service.SetAsync(OrphanKey,
                new FirstResponderThresholdChangeDto { OverrideValue = 1, Active = true });

            await set.Should().ThrowAsync<NotFoundException>();

            var reset = await service.ResetAsync(OrphanKey, null);

            reset.Key.Should().Be(OrphanKey);
            (await service.ListAsync()).Thresholds.Should().NotContain(c => c.Key == OrphanKey);
        }

        [Fact]
        public async Task ANoteLongerThanFiveHundredCharactersIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            var act = () => service.SetAsync(CountKey, new FirstResponderThresholdChangeDto
            {
                OverrideValue = 2, Active = true, ChangeNote = new string('x', 501)
            });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .Contain(c => c.ErrorCode == "ChangeNoteMaximumLength");
        }

        [Fact]
        public async Task TheLoaderAppliesTheLiveOverridesAndHashesThemAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await LandlordAsync(dbContext);

            await service.SetAsync(CountKey, new FirstResponderThresholdChangeDto { OverrideValue = 9, Active = true });

            var loaded = await FirstResponderThresholdLoader.LoadAsync(dbContext, TestLog.NoOp, CancellationToken.None);

            FirstResponderCatalogue.TryGet(CountKey, out var check).Should().BeTrue();

            loaded.Should().NotBeNull();
            loaded!.For(check).Value.Should().Be(9);
            loaded.For(check).Source.Should().Be(FirstResponderThresholdSource.Override);
            loaded.Hash.Should().NotBeNullOrEmpty();
        }
    }
}