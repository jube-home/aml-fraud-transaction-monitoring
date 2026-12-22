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
using Jube.Dto.Repository.PlatformHold;
using Jube.Service.Exceptions.Repository.PlatformHold;
using Jube.Service.Reactivity;
using Jube.Service.Repository.PlatformHold;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.PlatformHold
{
    using PlatformHoldService = PlatformHoldService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PlatformHoldServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private PlatformHoldRowLock rowLock = null!;
        private string nodeInstance = null!;

        public async Task InitializeAsync()
        {
            rowLock = await PlatformHoldRowLock.EnterAsync(fx.ConnectionString);
            nodeInstance = "ZzTestPlatformHoldNode" + Guid.NewGuid().ToString("N");
        }

        public async Task DisposeAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.PlatformHoldNode.Where(w => w.Instance.StartsWith(nodeInstance)).DeleteAsync();
            }

            await rowLock.DisposeAsync();
        }

        private static Task<PlatformHoldService> ServiceAsync(DbContext dbContext, string? userName)
        {
            return PlatformHoldService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private static PlatformHoldRequestDto Request(bool held, string? reason, int? version = null)
        {
            return new PlatformHoldRequestDto { Held = held, Reason = reason!, Version = version };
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

            await ((Func<Task>)(() => service.GetAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.SetAsync(Request(true, "migration")))).Should()
                .ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.ListHistoryAsync())).Should().ThrowAsync<ForbiddenException>();

            await using var check = fx.GetDbContext();
            (await new PlatformHoldRepository(check).GetAsync()).Held.Should().BeFalse();

            PlatformHoldService.RequiresLandlord.Should().BeTrue();
            PlatformHoldService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task TheLandlordSeesTheSwitchWithTheNodesThatReportAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await new PlatformHoldNodeRepository(dbContext).UpsertAsync(new Data.Poco.PlatformHoldNode
            {
                Instance = nodeInstance, AppliedVersion = 0, Held = true, InvokeInFlight = 2, JobsRunning = 1,
                RequestsInFlight = 0, Quiesced = false
            });

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var state = await service.GetAsync();

            state.Held.Should().BeFalse();
            state.Nodes.Should().Contain(n => n.Instance == nodeInstance && n.InvokeInFlight == 2
                                                                         && n.JobsRunning == 1 && !n.Quiesced);
        }

        [Fact]
        public async Task AStoppedNodeAndANodeThatHasNotReportedForTwoMinutesAreFlaggedAndALiveNodeIsNotAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new PlatformHoldNodeRepository(dbContext);

            foreach (var suffix in new[] { "Live", "Stopped", "Silent", "StoppedAndOld" })
            {
                await repository.UpsertAsync(new Data.Poco.PlatformHoldNode
                {
                    Instance = nodeInstance + suffix, Held = true, Quiesced = true
                });
            }

            await repository.MarkStoppedAsync(nodeInstance + "Stopped", DateTime.UtcNow);
            await repository.MarkStoppedAsync(nodeInstance + "StoppedAndOld", DateTime.UtcNow.AddHours(-1));

            await dbContext.PlatformHoldNode.Where(w => w.Instance == nodeInstance + "Silent")
                .Set(s => s.ReportedDate, DateTime.UtcNow.AddMinutes(-3)).UpdateAsync();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var nodes = (await service.GetAsync()).Nodes.Where(w => w.Instance.StartsWith(nodeInstance))
                .ToDictionary(d => d.Instance[nodeInstance.Length..]);

            nodes["Live"].Should().Match<PlatformHoldNodeDto>(n => !n.Stopped && !n.NotResponding);
            nodes["Stopped"].Should().Match<PlatformHoldNodeDto>(n => n.Stopped && !n.NotResponding);
            nodes["Silent"].Should().Match<PlatformHoldNodeDto>(n => !n.Stopped && n.NotResponding);
            nodes["StoppedAndOld"].Should().Match<PlatformHoldNodeDto>(n => n.Stopped && !n.NotResponding);
        }

        [Fact]
        public async Task HoldingAndReleasingBumpTheVersionAndWriteAHistoryRowEachAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var start = (await service.GetAsync()).Version;

            var held = await service.SetAsync(Request(true, "  Moving Postgres  ", start));

            held.Held.Should().BeTrue();
            held.Reason.Should().Be("Moving Postgres");
            held.Version.Should().Be(start + 1);
            held.UpdatedUser.Should().Be(fx.Seed.LandlordUser);

            var released = await service.SetAsync(Request(false, null, start + 1));

            released.Held.Should().BeFalse();
            released.Version.Should().Be(start + 2);

            var history = await service.ListHistoryAsync();

            history.Take(2).Select(h => (h.Version, h.Held, h.Reason)).Should()
                .Equal((start + 2, false, null!), (start + 1, true, "Moving Postgres"));
            history.Take(2).Should().OnlyContain(h => h.CreatedUser == fx.Seed.LandlordUser);
        }

        [Fact]
        public async Task AStaleVersionIsAConflictAndChangesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var start = (await service.GetAsync()).Version;

            await service.SetAsync(Request(true, "first", start));

            await ((Func<Task>)(() => service.SetAsync(Request(false, null, start))))
                .Should().ThrowAsync<ConflictException>();

            var row = await service.GetAsync();
            row.Held.Should().BeTrue();
            row.Reason.Should().Be("first");
            row.Version.Should().Be(start + 1);

            (await service.ListHistoryAsync()).Should().ContainSingle(h => h.Version == start + 1);
        }

        [Fact]
        public async Task AReasonIsRequiredWhenHoldingAndTooLongAReasonIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            foreach (var bad in new[]
                     {
                         Request(true, null), Request(true, ""), Request(true, "   "),
                         Request(true, new string('x', 501)), Request(false, new string('x', 501))
                     })
            {
                await ((Func<Task>)(() => service.SetAsync(bad))).Should().ThrowAsync<DtoValidationException>();
            }

            var state = await service.GetAsync();
            state.Held.Should().BeFalse();

            await service.SetAsync(Request(false, null));
            await service.SetAsync(Request(true, new string('x', 500)));
        }
    }
}