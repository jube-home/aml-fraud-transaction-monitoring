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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessMap;
using Jube.Service.Repository.ProcessSearch;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessReadServiceBoundaryTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task ANullOrBlankUserNameIsNotAuthenticatedForTheMapAndTheSearchAsync(string? userName)
        {
            var log = new TestLog();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => ProcessMapService.CreateAsync(
                Track(Fixture.GetApplicationDbContext()), userName, log, localizers, new NullServiceChangeBus()));
            await Assert.ThrowsAsync<NotAuthenticatedException>(() => ProcessSearchService.CreateAsync(
                Track(Fixture.GetApplicationDbContext()), userName, log, localizers, new NullServiceChangeBus()));

            log.Entries.Should().Contain(e => e.Level == "WARN");
            log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task AnUnknownUserAndAUserWithNoTenantAreNotAuthenticatedForTheMapAndTheSearchAsync()
        {
            foreach (var user in new[] { Fixture.Seed.UnknownUser, Fixture.Seed.UserNoTenant })
            {
                await Assert.ThrowsAsync<NotAuthenticatedException>(() => ProcessMapService.CreateAsync(
                    Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp, localizers,
                    new NullServiceChangeBus()));
                await Assert.ThrowsAsync<NotAuthenticatedException>(() => ProcessSearchService.CreateAsync(
                    Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp, localizers,
                    new NullServiceChangeBus()));
            }
        }

        [Fact]
        public async Task APreCancelledTokenStopsTheMapAndTheSearchWithOperationCancelledAsync()
        {
            var world = await SeedAsync();
            var map = await ProcessMapService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Administrator,
                TestLog.NoOp, localizers, new NullServiceChangeBus());
            var search = await ProcessSearchService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator, TestLog.NoOp, localizers, new NullServiceChangeBus());
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => map.GetAsync(null, cancellation.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => search.StatisticsAsync(cancellation.Token));
        }

        [Fact]
        public async Task EachReadWritesExactlyOneAuditLineAndPublishesNoChangeEventAsync()
        {
            var world = await SeedAsync();
            var auditLog = new TestLog();
            var bus = new RecordingServiceChangeBus();
            var map = await ProcessMapService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Administrator,
                TestLog.NoOp, localizers, bus, auditLog);
            var search = await ProcessSearchService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator, TestLog.NoOp, localizers, bus, auditLog);

            await map.GetAsync();
            auditLog.Entries.Should().ContainSingle().Which.Message.Should().Contain("area=ProcessMap")
                .And.Contain("op=Get");

            await search.StatisticsAsync();
            auditLog.Entries.Should().HaveCount(2);
            auditLog.Entries[1].Message.Should().Contain("area=ProcessSearch").And.Contain("op=Statistics");
            bus.Events.Should().BeEmpty();
        }
    }
}