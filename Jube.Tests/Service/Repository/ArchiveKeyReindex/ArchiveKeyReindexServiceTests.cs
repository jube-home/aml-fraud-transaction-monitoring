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
using Jube.BackgroundJobs;
using Jube.Dto.Options;
using Jube.Service.Exceptions.Repository.ArchiveKeyReindex;
using Jube.Service.Repository.ArchiveKeyReindex;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Repository.ArchiveKeyReindex
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyReindexServiceTests(DatabaseFixture fx)
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AServiceIsRefusedWithoutAnAuthenticatedUserAsync(string? userName)
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var act = () => scenario.ServiceAsync(dbContext, userName);

            await act.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task AUserOfNoTenantIsRefusedAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var act = () => scenario.ServiceAsync(dbContext, fx.Seed.UserNoTenant);

            await act.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task ListIsScopedToTheTenantTheCallerIsSwitchedIntoAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var own = await scenario.InsertAsync(scenario.A, "OwnKey", ArchiveKeyReindexStatus.Indexed);
            var foreign = await scenario.InsertAsync(scenario.B, "ForeignKey", ArchiveKeyReindexStatus.Indexed);

            await using var dbContext = fx.GetDbContext();

            var tenantA = await (await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission)).ListAsync();
            var tenantB = await (await scenario.ServiceAsync(dbContext, fx.Seed.UserTenantB)).ListAsync();
            var landlord = await (await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser)).ListAsync();

            tenantA.Select(s => s.Guid).Should().Contain(own.Guid).And.NotContain(foreign.Guid);
            tenantB.Select(s => s.Guid).Should().Contain(foreign.Guid).And.NotContain(own.Guid);
            landlord.Select(s => s.Guid).Should().Contain(own.Guid).And.NotContain(foreign.Guid);

            await scenario.SwitchLandlordAsync(scenario.B.TenantRegistryId);

            var switched = await (await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser)).ListAsync();

            switched.Select(s => s.Guid).Should().Contain(foreign.Guid).And.NotContain(own.Guid);
            tenantA.Should().OnlyContain(c => c.TenantName == tenantA[0].TenantName);
        }

        [Fact]
        public async Task ListRefusesAUserWhoCannotReadAnyModelAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);
            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            await ((Func<Task>)(() => service.ListAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.GetByFieldAsync(6, Guid.NewGuid()))).Should()
                .ThrowAsync<ForbiddenException>();
            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => service.GetByModelAsync(scenario.A.Guid))).Should()
                .ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task ACancelledCallerStopsEveryReadAndTheRequestAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var record = await scenario.InsertAsync(scenario.A, "Cancelled", ArchiveKeyReindexStatus.Indexed);

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            using var source = new CancellationTokenSource();
            await source.CancelAsync();
            var token = source.Token;

            await ((Func<Task>)(() => service.ListAsync(token: token))).Should()
                .ThrowAsync<OperationCanceledException>();
            await ((Func<Task>)(() => service.GetAsync(record.Guid, token: token)))
                .Should().ThrowAsync<OperationCanceledException>();
            await ((Func<Task>)(() => service.RequestAsync(record.Guid, token))).Should()
                .ThrowAsync<OperationCanceledException>();

            await using var verify = fx.GetDbContext();

            // ReSharper disable once MethodSupportsCancellation
            (await (await scenario.ServiceAsync(verify, fx.Seed.LandlordUser)).GetAsync(record.Guid)).StatusId
                .Should().Be((int)ArchiveKeyReindexStatus.Indexed);
        }

        [Fact]
        public async Task ListCarriesTheModelTheFieldTheStatusTheCountersAndAPercentageAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var running = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Running, 6, r =>
            {
                r.ClaimedBy = "NodeOne";
                r.HeartbeatDate = DateTime.UtcNow;
                r.HighWaterMarkId = 200;
                r.LastArchiveId = 50;
                r.Scanned = 50;
                r.WithValue = 40;
                r.Inserted = 40;
            });

            var indexed = await scenario.InsertAsync(scenario.A, "Done", ArchiveKeyReindexStatus.Indexed, 6, r =>
            {
                r.HighWaterMarkId = 10;
                r.LastArchiveId = 10;
                r.CompletedDate = DateTime.UtcNow;
            });

            await using var dbContext = fx.GetDbContext();

            var list = await (await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission)).ListAsync();

            var runningDto = list.Single(s => s.Guid == running.Guid);
            var indexedDto = list.Single(s => s.Guid == indexed.Guid);

            runningDto.EntityAnalysisModelName.Should().Be(scenario.A.Name);
            runningDto.EntityAnalysisModelGuid.Should().Be(scenario.A.Guid);
            runningDto.Key.Should().Be("Amount");
            runningDto.SourceKindId.Should().Be(6);
            runningDto.StatusId.Should().Be((int)ArchiveKeyReindexStatus.Running);
            runningDto.Percent.Should().Be(25);
            runningDto.Continuing.Should().BeFalse();
            runningDto.StatusPhrase.Should().Contain("25");
            runningDto.WithValue.Should().Be(40);
            indexedDto.Percent.Should().Be(100);
            indexedDto.StatusPhrase.Should().Contain("built");
        }

        [Fact]
        public async Task ARunningRecordWithNoNodeHoldingItIsContinuingAndNotDeadAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var row = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Running, 6, r =>
            {
                r.ClaimedBy = null;
                r.HighWaterMarkId = 100;
                r.LastArchiveId = 60;
            });

            await using var dbContext = fx.GetDbContext();

            var dto = await (await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission)).GetAsync(row.Guid);

            dto.Continuing.Should().BeTrue();
            dto.StatusPhrase.Should().Contain("continuing").And.Contain("60");
        }

        [Fact]
        public async Task ListFiltersByStatusAndModelAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var failed = await scenario.InsertAsync(scenario.A, "One", ArchiveKeyReindexStatus.Failed);
            await scenario.InsertAsync(scenario.A, "Two", ArchiveKeyReindexStatus.Indexed);
            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var byStatus = await service.ListAsync((int)ArchiveKeyReindexStatus.Failed, scenario.A.Guid);
            var byOtherModel = await service.ListAsync(entityAnalysisModelGuid: Guid.NewGuid());

            byStatus.Select(s => s.Guid).Should().Equal(failed.Guid);
            byOtherModel.Should().BeEmpty();
        }

        [Theory]
        [InlineData("57014", "longer than")]
        [InlineData("23505", "twice")]
        [InlineData("53100", "resources")]
        [InlineData("53200", "resources")]
        [InlineData("XX000", "unexpected")]
        [InlineData("42P01", "unexpected")]
        public async Task AFailedRecordStatesAPlainReasonForItsErrorCodeAndNeverDatabaseTextAsync(string code,
            string expected)
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var row = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Failed, 6,
                r => r.ErrorCode = code);

            await using var dbContext = fx.GetDbContext();

            var dto = await (await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission)).GetAsync(row.Guid);

            dto.ErrorCode.Should().Be(code);
            dto.ErrorMessage.Should().Contain(expected);
            dto.StatusPhrase.Should().Contain("failed").And.Contain(dto.ErrorMessage!);
            dto.StatusPhrase.Should().NotContain("relation").And.NotContain("Npgsql");
        }

        [Fact]
        public async Task GetReadsAnotherTenantsRecordAsNotFoundForTheLandlordTooUntilSwitchedAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var own = await scenario.InsertAsync(scenario.A, "Own", ArchiveKeyReindexStatus.Indexed);
            var foreign = await scenario.InsertAsync(scenario.B, "Foreign", ArchiveKeyReindexStatus.Indexed);

            await using var dbContext = fx.GetDbContext();

            var tenantA = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var landlord = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await tenantA.GetAsync(own.Guid)).Key.Should().Be("Own");
            await ((Func<Task>)(() => landlord.GetAsync(foreign.Guid))).Should().ThrowAsync<NotFoundException>();

            await scenario.SwitchLandlordAsync(scenario.B.TenantRegistryId);

            (await (await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser)).GetAsync(foreign.Guid)).Key
                .Should().Be("Foreign");

            await ((Func<Task>)(() => tenantA.GetAsync(foreign.Guid))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => tenantA.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task GetWithAWaitReturnsOnceTheBuildHasFinishedAndWithNoWaitReturnsAtOnceAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var row = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Running, 6, r =>
            {
                r.ClaimedBy = "NodeOne";
                r.HighWaterMarkId = 100;
                r.LastArchiveId = 10;
            });

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var immediate = await service.GetAsync(row.Guid);

            immediate.StatusId.Should().Be((int)ArchiveKeyReindexStatus.Running);

            var finishing = Task.Run(async () =>
            {
                await Task.Delay(1500);

                // ReSharper disable once AccessToDisposedClosure
                await scenario.ExecuteAsync(
                    "UPDATE \"ArchiveKeyReindex\" SET \"StatusId\" = 4, \"ClaimedBy\" = NULL, \"LastArchiveId\" = 100, \"CompletedDate\" = now() at time zone 'utc' WHERE \"Guid\" = @guid",
                    ("guid", row.Guid));
            });

            var waited = await service.GetAsync(row.Guid, 30);

            await finishing;

            waited.StatusId.Should().Be((int)ArchiveKeyReindexStatus.Indexed);
            waited.Percent.Should().Be(100);
        }

        [Fact]
        public async Task GetByFieldReturnsTheStatusLineOfAFlaggedFieldAndANotFlaggedShapeForOneWithNoRecordAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var flagged = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Indexed, 6, r =>
            {
                r.CompletedDate = DateTime.UtcNow;
                r.WithValue = 1200;
            });

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var line = await service.GetByFieldAsync(flagged.SourceKindId, flagged.SourceGuid);
            var none = await service.GetByFieldAsync(6, Guid.NewGuid());

            line.HasRecord.Should().BeTrue();
            line.Guid.Should().Be(flagged.Guid);
            line.StatusId.Should().Be((int)ArchiveKeyReindexStatus.Indexed);
            line.WithValue.Should().Be(1200);
            line.CompletedDate.Should().NotBeNull();
            none.HasRecord.Should().BeFalse();
            none.StatusId.Should().Be(0);
            none.Guid.Should().BeNull();
            none.StatusPhrase.Should().Contain("Not flagged");
        }

        [Fact]
        public async Task GetByFieldShowsAnotherTenantsFieldExactlyAsAFieldWithNoRecordAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var foreign = await scenario.InsertAsync(scenario.B, "Foreign", ArchiveKeyReindexStatus.Failed, 6,
                r => r.ErrorCode = "57014");

            await using var dbContext = fx.GetDbContext();

            var tenantA = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await scenario.SwitchLandlordAsync(scenario.B.TenantRegistryId);

            var landlord = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var hidden = await tenantA.GetByFieldAsync(foreign.SourceKindId, foreign.SourceGuid);
            var absent = await tenantA.GetByFieldAsync(foreign.SourceKindId, Guid.NewGuid());
            var seen = await landlord.GetByFieldAsync(foreign.SourceKindId, foreign.SourceGuid);

            hidden.Should().BeEquivalentTo(absent);
            hidden.HasRecord.Should().BeFalse();
            seen.HasRecord.Should().BeTrue();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(99)]
        [InlineData(-1)]
        public async Task GetByFieldRefusesAKindOfFieldThatHasNoArchiveKeysAsync(int kind)
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);
            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.GetByFieldAsync(kind, Guid.NewGuid())))
                .Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task GetByFieldRefusesAnEmptyGuidAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);
            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.GetByFieldAsync(6, Guid.Empty)))
                .Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task GetByModelCountsTheFieldsOfTheModelByStatusAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            await scenario.InsertAsync(scenario.A, "One", ArchiveKeyReindexStatus.Indexed);
            await scenario.InsertAsync(scenario.A, "Two", ArchiveKeyReindexStatus.Indexed);
            await scenario.InsertAsync(scenario.A, "Three", ArchiveKeyReindexStatus.Running, 6,
                r => r.HighWaterMarkId = 10);
            await scenario.InsertAsync(scenario.A, "Four", ArchiveKeyReindexStatus.Pending);
            await scenario.InsertAsync(scenario.A, "Five", ArchiveKeyReindexStatus.AwaitingSynchronisation);
            await scenario.InsertAsync(scenario.A, "Six", ArchiveKeyReindexStatus.Failed);
            await scenario.InsertAsync(scenario.A, "Seven", ArchiveKeyReindexStatus.Retired);
            await scenario.InsertAsync(scenario.B, "Other", ArchiveKeyReindexStatus.Failed);

            await using var dbContext = fx.GetDbContext();

            var summary = await (await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission))
                .GetByModelAsync(scenario.A.Guid);

            summary.EntityAnalysisModelGuid.Should().Be(scenario.A.Guid);
            summary.EntityAnalysisModelName.Should().Be(scenario.A.Name);
            summary.Indexed.Should().Be(2);
            summary.Running.Should().Be(1);
            summary.Pending.Should().Be(1);
            summary.AwaitingSynchronisation.Should().Be(1);
            summary.Failed.Should().Be(1);
            summary.Retired.Should().Be(1);
            summary.Indexing.Should().Be(3);
            summary.Total.Should().Be(6);
            summary.Fields.Should().HaveCount(7);
        }

        [Fact]
        public async Task GetByModelReadsAnotherTenantsModelAsNotFoundAndANewModelAsAnEmptySummaryAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            await using var dbContext = fx.GetDbContext();

            var tenantA = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => tenantA.GetByModelAsync(scenario.B.Guid))).Should()
                .ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => tenantA.GetByModelAsync(Guid.NewGuid()))).Should()
                .ThrowAsync<NotFoundException>();

            var empty = await tenantA.GetByModelAsync(scenario.A.Guid);

            await scenario.SwitchLandlordAsync(scenario.B.TenantRegistryId);

            var other = await (await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser))
                .GetByModelAsync(scenario.B.Guid);

            empty.Total.Should().Be(0);
            empty.Indexing.Should().Be(0);
            empty.Fields.Should().BeEmpty();
            other.EntityAnalysisModelGuid.Should().Be(scenario.B.Guid);
        }

        [Fact]
        public async Task RequestIsForTheLandlordOnlyEvenForTheTenantThatOwnsTheRecordAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var own = await scenario.InsertAsync(scenario.A, "Own", ArchiveKeyReindexStatus.Indexed);

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.RequestAsync(own.Guid))).Should().ThrowAsync<ForbiddenException>();

            (await scenario.ReadAsync(own.Guid)).StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);

            ArchiveKeyReindexService.RequestRequiresLandlord.Should().BeTrue();
            ArchiveKeyReindexService.RequestRequiredPermissions.Should().BeEmpty();
            ArchiveKeyReindexService.RequiresLandlord.Should().BeFalse();
            ArchiveKeyReindexService.RequiredPermissions.Should().NotBeEmpty();
        }

        [Theory]
        [InlineData(ArchiveKeyReindexStatus.Indexed)]
        [InlineData(ArchiveKeyReindexStatus.Failed)]
        public async Task RequestMovesAnIndexedOrFailedRecordBackToPendingAsAManualRequestAndWakesTheJobAsync(
            ArchiveKeyReindexStatus status)
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var row = await scenario.InsertAsync(scenario.A, "Amount", status, 6, r =>
            {
                r.ErrorCode = status == ArchiveKeyReindexStatus.Failed ? "57014" : null;
                r.HighWaterMarkId = 500;
                r.LastArchiveId = 500;
                r.Scanned = 500;
                r.WithValue = 400;
                r.Inserted = 400;
                r.CompletedDate = DateTime.UtcNow;
                r.RunCount = 2;
            });

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await JobWakeSignal.WaitAsync(JobWakeNames.ArchiveKeyReindex, TimeSpan.Zero, CancellationToken.None);

            var dto = await service.RequestAsync(row.Guid);

            var woken = await JobWakeSignal.WaitAsync(JobWakeNames.ArchiveKeyReindex, TimeSpan.FromSeconds(5),
                CancellationToken.None);

            var stored = await scenario.ReadAsync(row.Guid);

            woken.Should().BeTrue();
            dto.StatusId.Should().Be((int)ArchiveKeyReindexStatus.Pending);
            dto.RequestKindId.Should().Be((int)ArchiveKeyReindexRequestKind.Manual);
            stored.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
            stored.RequestKindId.Should().Be((short)ArchiveKeyReindexRequestKind.Manual);
            stored.RequestedUser.Should().Be(fx.Seed.LandlordUser);
            stored.EligibleDate.Should().NotBeNull();
            stored.CompletedDate.Should().BeNull();
            stored.ErrorCode.Should().BeNull();
            stored.LastArchiveId.Should().Be(0);
            stored.Scanned.Should().Be(0);
            stored.Inserted.Should().Be(0);
            stored.RunCount.Should().Be(2);
        }

        [Theory]
        [InlineData(ArchiveKeyReindexStatus.AwaitingSynchronisation)]
        [InlineData(ArchiveKeyReindexStatus.Pending)]
        [InlineData(ArchiveKeyReindexStatus.Running)]
        [InlineData(ArchiveKeyReindexStatus.Retired)]
        public async Task RequestRefusesARecordThatIsNotIndexedOrFailedAndLeavesItUntouchedAsync(
            ArchiveKeyReindexStatus status)
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var row = await scenario.InsertAsync(scenario.A, "Amount", status, 6, r =>
            {
                r.ClaimedBy = status == ArchiveKeyReindexStatus.Running ? "NodeOne" : null;
                r.LastArchiveId = 7;
            });

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.RequestAsync(row.Guid))).Should().ThrowAsync<ConflictException>();

            var stored = await scenario.ReadAsync(row.Guid);

            stored.StatusId.Should().Be((short)status);
            stored.RequestKindId.Should().Be((short)ArchiveKeyReindexRequestKind.FlagApproved);
            stored.LastArchiveId.Should().Be(7);
        }

        [Fact]
        public async Task RequestingTwiceInARowRefusesTheSecondAndAnUnknownRecordIsNotFoundAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var row = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Indexed);

            await using var dbContext = fx.GetDbContext();

            var service = await scenario.ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await service.RequestAsync(row.Guid);

            await ((Func<Task>)(() => service.RequestAsync(row.Guid))).Should().ThrowAsync<ConflictException>();
            await ((Func<Task>)(() => service.RequestAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
        }
    }
}