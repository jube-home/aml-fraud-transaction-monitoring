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
using Jube.Cryptography;
using Jube.Data.Context;
using Jube.Dto.Repository.AskJoobyModelProfile;
using Jube.Service.Exceptions.Repository.AskJoobyModelProfile;
using Jube.Service.Reactivity;
using Jube.Service.Repository.AskJoobyModelProfile;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.AskJoobyModelProfile
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyModelProfileServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string ApiKey = "an-endpoint-key-of-no-value";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly ModelProfileKeyStore keys = new(() => "a-test-server-secret");
        private readonly string prefix = $"{DatabaseFixture.Prefix}Profile{Guid.NewGuid():N}"[..28];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyModelProfile.Where(w => w.Name.StartsWith(prefix)).DeleteAsync();
        }

        private static Task<AskJoobyModelProfileService> ServiceAsync(DbContext dbContext, string? userName,
            ILog? log = null)
        {
            return AskJoobyModelProfileService.CreateAsync(dbContext, userName, log ?? TestLog.NoOp, localizers,
                new NullServiceChangeBus(), keys);
        }

        private AskJoobyModelProfileDto Profile(string suffix = "", Action<AskJoobyModelProfileDto>? change = null)
        {
            var dto = new AskJoobyModelProfileDto
            {
                Name = prefix + suffix, Endpoint = "https://models.invalid/v1", Model = "a-model",
                ThinkingDialectId = 1,
                ThinkingEffort = 1, MemoryTierId = 6, ThirdParty = true, Active = true
            };

            change?.Invoke(dto);

            return dto;
        }

        private async Task<AskJoobyModelProfileDto> CreateAsync(AskJoobyModelProfileDto dto)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            return await service.CreateAsync(dto);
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
        public async Task EveryOperationIsForTheLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.ListAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.GetByGuidAsync(Guid.NewGuid()))).Should()
                .ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.CreateAsync(Profile()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.UpdateAsync(Profile()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.DeleteAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() =>
                    service.SetApiKeyAsync(Guid.NewGuid(), new AskJoobyModelProfileKeyDto { ApiKey = ApiKey })))
                .Should().ThrowAsync<ForbiddenException>();
            AskJoobyModelProfileService.RequiresLandlord.Should().BeTrue();
            AskJoobyModelProfileService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task ACreatedProfileIsReadBackWithAGuidAndNoKeyAsync()
        {
            var created = await CreateAsync(Profile("A", d => d.Description = "  a note  "));

            created.Guid.Should().NotBe(Guid.Empty);
            created.ApiKeySet.Should().BeFalse();
            created.Description.Should().Be("a note");
            created.Version.Should().Be(1);

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.GetByGuidAsync(created.Guid)).Name.Should().Be(prefix + "A");
            (await service.GetAsync(created.Id)).Guid.Should().Be(created.Guid);
            (await service.ListAsync()).Select(s => s.Guid).Should().Contain(created.Guid);
        }

        [Fact]
        public async Task ANameThatAnotherProfileHoldsIsRefusedWithoutRegardToCaseAsync()
        {
            await CreateAsync(Profile("B"));

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var act = () => service.CreateAsync(Profile("B", d => d.Name = d.Name!.ToUpperInvariant()));

            await act.Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task ACreateCarryingTheIdGuidAndNameOfAnExistingProfileIsRefusedNotFailedAsync()
        {
            var existing = await CreateAsync(Profile("C"));

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var act = () => service.CreateAsync(Profile("C", d =>
            {
                d.Id = existing.Id;
                d.Guid = existing.Guid;
                d.Description = "c:/Windows/system.ini";
            }));

            await act.Should().ThrowAsync<DtoValidationException>();

            var unchanged = await service.GetByGuidAsync(existing.Guid);
            unchanged.Description.Should().BeNull();
            unchanged.Version.Should().Be(1);
        }

        [Fact]
        public async Task ACreateIgnoresAClientSuppliedIdAndGuidAsync()
        {
            var supplied = Guid.NewGuid();

            var created = await CreateAsync(Profile("D", d =>
            {
                d.Id = 987654;
                d.Guid = supplied;
            }));

            created.Guid.Should().NotBe(supplied);
            created.Id.Should().NotBe(987654);
        }

        [Theory]
        [InlineData("ftp://host/v1")]
        [InlineData("https://user:pass@host/v1")]
        [InlineData("https://host/v1?x=1")]
        [InlineData("https://host/v1/chat/completions")]
        [InlineData("host/v1")]
        [InlineData("")]
        public async Task AnUnsafeEndpointIsRefusedAsync(string endpoint)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var act = () => service.CreateAsync(Profile("E", d => d.Endpoint = endpoint));

            await act.Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task OutOfRangeValuesAreRefusedAndNamedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var findings = await service.ValidateAsync(Profile("R", d =>
            {
                d.ThinkingDialectId = 9;
                d.MemoryTierId = 0;
                d.ThinkingEffort = 5;
                d.Temperature = 3;
                d.MaxOutputTokens = 10;
                d.ContextWindowTokens = 10;
                d.InputPricePerMillion = -1;
                d.Model = string.Empty;
            }));

            findings.Should().HaveCountGreaterThanOrEqualTo(7);
            (await service.ValidateAsync(Profile("Fine"))).Should().BeEmpty();
        }

        [Fact]
        public async Task OnlyOneProfileMayBeTheBaselineAsync()
        {
            await using var dbContext = fx.GetDbContext();

            if (!await dbContext.AskJoobyModelProfile.AnyAsync(w => w.Deleted == 0 && w.Baseline == 1))
            {
                await CreateAsync(Profile("Base1", d => d.Baseline = true));
            }

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var act = () => service.CreateAsync(Profile("Base2", d => d.Baseline = true));

            await act.Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task UpdateChangesTheProfileAndRaisesTheVersionAsync()
        {
            var created = await CreateAsync(Profile("U"));

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            created.Model = "another-model";
            created.MemoryTierId = 3;

            var updated = await service.UpdateAsync(created);

            updated.Model.Should().Be("another-model");
            updated.MemoryTierId.Should().Be(3);
            updated.Version.Should().Be(2);
            updated.UpdatedUser.Should().Be(fx.Seed.LandlordUser);
        }

        [Fact]
        public async Task AKeyIsStoredProtectedAndOnlyReportedAsSetAsync()
        {
            var created = await CreateAsync(Profile("K"));

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var set = await service.SetApiKeyAsync(created.Guid, new AskJoobyModelProfileKeyDto { ApiKey = ApiKey });

            set.ApiKeySet.Should().BeTrue();

            var stored = await dbContext.AskJoobyModelProfile.Where(w => w.Guid == created.Guid)
                .Select(s => s.ProtectedApiKey).SingleAsync();

            stored.Should().NotContain(ApiKey);
            keys.Unprotect(stored, created.Guid).Should().Be(ApiKey);

            (await service.ClearApiKeyAsync(created.Guid)).ApiKeySet.Should().BeFalse();
        }

        [Theory]
        [InlineData("")]
        [InlineData("has space")]
        [InlineData("tab\there")]
        public async Task AnUnacceptableKeyIsRefusedAsync(string key)
        {
            var created = await CreateAsync(Profile("KB"));

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var act = () => service.SetApiKeyAsync(created.Guid, new AskJoobyModelProfileKeyDto { ApiKey = key });

            await act.Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task DeleteRemovesTheProfileAndItsKeyAndRefusesWhileARunIsActiveAsync()
        {
            var created = await CreateAsync(Profile("D"));

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await service.SetApiKeyAsync(created.Guid, new AskJoobyModelProfileKeyDto { ApiKey = ApiKey });

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Guid == Guid.Empty).DeleteAsync();
            var instance = await new Jube.Data.Repository.AskJoobyBenchmarkInstanceRepository(dbContext).InsertAsync(
                new Jube.Data.Poco.AskJoobyBenchmarkInstance
                {
                    AskJoobyModelProfileId = created.Id, KindId = 1, Model = "m", EndpointHost = "h",
                    ThinkingDialectId = 1, Repeats = 1, AreaIds = string.Empty, AskIds = string.Empty, MaxAsks = 1,
                    MaxTokens = 1, EgressConfirmedUser = "u", EgressConfirmedDate = DateTime.UtcNow
                }, "u");

            await ((Func<Task>)(() => service.DeleteAsync(created.Guid))).Should().ThrowAsync<ConflictException>();

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == instance.Id).DeleteAsync();

            (await service.DeleteAsync(created.Guid)).Should().BeTrue();
            await ((Func<Task>)(() => service.GetByGuidAsync(created.Guid))).Should().ThrowAsync<NotFoundException>();

            var row = await dbContext.AskJoobyModelProfile.SingleAsync(w => w.Guid == created.Guid);

            row.Deleted.Should().Be(1);
            row.ProtectedApiKey.Should().BeNull();
        }

        [Fact]
        public async Task AnUnknownProfileIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.GetByGuidAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.DeleteAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() =>
                    service.SetApiKeyAsync(Guid.NewGuid(), new AskJoobyModelProfileKeyDto { ApiKey = ApiKey })))
                .Should().ThrowAsync<NotFoundException>();
        }
    }
}