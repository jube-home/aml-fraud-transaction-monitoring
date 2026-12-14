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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Exceptions.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Reactivity;
using Jube.Service.Repository.AskJoobyBenchmarkInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.AskJoobyBenchmarkInstance
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyBenchmarkInstanceServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly BenchmarkLimits defaultLimits =
            new(300, 6000000, 3, 400000, 40, 300, 60, 5, 20, 20, 0.8);

        private readonly string prefix = $"{DatabaseFixture.Prefix}Run{Guid.NewGuid():N}"[..28];
        private int profileId;
        private Guid profileGuid;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var profile = await new AskJoobyModelProfileRepository(dbContext, "test").InsertAsync(
                new Jube.Data.Poco.AskJoobyModelProfile
                {
                    Name = prefix, Endpoint = "https://models.invalid:8443/v1", Model = "a-model",
                    ThinkingDialectId = 1,
                    ThinkingEffort = 1, MemoryTierId = 3, ThirdParty = 1, Active = 1, InputPricePerMillion = 1,
                    OutputPricePerMillion = 2
                });

            profileId = profile.Id;
            profileGuid = profile.Guid;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var instances = await dbContext.AskJoobyBenchmarkInstance.Where(w => w.AskJoobyModelProfileId == profileId)
                .Select(s => s.Id).ToListAsync();

            await dbContext.AskJoobyBenchmarkProbeResult.Where(w => instances.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkAskResult.Where(w => instances.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => instances.Contains(w.Id)).DeleteAsync();
            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).DeleteAsync();
        }

        private static Task<AskJoobyBenchmarkInstanceService> ServiceAsync(DbContext dbContext, string? userName,
            BenchmarkLimits? limits = null, ILog? log = null)
        {
            return AskJoobyBenchmarkInstanceService.CreateAsync(dbContext, userName, log ?? TestLog.NoOp, localizers,
                new NullServiceChangeBus(), limits ?? defaultLimits, TestLog.NoOp);
        }

        private AskJoobyBenchmarkInstanceRequestDto Request(
            AskJoobyBenchmarkKind kind = AskJoobyBenchmarkKind.Compatibility,
            bool confirm = true)
        {
            return new AskJoobyBenchmarkInstanceRequestDto
            {
                ProfileGuid = profileGuid, KindId = (int)kind, Repeats = 1, ConfirmExternalEgress = confirm
            };
        }

        private async Task<long> SeedCompatibilityAsync(bool blockingFailure)
        {
            await using var dbContext = fx.GetDbContext();

            var instance = await new AskJoobyBenchmarkInstanceRepository(dbContext).InsertAsync(
                new Jube.Data.Poco.AskJoobyBenchmarkInstance
                {
                    AskJoobyModelProfileId = profileId, KindId = 1, Model = "m", EndpointHost = "h",
                    ThinkingDialectId = 1, Repeats = 1, AreaIds = string.Empty, AskIds = string.Empty, MaxAsks = 1,
                    MaxTokens = 1, EgressConfirmedUser = "u", EgressConfirmedDate = DateTime.UtcNow
                }, "u");

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == instance.Id)
                .Set(s => s.StatusId, (short)3).Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync();

            foreach (var probe in Enum.GetValues<AskJoobyCompatibilityProbe>())
            {
                var blocked = blockingFailure && probe == AskJoobyCompatibilityProbe.ToolCallValidJson;

                await new AskJoobyBenchmarkProbeResultRepository(dbContext).InsertAsync(new AskJoobyBenchmarkProbeResult
                {
                    AskJoobyBenchmarkInstanceId = instance.Id, ProbeId = (short)probe,
                    OutcomeId = (short)(blocked ? AskJoobyProbeOutcome.Failed : AskJoobyProbeOutcome.Passed),
                    Blocking = (short)(blocked ? 1 : 0)
                });
            }

            return instance.Id;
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

            await ((Func<Task>)(() => service.StartAsync(Request()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.CancelAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.DeleteAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() =>
                    service.CompareAsync(new AskJoobyBenchmarkInstanceCompareRequestDto { Guids = [Guid.NewGuid()] })))
                .Should().ThrowAsync<ForbiddenException>();
            AskJoobyBenchmarkInstanceService.RequiresLandlord.Should().BeTrue();
        }

        [Fact]
        public async Task ACompatibilityCheckIsQueuedWithTheProfileValuesCopiedAndTheEgressConfirmationRecordedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var guid = await service.StartAsync(Request());
            var instance = await service.GetAsync(guid);

            instance.StatusId.Should().Be((int)AskJoobyBenchmarkStatus.Pending);
            instance.KindId.Should().Be((int)AskJoobyBenchmarkKind.Compatibility);
            instance.ProfileGuid.Should().Be(profileGuid);
            instance.Model.Should().Be("a-model");
            instance.EndpointHost.Should().Be("models.invalid:8443");
            instance.EgressConfirmedUser.Should().Be(fx.Seed.LandlordUser);
            instance.EgressConfirmedDate.Should().NotBeNull();
            instance.MaxAsks.Should().Be(defaultLimits.MaxAsks);
            instance.MaxTokens.Should().Be(defaultLimits.MaxTokens);
        }

        [Fact]
        public async Task AStartWithoutTheEgressConfirmationOrWithBadValuesIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.StartAsync(Request(confirm: false)))).Should()
                .ThrowAsync<DtoValidationException>();

            var badKind = Request();
            badKind.KindId = 9;
            await ((Func<Task>)(() => service.StartAsync(badKind))).Should().ThrowAsync<DtoValidationException>();

            var tooMany = Request(AskJoobyBenchmarkKind.Benchmark);
            tooMany.Repeats = defaultLimits.MaxRepeats + 1;
            await ((Func<Task>)(() => service.StartAsync(tooMany))).Should().ThrowAsync<DtoValidationException>();

            var unknownAsk = Request(AskJoobyBenchmarkKind.Benchmark);
            unknownAsk.AskIds = ["NOPE"];
            await ((Func<Task>)(() => service.StartAsync(unknownAsk))).Should().ThrowAsync<DtoValidationException>();

            var unknownArea = Request(AskJoobyBenchmarkKind.Benchmark);
            unknownArea.AreaIds = [999];
            await ((Func<Task>)(() => service.StartAsync(unknownArea))).Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task AnUnknownOrInactiveProfileCannotBeRunAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var unknown = Request();
            unknown.ProfileGuid = Guid.NewGuid();
            await ((Func<Task>)(() => service.StartAsync(unknown))).Should().ThrowAsync<NotFoundException>();

            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).Set(s => s.Active, (short)0)
                .UpdateAsync();

            await ((Func<Task>)(() => service.StartAsync(Request()))).Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task ABenchmarkNeedsACompletedCompatibilityCheckWithNoBlockingFailureAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.StartAsync(Request(AskJoobyBenchmarkKind.Benchmark))))
                .Should().ThrowAsync<ConflictException>();

            await SeedCompatibilityAsync(true);

            await ((Func<Task>)(() => service.StartAsync(Request(AskJoobyBenchmarkKind.Benchmark))))
                .Should().ThrowAsync<ConflictException>();

            await SeedCompatibilityAsync(false);

            var guid = await service.StartAsync(Request(AskJoobyBenchmarkKind.Benchmark));

            (await service.GetAsync(guid)).KindId.Should().Be((int)AskJoobyBenchmarkKind.Benchmark);
        }

        [Fact]
        public async Task TheQueueIsCappedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser, defaultLimits with { MaxPending = 0 });

            await ((Func<Task>)(() => service.StartAsync(Request()))).Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task CancelStopsAPendingRunAndAsksARunningOneToStopAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var pending = await service.StartAsync(Request());

            (await service.CancelAsync(pending)).Should().BeTrue();
            (await service.GetAsync(pending)).StatusId.Should().Be((int)AskJoobyBenchmarkStatus.Cancelled);

            var running = await service.StartAsync(Request());

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Guid == running)
                .Set(s => s.StatusId, (short)2).UpdateAsync();

            (await service.CancelAsync(running)).Should().BeTrue();

            var instance = await service.GetAsync(running);

            instance.StatusId.Should().Be((int)AskJoobyBenchmarkStatus.Running);
            instance.CancelRequested.Should().BeTrue();

            await ((Func<Task>)(() => service.CancelAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task DeleteIsRefusedWhileActiveAndLogicalOnceFinishedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var guid = await service.StartAsync(Request());

            await ((Func<Task>)(() => service.DeleteAsync(guid))).Should().ThrowAsync<ConflictException>();

            await service.CancelAsync(guid);

            (await service.DeleteAsync(guid)).Should().BeTrue();
            await ((Func<Task>)(() => service.GetAsync(guid))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task GetWaitsUpToTheRequestedTimeForARunToFinishAndNoLongerAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var guid = await service.StartAsync(Request());
            var started = DateTime.UtcNow;

            var instance = await service.GetAsync(guid, 2);

            (DateTime.UtcNow - started).Should().BeGreaterThan(TimeSpan.FromSeconds(1.5)).And
                .BeLessThan(TimeSpan.FromSeconds(10));
            instance.StatusId.Should().Be((int)AskJoobyBenchmarkStatus.Pending);

            await service.CancelAsync(guid);

            var finished = DateTime.UtcNow;

            (await service.GetAsync(guid, 30)).StatusId.Should().Be((int)AskJoobyBenchmarkStatus.Cancelled);
            (DateTime.UtcNow - finished).Should().BeLessThan(TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task TheProbesOfACompatibilityCheckAreListedWithTheirTextAndTheVerdictIsSummarisedAsync()
        {
            var id = await SeedCompatibilityAsync(true);

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);
            var guid = await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id).Select(s => s.Guid)
                .SingleAsync();

            var probes = await service.ListProbeResultsAsync(guid);

            probes.Should().HaveCount(Enum.GetValues<AskJoobyCompatibilityProbe>().Length);
            probes.Should().OnlyContain(o =>
                !string.IsNullOrWhiteSpace(o.Title) && !string.IsNullOrWhiteSpace(o.Meaning));
            probes.Single(s => s.ProbeId == (int)AskJoobyCompatibilityProbe.ToolCallValidJson).Hint
                .Should().NotBeNullOrWhiteSpace();
            probes.Single(s => s.ProbeId == (int)AskJoobyCompatibilityProbe.Streaming).Hint.Should().BeEmpty();

            var summary = await service.SummaryAsync(guid);

            summary.Verdict!.MainChat.Should().BeFalse();
        }

        [Fact]
        public async Task CompareNeedsBetweenOneAndTwentyRunsAndAnUnknownRunIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() =>
                    service.CompareAsync(new AskJoobyBenchmarkInstanceCompareRequestDto { Guids = [] })))
                .Should().ThrowAsync<DtoValidationException>();
            await ((Func<Task>)(() => service.CompareAsync(new AskJoobyBenchmarkInstanceCompareRequestDto
                    { Guids = [.. Enumerable.Range(0, 21).Select(_ => Guid.NewGuid())] })))
                .Should().ThrowAsync<DtoValidationException>();

            await ((Func<Task>)(() => service.CompareAsync(new AskJoobyBenchmarkInstanceCompareRequestDto
                { Guids = [Guid.NewGuid()] }))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.ExportCsvAsync(new AskJoobyBenchmarkInstanceCompareRequestDto
                { Guids = [Guid.NewGuid()] }))).Should().ThrowAsync<NotFoundException>();
        }
    }
}