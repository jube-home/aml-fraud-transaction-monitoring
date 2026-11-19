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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.AskJoobySetting;
using Jube.Resources;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Globalization;
using Jube.Service.AskJoobySetting;
using Jube.Service.Exceptions.AskJoobySetting;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobySettingServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Wall = "AskJoobyRootWallClockSeconds";
        private const string TopK = "AskJoobyRagTopK";

        private readonly List<DbContext> opened = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobySettingVersion
                .Where(w => w.TenantRegistryId == null && w.CreatedUser != null && users.Contains(w.CreatedUser))
                .DeleteAsync();
            await dbContext.AskJoobySettingVersion.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
            await dbContext.AskJoobySetting
                .Where(w => w.TenantRegistryId == null && w.CreatedUser != null && users.Contains(w.CreatedUser))
                .DeleteAsync();
            await dbContext.AskJoobySetting.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        private async Task<(int Tenant, string User)> SeedAsync(bool landlord, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];

            var tenant = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Set{suffix}", Active = 1, Locked = 0, Deleted = 0,
                Landlord = (byte)(landlord ? 1 : 0), Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenant);

            return (tenant, await SeedUserAsync(dbContext, tenant, suffix, permissions));
        }

        private async Task<string> SeedUserAsync(DbContext dbContext, int tenant, string suffix, int[] permissions)
        {
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}SetRole{suffix}", Active = 1, Locked = 0, Deleted = 0,
                TenantRegistryId = tenant, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            roleIds.Add(roleId);

            foreach (var permission in permissions)
            {
                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = permission, RoleRegistryId = roleId, Active = 1,
                    Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}SetUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenant });

            return userName;
        }

        private async Task<AskJoobySettingService> ServiceAsync(string user, IAskJoobySettings? settings = null,
            IReadOnlyDictionary<string, string>? environment = null, IStringLocalizer? strings = null,
            IServiceChangeBus? bus = null)
        {
            var context = fx.GetApplicationDbContext();
            opened.Add(context);

            return await AskJoobySettingService.CreateAsync(context, user, TestLog.NoOp,
                new AskJoobySettingEnvironment(TestDynamicEnvironment.Create(environment)),
                settings ?? new Invalidations(), strings, bus);
        }

        private static IStringLocalizer Localizer()
        {
            return new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(AskJoobySettingResources));
        }

        private static AskJoobySettingChangeDto Change(string value, string? note = null, int? expected = null)
        {
            return new AskJoobySettingChangeDto { Value = value, ChangeNote = note, ExpectedVersion = expected };
        }

        private async Task<int> LiveRowsAsync(int? tenant, string key)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.AskJoobySetting
                .CountAsync(w => w.TenantRegistryId == tenant && w.Key == key && w.Deleted == 0);
        }

        private sealed class Invalidations : IAskJoobySettings
        {
            public int Count;

            public Task<AskJoobySettingsSnapshot> SnapshotAsync(int tenantRegistryId,
                System.Threading.CancellationToken token = default)
            {
                return Task.FromResult(AskJoobySettingsSnapshot.FromEnvironment(null));
            }

            public void Invalidate()
            {
                Count++;
            }
        }

        [Fact]
        public async Task ALandlordSetsAGlobalOverrideAndTheViewShowsItsSourceAndVersionAsync()
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var service = await ServiceAsync(landlord);

            var view = await service.SetAsync(Wall, null, Change("200", "tighter while we measure"));

            view.EffectiveValue.Should().Be("200");
            view.Source.Should().Be("Global");
            view.Version.Should().Be(1);
            view.Default.Should().Be("600");
            view.Min.Should().Be("10");
            view.Max.Should().Be("3600");

            var list = await service.ListAsync(null);

            list.Scope.Should().Be("Global");
            list.Settings.Select(s => s.Key).Should().Contain(Wall);
            list.CanWrite.Should().BeTrue();

            await DeleteGlobalAsync(Wall);
        }

        private async Task DeleteGlobalAsync(string key)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobySettingVersion.Where(w => w.TenantRegistryId == null && w.Key == key).DeleteAsync();
            await dbContext.AskJoobySetting.Where(w => w.TenantRegistryId == null && w.Key == key).DeleteAsync();
        }

        [Fact]
        public async Task EverySaveWritesTheNextVersionAndTheHistoryListsThemNewestFirstAsync()
        {
            var (tenant, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await service.SetAsync(TopK, null, Change("4", "first"));
            await service.SetAsync(TopK, null, Change("6", "second"));
            var third = await service.SetAsync(TopK, null, Change("8"));

            third.Version.Should().Be(3);

            var history = await service.VersionsAsync(TopK, null);

            history.Select(h => h.Version).Should().Equal(3, 2, 1);
            history.Select(h => h.Value).Should().Equal("8", "6", "4");
            history.Select(h => h.Action).Should().OnlyContain(a => a == "Set");
            history.Last().ChangeNote.Should().Be("first");
            history.First().CreatedUser.Should().Be(admin);

            tenant.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task ResetLogicallyDeletesTheOverrideAndWritesAResetVersionAndALaterSetContinuesTheNumberingAsync()
        {
            var (tenant, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await service.SetAsync(TopK, null, Change("4"));

            var reset = await service.ResetAsync(TopK, null, Change("ignored", "back to default"));

            reset.Source.Should().Be("Default");
            reset.EffectiveValue.Should().Be("3");
            (await LiveRowsAsync(tenant, TopK)).Should().Be(0);

            await using (var dbContext = fx.GetDbContext())
            {
                var row = await dbContext.AskJoobySetting.SingleAsync(w => w.TenantRegistryId == tenant && w.Key == TopK);

                row.Deleted.Should().Be(1);
                row.DeletedUser.Should().Be(admin);
                row.DeletedDate.Should().NotBeNull();
            }

            var again = await service.SetAsync(TopK, null, Change("5"));

            again.Version.Should().Be(3, "a reset is a version too, and numbers are never reused");

            var history = await service.VersionsAsync(TopK, null);

            history.Select(h => h.Action).Should().Equal("Set", "Reset", "Set");
            history.Select(h => h.Value).Should().Equal("5", null, "4");
        }

        [Fact]
        public async Task ResettingWhereNothingIsOverriddenIsRefusedAsNotFoundAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            var act = async () => await service.ResetAsync(TopK, null, Change(""));

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task ARevertWritesANewVersionThatPointsAtTheOneItRestoredAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await service.SetAsync(TopK, null, Change("4"));
            await service.SetAsync(TopK, null, Change("9"));

            var reverted = await service.RevertAsync(TopK, null,
                new AskJoobySettingRevertDto { Version = 1, ChangeNote = "9 flooded the context" });

            reverted.EffectiveValue.Should().Be("4");
            reverted.Version.Should().Be(3);

            var latest = (await service.VersionsAsync(TopK, null)).First();

            latest.Action.Should().Be("Revert");
            latest.RevertedFromVersion.Should().Be(1);
            latest.ChangeNote.Should().Be("9 flooded the context");
        }

        [Fact]
        public async Task RevertingToAResetVersionOrAMissingVersionIsRefusedAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await service.SetAsync(TopK, null, Change("4"));
            await service.ResetAsync(TopK, null, Change(""));

            (await FluentActions.Awaiting(() => service.RevertAsync(TopK, null,
                    new AskJoobySettingRevertDto { Version = 2 })).Should().ThrowAsync<ValidationException>())
                .Which.Message.Should().Contain("reset");

            await FluentActions.Awaiting(() => service.RevertAsync(TopK, null,
                new AskJoobySettingRevertDto { Version = 99 })).Should().ThrowAsync<NotFoundException>();
        }

        [Theory]
        [InlineData("0", "at least 10")]
        [InlineData("-1", "at least 10")]
        [InlineData("3601", "at most 3600")]
        [InlineData("abc", "whole number")]
        [InlineData("1.5", "whole number")]
        public async Task ALandlordCannotPassTheCatalogueRangeAndZeroIsNotUnlimitedAsync(string value, string fragment)
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var service = await ServiceAsync(landlord);

            var act = async () => await service.SetAsync(Wall, null, Change(value));

            (await act.Should().ThrowAsync<ValidationException>()).Which.Message.Should().Contain(fragment);
            (await LiveRowsAsync(null, Wall)).Should().Be(0);
        }

        [Fact]
        public async Task ATenantMayTightenALimitButNotLoosenItAboveTheGlobalValueAndTheErrorNamesTheCeilingAsync()
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var (tenant, admin) = await SeedAsync(false, 88);

            var landlordService = await ServiceAsync(landlord);

            try
            {
                await landlordService.SetAsync(Wall, null, Change("200"));

                var service = await ServiceAsync(admin);

                var tightened = await service.SetAsync(Wall, null, Change("100"));

                tightened.Source.Should().Be("Tenant");
                tightened.Ceiling.Should().Be("200");

                var act = async () => await service.SetAsync(Wall, null, Change("300"));

                var failure = (await act.Should().ThrowAsync<ValidationException>()).Which;

                failure.Message.Should().Contain("200").And.Contain("global override");
                (await LiveRowsAsync(tenant, Wall)).Should().Be(1);
            }
            finally
            {
                await DeleteGlobalAsync(Wall);
            }
        }

        [Fact]
        public async Task ATenantLimitIsHeldToTheBuiltInDefaultWhenNothingGlobalIsSetAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            var act = async () => await service.SetAsync(Wall, null, Change("700"));

            (await act.Should().ThrowAsync<ValidationException>()).Which.Message.Should().Contain("600").And.Contain("default");
        }

        [Fact]
        public async Task ATenantCannotOverrideALandlordOnlySettingOrAnEnvironmentOnlyOneOrASecretAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            foreach (var (key, value) in new[]
                     {
                         ("AskJoobyEnableThinking", "True"), ("AskJoobyRequireWriteApproval", "False"),
                         ("AskJoobyApiKey", "sk-nope")
                     })
            {
                var act = async () => await service.SetAsync(key, null, Change(value));

                await act.Should().ThrowAsync<ValidationException>(key);
            }
        }

        [Fact]
        public async Task ALandlordCannotOverrideAnEnvironmentOnlySettingEitherAsync()
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var service = await ServiceAsync(landlord);

            var act = async () => await service.SetAsync("AskJoobyModel", null, Change("gpt-x"));

            (await act.Should().ThrowAsync<ValidationException>()).Which.Message.Should().Contain("environment");
        }

        [Fact]
        public async Task ASecretIsNeverReturnedOnlyWhetherItIsSetAsync()
        {
            var (_, admin) = await SeedAsync(false, 87);
            var service = await ServiceAsync(admin, environment: new Dictionary<string, string>
            {
                ["AskJoobyApiKey"] = "sk-live-do-not-leak"
            });

            var list = await service.ListAsync(null);

            var key = list.Settings.Single(s => s.Key == "AskJoobyApiKey");

            key.Secret.Should().BeTrue();
            key.IsSet.Should().BeTrue();
            key.EffectiveValue.Should().BeNull();
            key.EnvironmentValue.Should().BeNull();
            key.Default.Should().BeNull();
            System.Text.Json.JsonSerializer.Serialize(list).Should().NotContain("sk-live-do-not-leak");
        }

        [Fact]
        public async Task ReadOnlyAccessSeesEverythingButChangesNothingAndNoPermissionSeesNothingAsync()
        {
            var (_, reader) = await SeedAsync(false, 87);
            var (_, nobody) = await SeedAsync(false, 82);

            var readOnly = await ServiceAsync(reader);

            (await readOnly.ListAsync(null)).CanWrite.Should().BeFalse();
            (await readOnly.ListAsync(null)).Settings.Should().OnlyContain(s => !s.Editable);

            await FluentActions.Awaiting(() => readOnly.SetAsync(TopK, null, Change("4")))
                .Should().ThrowAsync<ForbiddenException>();

            var none = await ServiceAsync(nobody);

            await FluentActions.Awaiting(() => none.ListAsync(null)).Should().ThrowAsync<ForbiddenException>();
            await FluentActions.Awaiting(() => none.VersionsAsync(TopK, null)).Should().ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task ATenantAdministratorCannotReadOrWriteAnotherTenantAndSeesNotFoundNotForbiddenAsync()
        {
            var (_, one) = await SeedAsync(false, 88);
            var (otherTenant, _) = await SeedAsync(false, 88);
            var service = await ServiceAsync(one);

            await FluentActions.Awaiting(() => service.ListAsync(otherTenant)).Should().ThrowAsync<NotFoundException>();
            await FluentActions.Awaiting(() => service.SetAsync(TopK, otherTenant, Change("4"))).Should().ThrowAsync<NotFoundException>();
            await FluentActions.Awaiting(() => service.VersionsAsync(TopK, otherTenant)).Should().ThrowAsync<NotFoundException>();
            await FluentActions.Awaiting(() => service.ResetAsync(TopK, otherTenant, Change(""))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task ATenantAdministratorsOwnOverrideIsInvisibleToAnotherTenantAsync()
        {
            var (_, one) = await SeedAsync(false, 88);
            var (_, two) = await SeedAsync(false, 88);

            await (await ServiceAsync(one)).SetAsync(TopK, null, Change("9"));

            var view = (await (await ServiceAsync(two)).ListAsync(null)).Settings.Single(s => s.Key == TopK);

            view.Source.Should().Be("Default");
            view.TenantValue.Should().BeNull();
        }

        [Fact]
        public async Task ALandlordMaySetAndSeeAGivenTenantsOverrideAndNotAnUnknownTenantAsync()
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var (tenant, _) = await SeedAsync(false, 88);
            var service = await ServiceAsync(landlord);

            var view = await service.SetAsync(TopK, tenant, Change("7"));

            view.Source.Should().Be("Tenant");

            var list = await service.ListAsync(tenant);

            list.Scope.Should().Be("Tenant");
            list.TenantRegistryId.Should().Be(tenant);

            await FluentActions.Awaiting(() => service.ListAsync(2_000_000_000)).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task AnUnknownKeyIsNotFoundAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await FluentActions.Awaiting(() => service.SetAsync("AskJoobyNotASetting", null, Change("1")))
                .Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task SavingWithAStaleExpectedVersionIsRefusedAsAConflictAndChangesNothingAsync()
        {
            var (tenant, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await service.SetAsync(TopK, null, Change("4"));
            await service.SetAsync(TopK, null, Change("5"));

            await FluentActions.Awaiting(() => service.SetAsync(TopK, null, Change("6", expected: 1)))
                .Should().ThrowAsync<ConflictException>();

            (await service.ListAsync(null)).Settings.Single(s => s.Key == TopK).EffectiveValue.Should().Be("5");

            tenant.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task TwoSavesRacingFromTheSameVersionLeaveExactlyOneWinnerAndOneConflictAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var first = await ServiceAsync(admin);
            var second = await ServiceAsync(admin);

            await first.SetAsync(TopK, null, Change("4"));

            var results = await Task.WhenAll(
                Record.ExceptionAsync(() => first.SetAsync(TopK, null, Change("6", expected: 1))),
                Record.ExceptionAsync(() => second.SetAsync(TopK, null, Change("7", expected: 1))));

            results.Count(r => r is null).Should().Be(1);
            results.Count(r => r is ConflictException).Should().Be(1);
        }

        [Fact]
        public async Task EveryWriteInvalidatesTheResolverCacheAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var cache = new Invalidations();
            var service = await ServiceAsync(admin, cache);

            await service.SetAsync(TopK, null, Change("4"));
            await service.ResetAsync(TopK, null, Change(""));

            cache.Count.Should().Be(2);
        }

        [Fact]
        public async Task NothingIsEverPhysicallyDeletedWhenTheServiceRunsAsTheRestrictedApplicationRoleAsync()
        {
            var (tenant, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await service.SetAsync(TopK, null, Change("4"));
            await service.SetAsync(TopK, null, Change("5"));
            await service.ResetAsync(TopK, null, Change(""));
            await service.SetAsync(TopK, null, Change("6"));

            await using var dbContext = fx.GetDbContext();

            (await dbContext.AskJoobySetting.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(2,
                "a reset keeps its row so history is never lost");
            (await dbContext.AskJoobySettingVersion.CountAsync(w => w.TenantRegistryId == tenant)).Should().Be(4);
        }

        [Fact]
        public async Task TheUniqueIndexRefusesASecondLiveOverrideOfTheSameKeyAtTheSameScopeAsync()
        {
            var (tenant, _) = await SeedAsync(false, 88);

            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new AskJoobySetting
            {
                TenantRegistryId = tenant, Key = TopK, Value = "4", Version = 1, Deleted = 0
            });

            var act = async () => await dbContext.InsertAsync(new AskJoobySetting
            {
                TenantRegistryId = tenant, Key = TopK, Value = "5", Version = 2, Deleted = 0
            });

            await act.Should().ThrowAsync<Exception>();

            await dbContext.AskJoobySetting.Where(w => w.TenantRegistryId == tenant).Set(s => s.Deleted, (byte)1).UpdateAsync();

            await dbContext.InsertAsync(new AskJoobySetting
            {
                TenantRegistryId = tenant, Key = TopK, Value = "5", Version = 3, Deleted = 0
            });
        }

        [Fact]
        public async Task ANoteOverFiveHundredCharactersIsRefusedAsync()
        {
            var (_, admin) = await SeedAsync(false, 88);
            var service = await ServiceAsync(admin);

            await FluentActions.Awaiting(() => service.SetAsync(TopK, null, Change("4", new string('x', 501))))
                .Should().ThrowAsync<ValidationException>();
        }

        [Fact]
        public async Task AStoredValueThatIsOutOfRangeBySqlIsIgnoredAndFlaggedInTheViewAsync()
        {
            var (tenant, admin) = await SeedAsync(false, 87);

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new AskJoobySetting
                {
                    TenantRegistryId = tenant, Key = TopK, Value = "9999", Version = 1, Deleted = 0
                });
            }

            var view = (await (await ServiceAsync(admin)).ListAsync(null)).Settings.Single(s => s.Key == TopK);

            view.Note.Should().Be("InvalidIgnored");
            view.Source.Should().Be("Default");
            view.EffectiveValue.Should().Be("3");
        }

        [Fact]
        public async Task TheLabelAndDescriptionAreServedInTheCallersLanguageAndFallBackToEnglishAsync()
        {
            var (_, reader) = await SeedAsync(false, 87);
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                var service = await ServiceAsync(reader, strings: Localizer());

                CultureInfo.CurrentUICulture = new CultureInfo("fr");
                var french = (await service.ListAsync(null)).Settings.Single(s => s.Key == Wall);

                CultureInfo.CurrentUICulture = new CultureInfo("ka");
                var georgian = (await service.ListAsync(null)).Settings.Single(s => s.Key == Wall);

                CultureInfo.CurrentUICulture = new CultureInfo("en");
                var english = (await service.ListAsync(null)).Settings.Single(s => s.Key == Wall);

                french.Label.Should().Be("Temps alloué à un tour");
                georgian.Label.Should().Be("ერთი ბიჯისთვის დაშვებული დრო");
                english.Label.Should().Be("Time allowed for one turn");
                french.Description.Should().NotBe(english.Description).And.Contain("70");
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [Fact]
        public async Task WithoutALocalizerTheCatalogueEnglishIsServedAsync()
        {
            var (_, reader) = await SeedAsync(false, 87);

            var view = (await (await ServiceAsync(reader)).ListAsync(null)).Settings.Single(s => s.Key == Wall);

            view.Label.Should().Be("Time allowed for one turn");
        }

        [Fact]
        public async Task ASaveIsAnnouncedOnTheChangeBusAndAnotherNodeAttachedToItInvalidatesItsCacheAsync()
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var bus = new InProcessServiceChangeBus();
            var otherNode = new Invalidations();

            using var subscription = AskJoobySettingInvalidation.Attach(bus, otherNode);

            var service = await ServiceAsync(landlord, bus: bus);

            await service.SetAsync(Wall, null, Change("200"));

            otherNode.Count.Should().Be(1, "the other node must drop its cached values on the announcement");

            await DeleteGlobalAsync(Wall);
        }

        [Fact]
        public async Task AFailingBusNeverFailsTheSaveAsync()
        {
            var (_, landlord) = await SeedAsync(true, 88);
            var service = await ServiceAsync(landlord, bus: new ThrowingBus());

            var view = await service.SetAsync(Wall, null, Change("210"));

            view.EffectiveValue.Should().Be("210");

            await DeleteGlobalAsync(Wall);
        }

        private sealed class ThrowingBus : IServiceChangeBus
        {
            public Task PublishAsync(Jube.Service.Reactivity.Models.ServiceChangeEvent change,
                System.Threading.CancellationToken token = default)
            {
                throw new InvalidOperationException("backplane down");
            }

            public IDisposable Subscribe(Func<Jube.Service.Reactivity.Models.ServiceChangeEvent, Task> handler)
            {
                return new Noop();
            }

            private sealed class Noop : IDisposable
            {
                public void Dispose()
                {
                }
            }
        }
    }
}
