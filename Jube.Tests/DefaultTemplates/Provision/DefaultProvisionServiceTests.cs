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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Exceptions.Repository.DefaultProvision;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProvisionServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Fact]
        public async Task ProvisionCopiesEveryTemplateAndTakesTheLatchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var result = await service.ProvisionAsync(1);

            result.Copied.Should().Be(scenario.TemplateCount);
            result.AreaId.Should().Be(1);
            (await scenario.LatchAsync(scenario.A.TenantId)).Should().NotBeNull();
            (await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha)).Name.Should().Contain("Alpha");
        }

        [Fact]
        public async Task ProvisionTwiceIsAConflictAndCopiesNothingMoreAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);
            await service.ProvisionAsync(1);
            var before = (await scenario.CopiesAsync(scenario.A.TenantId)).Count;

            var again = async () => await service.ProvisionAsync(1);

            await again.Should().ThrowAsync<ConflictException>();
            (await scenario.CopiesAsync(scenario.A.TenantId)).Count.Should().Be(before);
        }

        [Fact]
        public async Task TwoTenantsProvisionIndependentlyAsync()
        {
            await using var dbA = fx.GetDbContext();
            await using var dbB = fx.GetDbContext();

            await (await scenario.ServiceAsync(dbA, scenario.A.User)).ProvisionAsync(1);
            await (await scenario.ServiceAsync(dbB, scenario.B.User)).ProvisionAsync(1);

            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().HaveCount(scenario.Templates.Count);
            (await scenario.CopiesAsync(scenario.B.TenantId)).Should().HaveCount(scenario.Templates.Count);
            (await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha)).Guid.Should()
                .NotBe((await scenario.CopyOfAsync(scenario.B.TenantId, scenario.Alpha)).Guid);
        }

        [Fact]
        public async Task ConcurrentProvisionsOfOneTenantCopyOnceAsync()
        {
            var outcomes = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
            {
                await using var dbContext = fx.GetDbContext();
                var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

                try
                {
                    await service.ProvisionAsync(1);

                    return true;
                }
                catch (ConflictException)
                {
                    return false;
                }
            }));

            outcomes.Count(c => c).Should().Be(1);
            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().HaveCount(scenario.Templates.Count);
        }

        [Fact]
        public async Task AUserWithoutTheProvisionPermissionIsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var call = async () => await service.ProvisionAsync(1);

            await call.Should().ThrowAsync<ForbiddenException>();
            (await scenario.LatchAsync(scenario.A.TenantId)).Should().BeNull();
        }

        [Fact]
        public async Task ANullOrUnknownUserIsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var none = async () => await scenario.ServiceAsync(dbContext, null);
            // ReSharper disable once AccessToDisposedClosure
            var unknown = async () => await scenario.ServiceAsync(dbContext, "no-such-user-" + Guid.NewGuid());

            await none.Should().ThrowAsync<NotAuthenticatedException>();
            await unknown.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(-1)]
        public async Task AnAreaOutsideTheRegistryIsAValidationFailureAsync(int areaId)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var call = async () => await service.ProvisionAsync(areaId);

            await call.Should().ThrowAsync<DtoValidationException>();
        }

        [Theory]
        [InlineData(5)]
        public async Task AnAreaThatIsNotRegisteredIsRefusedAndCopiesNothingAsync(int areaId)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var call = async () => await service.ProvisionAsync(areaId);

            await call.Should().ThrowAsync<DtoValidationException>();
            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().BeEmpty();
        }

        [Fact]
        public async Task StateReportsNotProvisionedThenProvisionedWithCountsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var before = await service.StateAsync(1);
            await service.ProvisionAsync(1);
            var after = await service.StateAsync(1);

            before.Provisioned.Should().BeFalse();
            after.Provisioned.Should().BeTrue();
            after.ProvisionedUser.Should().Be(scenario.A.User);
            after.TemplateCount.Should().Be(scenario.TemplateCount);
            after.PristineCount.Should().Be(scenario.TemplateCount);
            after.EditedCount.Should().Be(0);
            after.MissingCount.Should().Be(0);
        }

        [Fact]
        public async Task StateOfOneTenantNeverShowsAnotherTenantsLatchAsync()
        {
            await using var dbA = fx.GetDbContext();
            await using var dbB = fx.GetDbContext();
            await (await scenario.ServiceAsync(dbA, scenario.A.User)).ProvisionAsync(1);

            var state = await (await scenario.ServiceAsync(dbB, scenario.B.User)).StateAsync(1);

            state.Provisioned.Should().BeFalse();
        }

        [Fact]
        public async Task ResetBeforeProvisionIsAConflictAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var call = async () => await service.ResetAsync(1);

            await call.Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task ProvisionPublishesOneChangeEventForTheAreaAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            await service.ProvisionAsync(1);
            await Task.Delay(50);

            scenario.Bus.Published.Should().Contain(e => e.Area == "VisualisationRegistry");
        }

        [Fact]
        public async Task ACancelledTokenStopsProvisionAndLeavesNoLatchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);
            using var source = new System.Threading.CancellationTokenSource();
            await source.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            var call = async () => await service.ProvisionAsync(1, source.Token);

            await call.Should().ThrowAsync<OperationCanceledException>();
            (await scenario.LatchAsync(scenario.A.TenantId)).Should().BeNull();
            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().BeEmpty();
        }

        [Fact]
        public async Task TheLandlordWithoutTheGrantMayStillProvisionItsOwnTenantAsync()
        {
            var home = await scenario.LandlordHomeAsync();
            await scenario.AddAdministratorRoleAsync(home);
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var result = await service.ProvisionAsync(1);

            result.Copied.Should().Be(scenario.TemplateCount);
            await scenario.ExecuteAsync("DELETE FROM \"DefaultProvision\" WHERE \"TenantRegistryId\" = @t",
                ("t", home));
        }
    }
}
