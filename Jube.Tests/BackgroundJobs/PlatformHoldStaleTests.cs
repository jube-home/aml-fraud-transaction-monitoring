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
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.BackgroundJobs
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldStaleTests : IAsyncLifetime
    {
        private readonly string connectionString = new DatabaseFixture().ConnectionString;
        private int instanceId;

        public async Task InitializeAsync()
        {
            PlatformHoldGate.Reset();

            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            var longAgo = DateTime.UtcNow.AddHours(-2);

            instanceId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModelBacktestInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = 0,
                EntityAnalysisModelId = 0,
                RuleType = "ActivationRule",
                Request = "{}",
                Status = (short)BacktestInstanceStatus.Running,
                CreatedDate = longAgo,
                StartedDate = longAgo,
                HeartbeatDate = longAgo,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        public async Task DisposeAsync()
        {
            PlatformHoldGate.Reset();

            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            await dbContext.EntityAnalysisModelBacktestInstance.Where(w => w.Id == instanceId).DeleteAsync();
        }

        private static async Task WaitUntilAsync(Func<bool> condition, string because)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(10, CancellationToken.None);
            }
        }

        private async Task<short> StatusAsync()
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            return (await dbContext.EntityAnalysisModelBacktestInstance.SingleAsync(w => w.Id == instanceId)).Status;
        }

        private async Task RecoverAsync(TimeSpan stale)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            await EntityAnalysisModelBacktestInstanceRepository.RecoverStaleAsync(dbContext, stale);
        }

        [Fact]
        public void NothingIsStaleWhileTheHoldIsInPlace()
        {
            PlatformHoldGate.Set(true);

            var now = DateTime.UtcNow;

            PlatformHoldStale.InGrace(now, TimeSpan.FromMinutes(5)).Should().BeTrue();
            PlatformHoldStale.Cutoff(now, TimeSpan.FromMinutes(5)).Should().Be(DateTime.UnixEpoch);
            PlatformHoldStale.Window(now, TimeSpan.FromMinutes(5)).Should().BeGreaterThan(TimeSpan.FromDays(365));
        }

        [Fact]
        public void NothingIsStaleForOneFullWindowAfterTheRelease()
        {
            PlatformHoldGate.Set(true);
            PlatformHoldGate.Set(false);

            var now = DateTime.UtcNow;
            var window = TimeSpan.FromHours(1);

            PlatformHoldStale.InGrace(now, window).Should().BeTrue();
            PlatformHoldStale.Cutoff(now, window).Should().Be(DateTime.UnixEpoch);
            PlatformHoldStale.Window(now, window).Should().BeGreaterThan(TimeSpan.FromDays(365));
        }

        [Fact]
        public async Task TheOrdinaryCutoffReturnsOnceTheWindowSinceTheReleaseHasPassedAsync()
        {
            PlatformHoldGate.Set(true);
            PlatformHoldGate.Set(false);

            var window = TimeSpan.FromMilliseconds(50);

            await WaitUntilAsync(() => !PlatformHoldStale.InGrace(DateTime.UtcNow, window),
                "the window since the release to pass");

            var now = DateTime.UtcNow;

            PlatformHoldStale.Cutoff(now, window).Should().Be(now - window);
            PlatformHoldStale.Window(now, window).Should().Be(window);
        }

        [Fact]
        public async Task ARunThatWasParkedIsNotFailedAfterAReleaseUntilTheWindowHasPassedAsync()
        {
            PlatformHoldGate.Set(true);
            PlatformHoldGate.Set(false);

            var stale = TimeSpan.FromSeconds(1);

            await RecoverAsync(stale);

            (await StatusAsync()).Should().Be((short)BacktestInstanceStatus.Running,
                "the heartbeat is two hours old but the release was moments ago");

            await WaitUntilAsync(() => !PlatformHoldStale.InGrace(DateTime.UtcNow, stale),
                "the window since the release to pass");

            await RecoverAsync(stale);

            (await StatusAsync()).Should().Be((short)BacktestInstanceStatus.Failed,
                "a run whose heartbeat never resumed is failed once the window has passed");
        }
    }
}
