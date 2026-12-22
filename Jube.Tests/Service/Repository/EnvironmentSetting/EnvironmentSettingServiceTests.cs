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
using Jube.Dto.Repository.EnvironmentSetting;
using Jube.Service.Exceptions.Repository.EnvironmentSetting;
using Jube.Service.Reactivity;
using Jube.Service.Repository.EnvironmentSetting;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.EnvironmentSetting
{
    using EnvironmentSettingService = EnvironmentSettingService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EnvironmentSettingServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Key = "WaitFirstResponder";
        private const string OtherKey = "WaitSanctionEntryImportJobs";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly string instanceA = "ZzTestHostA" + Guid.NewGuid().ToString("N");
        private readonly string instanceB = "ZzTestHostB" + Guid.NewGuid().ToString("N");

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var instance in new[] { instanceA, instanceB })
            {
                await new EnvironmentSettingRepository(dbContext).UpsertReportAsync(instance,
                [
                    new Data.Poco.EnvironmentSetting { Key = Key, Value = "2000", SourceId = 1 },
                    new Data.Poco.EnvironmentSetting { Key = OtherKey, Value = "2000", SourceId = 1 }
                ], []);
            }
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var instances = new[] { instanceA, instanceB };

            await dbContext.EnvironmentSettingVersion.Where(w => instances.Contains(w.Instance)).DeleteAsync();
            await dbContext.EnvironmentSetting.Where(w => instances.Contains(w.Instance)).DeleteAsync();
        }

        private static Task<EnvironmentSettingService> ServiceAsync(DbContext dbContext, string? userName)
        {
            return EnvironmentSettingService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private static EnvironmentSettingOverrideRequestDto Request(string instance, string? value, bool all = false,
            int? version = null, string key = Key)
        {
            return new EnvironmentSettingOverrideRequestDto
            {
                Instance = instance, Key = key, OverrideValue = value!, AllInstances = all, Version = version
            };
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AServiceIsRefusedWithoutAnAuthenticatedUserAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => ServiceAsync(dbContext, userName);

            await act.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task AUserOfNoTenantIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => ServiceAsync(dbContext, fx.Seed.UserNoTenant);

            await act.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task EveryOperationIsForTheLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.ListInstancesAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListAsync(instanceA))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.SetOverrideAsync(Request(instanceA, "5"))))
                .Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListHistoryAsync(instanceA, Key))).Should()
                .ThrowAsync<ForbiddenException>();

            EnvironmentSettingService.RequiresLandlord.Should().BeTrue();
            EnvironmentSettingService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task TheLandlordSeesTheInstancesAndTheirSettingsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var instances = await service.ListInstancesAsync();
            var settings = await service.ListAsync(instanceA);

            instances.Should().Contain(i => i.Instance == instanceA && i.SettingCount == 2 && i.OverrideCount == 0);
            settings.Select(s => s.Key).Should().BeEquivalentTo(Key, OtherKey);

            await ((Func<Task>)(() => service.ListAsync("ZzNoSuchInstance"))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task SettingAnOverrideBumpsTheVersionAndWritesAHistoryRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var set = await service.SetOverrideAsync(Request(instanceA, "5", version: 0));

            set.OverrideValue.Should().Be("5");
            set.Version.Should().Be(1);
            set.UpdatedUser.Should().Be(fx.Seed.LandlordUser);

            var cleared = await service.SetOverrideAsync(Request(instanceA, null, version: 1));

            cleared.OverrideValue.Should().BeNull();
            cleared.Version.Should().Be(2);

            var history = await service.ListHistoryAsync(instanceA, Key);

            history.Select(h => (h.Version, h.ActionId, h.OverrideValue)).Should()
                .Equal((2, 2, null!), (1, 1, "5"));

            var other = await service.ListAsync(instanceB);
            other.Single(s => s.Key == Key).Version.Should().Be(0);
        }

        [Fact]
        public async Task AStaleVersionIsAConflictAndChangesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await service.SetOverrideAsync(Request(instanceA, "5", version: 0));

            await ((Func<Task>)(() => service.SetOverrideAsync(Request(instanceA, "6", version: 0))))
                .Should().ThrowAsync<ConflictException>();

            var row = (await service.ListAsync(instanceA)).Single(s => s.Key == Key);
            row.OverrideValue.Should().Be("5");
            row.Version.Should().Be(1);
        }

        [Fact]
        public async Task AllInstancesChangesEveryInstanceThatReportsTheKeyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await service.SetOverrideAsync(Request(instanceA, "9", all: true));

            (await service.ListAsync(instanceA)).Single(s => s.Key == Key).OverrideValue.Should().Be("9");
            (await service.ListAsync(instanceB)).Single(s => s.Key == Key).OverrideValue.Should().Be("9");
            (await service.ListAsync(instanceB)).Single(s => s.Key == OtherKey).OverrideValue.Should().BeNull();

            var history = await service.ListHistoryAsync(instanceB, Key);
            history.Should().ContainSingle().Which.AllInstances.Should().BeTrue();
        }

        [Fact]
        public async Task InvalidRequestsAreRefusedAndAnUnknownInstanceIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            foreach (var bad in new[]
                     {
                         Request(instanceA, "5", key: "NotASettingAnywhere"),
                         Request(instanceA, "5", key: ""),
                         Request("", "5"),
                         Request(instanceA, new string('x', 4001)),
                         Request(new string('i', 256), "5")
                     })
            {
                await ((Func<Task>)(() => service.SetOverrideAsync(bad))).Should().ThrowAsync<DtoValidationException>();
            }

            await ((Func<Task>)(() => service.SetOverrideAsync(Request("ZzNoSuchInstance", "5"))))
                .Should().ThrowAsync<NotFoundException>();

            // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
            (await service.ListAsync(instanceA)).Should().OnlyContain(s => s.OverrideValue == null);
        }
    }
}