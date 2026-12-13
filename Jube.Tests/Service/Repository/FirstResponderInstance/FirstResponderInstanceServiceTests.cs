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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dto.Repository.FirstResponderInstance;
using Jube.Service.Exceptions.Repository.FirstResponderInstance;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Reactivity;
using Jube.Service.Repository.FirstResponderInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Query.FirstResponder;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.FirstResponderInstance
{
    using FirstResponderInstanceService = FirstResponderInstanceService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderInstanceServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<Guid> guids = [];

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.FirstResponderInstance.Where(w => w.StatusId == 1 || w.StatusId == 2)
                .Set(s => s.StatusId, (short)4).UpdateAsync();
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var ids = await dbContext.FirstResponderInstance.Where(w => guids.Contains(w.Guid)).Select(s => s.Id)
                .ToListAsync();

            await dbContext.FirstResponderResult.Where(w => ids.Contains(w.FirstResponderInstanceId)).DeleteAsync();
            await dbContext.FirstResponderInstance.Where(w => ids.Contains(w.Id)).DeleteAsync();
        }

        private static Task<FirstResponderInstanceService> ServiceAsync(DbContext dbContext, string? userName,
            ILog? log = null, ILog? auditLog = null)
        {
            return FirstResponderInstanceService.CreateAsync(dbContext, userName, log ?? TestLog.NoOp, localizers,
                new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        private async Task<Guid> StartAsync(FirstResponderInstanceRequestDto? model = null)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);
            var guid = await service.StartAsync(model);

            guids.Add(guid);

            return guid;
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

            await ((Func<Task>)(() => service.StartAsync(null))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListResultsAsync(Guid.NewGuid()))).Should()
                .ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.DeleteAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();

            FirstResponderInstanceService.RequiresLandlord.Should().BeTrue();
            FirstResponderInstanceService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task AStartWithNoWindowQueuesTheLastFifteenMinutesAsync()
        {
            var before = DateTime.UtcNow;

            var guid = await StartAsync();

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.FirstResponderInstance.SingleAsync(w => w.Guid == guid);

            row.StatusId.Should().Be((short)FirstResponderInstanceStatus.Pending);
            row.CreatedUser.Should().Be(fx.Seed.LandlordUser);
            row.CatalogueHash.Should().Be(FirstResponderCatalogue.Hash);
            row.Deleted.Should().Be(0);
            row.WindowToDate.Should().BeCloseTo(before, TimeSpan.FromSeconds(30));
            (row.WindowToDate - row.WindowFromDate).Should().Be(TimeSpan.FromMinutes(15));
            row.ContrastToDate.Should().Be(row.WindowFromDate);
            (row.ContrastToDate - row.ContrastFromDate).Should().Be(TimeSpan.FromMinutes(15));
        }

        [Fact]
        public async Task AStartWithAWindowKeepsThatWindowAsync()
        {
            var from = DateTime.UtcNow.AddDays(-2);

            var guid = await StartAsync(new FirstResponderInstanceRequestDto
            {
                WindowFromDate = from, WindowToDate = from.AddHours(3)
            });

            await using var dbContext = fx.GetDbContext();
            var dto = await (await ServiceAsync(dbContext, fx.Seed.LandlordUser)).GetAsync(guid);

            dto.WindowFromDate.Should().BeCloseTo(from, TimeSpan.FromMilliseconds(1));
            dto.WindowToDate.Should().BeCloseTo(from.AddHours(3), TimeSpan.FromMilliseconds(1));
            dto.StatusId.Should().Be((int)FirstResponderInstanceStatus.Pending);
            dto.ContrastToDate.Should().BeCloseTo(from, TimeSpan.FromMilliseconds(1));
            dto.ContrastFromDate.Should().BeCloseTo(from.AddHours(-3), TimeSpan.FromMilliseconds(1));
        }

        [Fact]
        public async Task AContrastWindowThatIsGivenIsKeptAsync()
        {
            var now = DateTime.UtcNow;

            var guid = await StartAsync(new FirstResponderInstanceRequestDto
            {
                ContrastFromDate = now.AddDays(-1).AddMinutes(-15), ContrastToDate = now.AddDays(-1)
            });

            await using var dbContext = fx.GetDbContext();
            var dto = await (await ServiceAsync(dbContext, fx.Seed.LandlordUser)).GetAsync(guid);

            dto.ContrastFromDate.Should().BeCloseTo(now.AddDays(-1).AddMinutes(-15), TimeSpan.FromMilliseconds(1));
            dto.ContrastToDate.Should().BeCloseTo(now.AddDays(-1), TimeSpan.FromMilliseconds(1));
        }

        public static TheoryData<int?, int?, string> BadContrastWindows()
        {
            return new TheoryData<int?, int?, string>
            {
                { -60, -120, "ContrastToDateGreaterThan" },
                { -60, null, "ContrastToDateGreaterThan" },
                { null, -60, "ContrastToDateGreaterThan" },
                { -60 * 30, -60, "ContrastMaximumHours" },
                { -30, 60, "ContrastToDateNotInFuture" }
            };
        }

        [Theory]
        [MemberData(nameof(BadContrastWindows))]
        public async Task AContrastWindowThatIsBackwardsHalfGivenTooLongOrInTheFutureIsRefusedAsync(int? fromMinutes,
            int? toMinutes, string code)
        {
            var now = DateTime.UtcNow;

            var act = () => StartAsync(new FirstResponderInstanceRequestDto
            {
                ContrastFromDate = fromMinutes is null ? null : now.AddMinutes(fromMinutes.Value),
                ContrastToDate = toMinutes is null ? null : now.AddMinutes(toMinutes.Value)
            });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors
                .Should().Contain(e => e.ErrorCode == code);
        }

        public static TheoryData<int, int, string> BadWindows()
        {
            return new TheoryData<int, int, string>
            {
                { -60, -60, "WindowToDateGreaterThan" },
                { -60, -120, "WindowToDateGreaterThan" },
                { -60 * 30, -60, "WindowMaximumHours" },
                { -30, 60, "WindowToDateNotInFuture" },
                { -60 * 24 * 8, -60 * 24 * 8 + 30, "WindowFromDateMaximumAge" }
            };
        }

        [Theory]
        [MemberData(nameof(BadWindows))]
        public async Task AWindowThatIsBackwardsTooLongInTheFutureOrTooOldIsRefusedAsync(int fromMinutes,
            int toMinutes, string code)
        {
            var now = DateTime.UtcNow;

            var act = () => StartAsync(new FirstResponderInstanceRequestDto
            {
                WindowFromDate = now.AddMinutes(fromMinutes), WindowToDate = now.AddMinutes(toMinutes)
            });

            (await act.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors
                .Should().Contain(e => e.ErrorCode == code);
        }

        [Fact]
        public async Task ASecondStartIsRefusedWhileOneIsPendingAsync()
        {
            await StartAsync();

            var act = () => StartAsync();

            await act.Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task AReportThatDoesNotExistIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.ListResultsAsync(Guid.NewGuid()))).Should()
                .ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.DeleteAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task TheResultsOfAFinishedReportAreListedWithWhatEachCheckMeansAsync()
        {
            var guid = await StartAsync();

            await new FirstResponderJob(fx.ConnectionString, TestLog.NoOp, [new FixedCheckSource(2)])
                .RunNextAsync("test");

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var instance = await service.GetAsync(guid);
            instance.StatusId.Should().Be((int)FirstResponderInstanceStatus.Succeeded);
            instance.AlertCount.Should().Be(2);
            instance.ChecksEvaluated.Should().Be(3);

            var results = await service.ListResultsAsync(guid);

            results.Select(s => (s.CheckKey, s.Subject, s.Value, s.Threshold)).Should().BeEquivalentTo([
                ("Fixed.Value", "s1", 1d, 0d), ("Fixed.Value", "s2", 2d, 0d)
            ]);

            (await service.ListResultsAsync(guid, (int)FirstResponderSeverity.Note)).Should().BeEmpty();
            (await service.ListResultsAsync(guid, familyId: (int)FirstResponderFamily.Runtime)).Should().HaveCount(2);
            (await service.ListResultsAsync(guid, take: 1)).Should().HaveCount(1);
            (await service.ListAsync()).Should().Contain(w => w.Guid == guid);
        }

        [Fact]
        public async Task AResultOfACatalogueCheckCarriesItsTitleAndMeaningAsync()
        {
            var guid = await StartAsync();

            await using (var seed = fx.GetDbContext())
            {
                var id = (await seed.FirstResponderInstance.SingleAsync(w => w.Guid == guid)).Id;
                var check = FirstResponderCatalogue.All[0];

                await seed.InsertAsync(new FirstResponderResult
                {
                    FirstResponderInstanceId = id, CheckKey = check.Key, FamilyId = (short)check.Family,
                    SeverityId = (short)check.Severity, Subject = "node", Value = 9, Threshold = 1,
                    ComparisonId = (short)check.Comparison, ThresholdSourceId = 1, Unit = check.Unit,
                    SampleCount = 1, CreatedDate = DateTime.UtcNow
                });
            }

            await using var dbContext = fx.GetDbContext();
            var result = (await (await ServiceAsync(dbContext, fx.Seed.LandlordUser)).ListResultsAsync(guid)).Single();

            result.Title.Should().Be(FirstResponderCatalogue.All[0].Title);
            result.Meaning.Should().Be(FirstResponderCatalogue.All[0].Meaning);
        }

        [Fact]
        public async Task APendingReportCannotBeDeletedAndAFinishedOneLeavesTheListAsync()
        {
            var guid = await StartAsync();

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.DeleteAsync(guid))).Should().ThrowAsync<ConflictException>();

            await new FirstResponderJob(fx.ConnectionString, TestLog.NoOp, [new FixedCheckSource(1)])
                .RunNextAsync("test");

            (await service.DeleteAsync(guid)).Should().BeTrue();
            (await service.ListAsync()).Should().NotContain(w => w.Guid == guid);
            await ((Func<Task>)(() => service.GetAsync(guid))).Should().ThrowAsync<NotFoundException>();

            var row = await dbContext.FirstResponderInstance.SingleAsync(w => w.Guid == guid);
            row.Deleted.Should().Be(1);
            row.DeletedUser.Should().Be(fx.Seed.LandlordUser);
            row.DeletedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task AStartWritesOneAuditLineAndACancelledCallIsRethrownAsync()
        {
            var audit = new TestLog();

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser, auditLog: audit);

            guids.Add(await service.StartAsync(null));

            audit.Entries.Should().ContainSingle(e => e.Message.Contains("FirstResponderInstance")
                                                      && e.Message.Contains("Start"));

            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => service.ListAsync(token: cancelled.Token)))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task CancelStopsAPendingReportAndAsksARunningOneToStopAsync()
        {
            var pending = await StartAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

                (await service.CancelAsync(pending)).Should().BeTrue();
                (await service.GetAsync(pending)).StatusId.Should().Be((int)FirstResponderInstanceStatus.Cancelled);
            }

            var running = await StartAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.FirstResponderInstance.Where(w => w.Guid == running)
                    .Set(s => s.StatusId, (short)2).Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync();

                var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);
                var cancelled = await service.CancelAsync(running);
                var instance = await service.GetAsync(running);

                cancelled.Should().BeTrue();
                instance.StatusId.Should().Be((int)FirstResponderInstanceStatus.Running);
                instance.CancelRequested.Should().BeTrue();
            }
        }

        [Fact]
        public async Task CancelOfAnUnknownReportIsNotFoundAndOfAFinishedOneReturnsFalseAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.CancelAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();

            var guid = await StartAsync();

            await dbContext.FirstResponderInstance.Where(w => w.Guid == guid).Set(s => s.StatusId, (short)3)
                .UpdateAsync();

            (await service.CancelAsync(guid)).Should().BeFalse();
        }

        [Fact]
        public async Task CancelIsForTheLandlordOnlyAsync()
        {
            var guid = await StartAsync();

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.CancelAsync(guid))).Should().ThrowAsync<ForbiddenException>();
        }
    }
}