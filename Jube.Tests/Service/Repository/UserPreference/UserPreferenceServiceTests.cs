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
using Jube.Dto.Repository.UserPreference;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Exceptions.Repository.UserPreference;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.UserPreference;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.EntityAnalysisModel.CapturingBus;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.UserPreference
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class UserPreferenceServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Slots = "hotkeySlots";
        private const string Recents = "paletteRecents";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.UserPreference.Where(w => w.UserName.StartsWith(DatabaseFixture.Prefix)).DeleteAsync();
        }

        private static Task<UserPreferenceService> BuildServiceAsync(DbContext dbContext, string? userName,
            ILog? log = null, ILog? auditLog = null, IServiceChangeBus? serviceChangeBus = null)
        {
            return UserPreferenceService.CreateAsync(dbContext, userName, log ?? TestLog.NoOp, localizers,
                serviceChangeBus ?? new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        private static UserPreferenceRequestDto Body(string? json) => new() { Json = json };

        [Fact]
        public async Task CreateServiceWithNullBlankOrUnknownUserThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, null));
            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, "  "));
            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UnknownUser));
        }

        [Fact]
        public async Task CreateServiceWithUserInNoTenantThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UserNoTenant));
        }

        [Fact]
        public async Task GetWhenNothingHasBeenSavedReturnsNullAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            (await service.GetAsync(Slots)).Should().BeNull();
        }

        [Fact]
        public async Task SaveThenGetRoundTripsTheValueUnderItsKeyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.SaveAsync(Slots, Body("[\"decide.note\",null,\"go.cases\"]"));

            saved.Key.Should().Be(Slots);
            saved.Json.Should().Contain("decide.note");

            var read = (await service.GetAsync(Slots)).Required();

            read.Key.Should().Be(Slots);
            read.Json.Should().Be(saved.Json);
        }

        [Fact]
        public async Task TheCollapsedCardsKeyIsAcceptedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.SaveAsync("collapsedCards", Body("[\"form:Tag:Audit\"]"));

            saved.Json.Should().Contain("form:Tag:Audit");
        }

        [Fact]
        public async Task SaveStoresTheCallersTenantAndNameFromTheServerAndStampsBothDatesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await service.SaveAsync(Slots, Body("{}"));

            var row = await dbContext.UserPreference.SingleAsync(w => w.UserName == fx.Seed.UserWithPermission);

            row.Key.Should().Be(Slots);
            row.TenantRegistryId.Should().BeGreaterThan(0);
            row.CreatedDate.Required().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(30));
            row.UpdatedDate.Required().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task SaveTwiceReplacesTheValueInTheSameRowAndKeepsTheCreatedDateAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await service.SaveAsync(Slots, Body("{\"v\":1}"));

            var first = await dbContext.UserPreference.SingleAsync(w => w.UserName == fx.Seed.UserWithPermission);

            await Task.Delay(20);
            await service.SaveAsync(Slots, Body("{\"v\":2}"));

            var rows = await dbContext.UserPreference.Where(w => w.UserName == fx.Seed.UserWithPermission)
                .ToListAsync();

            rows.Should().ContainSingle();
            rows[0].Id.Should().Be(first.Id);
            rows[0].Json.Should().Contain("2");
            rows[0].CreatedDate.Should().Be(first.CreatedDate);
            rows[0].UpdatedDate.Required().Should().BeAfter(first.UpdatedDate.Required());
            (await service.GetAsync(Slots)).Required().Json.Should().Contain("2");
        }

        [Fact]
        public async Task EachKeyIsKeptSeparatelyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await service.SaveAsync(Slots, Body("[\"a\"]"));
            await service.SaveAsync(Recents, Body("[\"b\"]"));

            (await service.GetAsync(Slots)).Required().Json.Should().Contain("a");
            (await service.GetAsync(Recents)).Required().Json.Should().Contain("b");
            (await dbContext.UserPreference.CountAsync(w => w.UserName == fx.Seed.UserWithPermission)).Should().Be(2);
        }

        [Fact]
        public async Task AnotherUserInTheSameTenantNeitherSeesNorOverwritesItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var mine = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var theirs = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            await mine.SaveAsync(Slots, Body("{\"owner\":\"mine\"}"));

            (await theirs.GetAsync(Slots)).Should().BeNull();

            await theirs.SaveAsync(Slots, Body("{\"owner\":\"theirs\"}"));

            (await mine.GetAsync(Slots)).Required().Json.Should().Contain("mine");
            (await theirs.GetAsync(Slots)).Required().Json.Should().Contain("theirs");
            (await dbContext.UserPreference.CountAsync(w => w.Key == Slots
                                                            && (w.UserName == fx.Seed.UserWithPermission
                                                                || w.UserName == fx.Seed.UserWithoutPermission)))
                .Should().Be(2);
        }

        [Fact]
        public async Task AnotherTenantNeitherSeesNorOverwritesItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenantA = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var tenantB = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            await tenantA.SaveAsync(Slots, Body("{\"t\":\"A\"}"));
            await tenantB.SaveAsync(Slots, Body("{\"t\":\"B\"}"));

            (await tenantA.GetAsync(Slots)).Required().Json.Should().Contain("A");
            (await tenantB.GetAsync(Slots)).Required().Json.Should().Contain("B");
        }

        [Fact]
        public async Task ARowSavedUnderAnotherTenantForTheSameNameIsNotReadAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await dbContext.InsertAsync(new Data.Poco.UserPreference
            {
                TenantRegistryId = int.MaxValue,
                UserName = fx.Seed.UserWithPermission,
                Key = Slots,
                Json = "{\"foreign\":true}",
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow
            });

            (await service.GetAsync(Slots)).Should().BeNull();

            await service.SaveAsync(Slots, Body("{\"mine\":true}"));

            (await dbContext.UserPreference.CountAsync(w => w.UserName == fx.Seed.UserWithPermission)).Should().Be(2);
            (await dbContext.UserPreference.SingleAsync(w => w.TenantRegistryId == int.MaxValue
                                                             && w.UserName == fx.Seed.UserWithPermission))
                .Json.Should().Contain("foreign");
        }

        [Theory]
        [InlineData("other")]
        [InlineData("HOTKEYSLOTS")]
        [InlineData(" hotkeySlots")]
        [InlineData("hotkeySlots/../x")]
        [InlineData("")]
        [InlineData(null)]
        public async Task AKeyOutsideTheAllowListIsNotFoundOnReadRefusedOnWriteAndNothingIsWrittenAsync(string? key)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var write = () => service.SaveAsync(key, Body("{}"));

            (await service.GetAsync(key)).Should().BeNull();
            (await write.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .Contain(e => e.ErrorCode == "KeyNotAllowed");

            (await dbContext.UserPreference.CountAsync(w => w.UserName == fx.Seed.UserWithPermission)).Should().Be(0);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("{\"a\":")]
        [InlineData("\"a\\u0000b\"")]
        [InlineData("{\"a\\u0000\":1}")]
        public async Task JsonThatIsMissingOrInvalidOrCannotBeStoredIsRefusedAndNothingIsWrittenAsync(string? json)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var act = () => service.SaveAsync(Slots, Body(json));

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .Contain(e => e.ErrorCode == "JsonInvalid");

            (await dbContext.UserPreference.CountAsync(w => w.UserName == fx.Seed.UserWithPermission)).Should().Be(0);
        }

        [Fact]
        public async Task JsonOfTwentyThousandCharactersIsKeptAndOneMoreIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var exactly = "\"" + new string('x', UserPreferenceService.MaxJsonLength - 2) + "\"";
            var tooMuch = "\"" + new string('x', UserPreferenceService.MaxJsonLength - 1) + "\"";

            exactly.Length.Should().Be(UserPreferenceService.MaxJsonLength);

            (await service.SaveAsync(Slots, Body(exactly))).Json.Should()
                .HaveLength(UserPreferenceService.MaxJsonLength);

            var act = () => service.SaveAsync(Slots, Body(tooMuch));

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors.Should()
                .Contain(e => e.ErrorCode == "JsonTooLarge");
            (await service.GetAsync(Slots)).Required().Json.Should().HaveLength(UserPreferenceService.MaxJsonLength);
        }

        [Fact]
        public async Task SaveWithANullRequestThrowsArgumentNullAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var act = () => service.SaveAsync(Slots, null);

            await act.Should().ThrowAsync<ArgumentNullException>();
        }

        [Fact]
        public async Task SeveralFirstSavesAtOnceLeaveOneRowAndNoErrorAsync()
        {
            var saves = Enumerable.Range(0, 6).Select(async i =>
            {
                await using var dbContext = fx.GetDbContext();
                var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

                await service.SaveAsync(Slots, Body("{\"n\":" + i + "}"));
            });

            await Task.WhenAll(saves);

            await using var check = fx.GetDbContext();

            (await check.UserPreference.CountAsync(w => w.UserName == fx.Seed.UserWithPermission)).Should().Be(1);
        }

        [Fact]
        public async Task OperationsHonourCancellationAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            using var cts = new CancellationTokenSource();

            await cts.CancelAsync();

            var token = cts.Token;

            await ((Func<Task>)(() => service.GetAsync(Slots, token))).Should()
                .ThrowAsync<OperationCanceledException>();
            await ((Func<Task>)(() => service.SaveAsync(Slots, Body("{}"), token))).Should()
                .ThrowAsync<OperationCanceledException>();

            (await dbContext.UserPreference.CountAsync(w => w.UserName == fx.Seed.UserWithPermission,
                token: CancellationToken.None)).Should().Be(0);
        }

        [Fact]
        public async Task SaveDoesNotPublishAChangeEventAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var bus = new CapturingBus();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, serviceChangeBus: bus);

            await service.SaveAsync(Slots, Body("{}"));
            await service.SaveAsync(Slots, Body("{\"a\":1}"));

            bus.Published.Should().BeEmpty();
        }

        [Fact]
        public async Task EachOperationLogsExactlyOneAuditRecordAndAValidationFailureWarnsNotErrorsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var saveAudit = new TestLog();
            var saveService = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, auditLog: saveAudit);

            await saveService.SaveAsync(Slots, Body("{}"));

            saveAudit.Entries.Should().ContainSingle();
            saveAudit.Entries[0].Message.Should().Contain("area=UserPreference op=Save");

            var getAudit = new TestLog();
            var getService = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, auditLog: getAudit);

            await getService.GetAsync(Slots);

            getAudit.Entries.Should().ContainSingle();
            getAudit.Entries[0].Message.Should().Contain("op=Get");

            var capturingLog = new TestLog();
            var refusing = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, capturingLog);
            var act = () => refusing.SaveAsync("other", Body("{}"));

            await act.Should().ThrowAsync<DtoValidationException>();

            capturingLog.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public void NoUserPreferenceToolReachesTheAskJoobyCatalogue()
        {
            ServiceToolCatalogue.All.Select(t => t.Name).Should().NotContain(n => n.StartsWith("UserPreference"));
        }
    }
}