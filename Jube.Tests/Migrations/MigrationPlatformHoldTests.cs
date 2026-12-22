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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Migrations.Announcements;
using Jube.Migrations.Announcements.Exceptions;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class MigrationPlatformHoldTests : IAsyncLifetime
    {
        private const string Reason = "ZzTest migration hold";
        private readonly DatabaseFixture fx = new();
        private readonly List<string> announcements = [];
        private readonly string instance = "ZzTestHoldNode" + Guid.NewGuid().ToString("N");
        private PlatformHoldRowLock rowLock = null!;

        public async Task InitializeAsync()
        {
            rowLock = await PlatformHoldRowLock.EnterAsync(fx.ConnectionString);
        }

        public async Task DisposeAsync()
        {
            await using (var db = fx.GetDbContext())
            {
                await db.PlatformHoldNode.Where(w => w.Instance == instance).DeleteAsync();
            }

            await rowLock.DisposeAsync();
        }

        private MigrationPlatformHold Hold(TimeSpan? drainWait = null)
        {
            return new MigrationPlatformHold(fx.ConnectionString, TestLog.NoOp, announcements.Add,
                drainWait ?? TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(50));
        }

        private async Task<PlatformHold> ReadAsync()
        {
            await using var db = fx.GetDbContext();

            return await new PlatformHoldRepository(db).GetAsync();
        }

        private async Task SetAsync(bool held, string reason)
        {
            await using var db = fx.GetDbContext();
            var repository = new PlatformHoldRepository(db);

            await repository.SetAsync(held, reason, (await repository.GetAsync()).Version, "ZzTestUser");
        }

        [Fact]
        public async Task AGoodRunEngagesTheHoldAndReleasesItAsync()
        {
            var left = true;
            PlatformHold during = null!;

            Hold().Run(Reason, () => left, () =>
            {
                during = ReadAsync().GetAwaiter().GetResult();
                left = false;
            });

            during.Held.Should().BeTrue();
            during.Reason.Should().Be(Reason);
            (await ReadAsync()).Held.Should().BeFalse();
            announcements.Should().Contain(message => message.Contains("older build must already be stopped"));
        }

        [Fact]
        public async Task NothingToMoveLeavesTheHoldAloneAsync()
        {
            var version = (await ReadAsync()).Version;

            Hold().Run(Reason, () => false, () => throw new InvalidOperationException("Not expected."));

            (await ReadAsync()).Version.Should().Be(version);
        }

        [Fact]
        public async Task AHoldEngagedBySomeoneElseIsUsedAndNeverReleasedAsync()
        {
            await SetAsync(true, "ZzTest operator");
            var left = true;

            Hold().Run(Reason, () => left, () => left = false);

            left.Should().BeFalse();
            var hold = await ReadAsync();
            hold.Held.Should().BeTrue();
            hold.Reason.Should().Be("ZzTest operator");
        }

        [Fact]
        public async Task AFailureOrAFailedVerificationLeavesItHeldAndARerunReleasesAsync()
        {
            var failing = () => Hold().Run(Reason, () => true,
                () => throw new InvalidOperationException("The move failed."));

            failing.Should().Throw<InvalidOperationException>();
            (await ReadAsync()).Held.Should().BeTrue();

            var unverified = () => Hold().Run(Reason, () => true, () => { });

            unverified.Should().Throw<MigrationPlatformHoldException>().WithMessage("Verification failed*");
            (await ReadAsync()).Held.Should().BeTrue();

            Hold().Run(Reason, () => false, () => { });

            (await ReadAsync()).Held.Should().BeFalse();
        }

        [Fact]
        public async Task AFailureSaysNotToReleaseTheHoldUntilTheMigrationHasCompletedAsync()
        {
            var failing = () => Hold().Run(Reason, () => true,
                () => throw new InvalidOperationException("The move failed."));

            failing.Should().Throw<InvalidOperationException>();
            (await ReadAsync()).Held.Should().BeTrue();
            announcements.Should().Contain(message =>
                message.Contains("Do not release the hold until the migration has completed"));
            announcements.Should().NotContain(message => message.Contains("or release the hold"));
        }

        [Fact]
        public async Task ADrainThatFinishesEarlyIsNotWaitedOutAsync()
        {
            await using var db = fx.GetDbContext();
            var node = new PlatformHoldNode { Instance = instance, InvokeInFlight = 3 };
            await new PlatformHoldNodeRepository(db).UpsertAsync(node);
            var left = true;

            var running = Task.Run(() => Hold(TimeSpan.FromMinutes(10)).Run(Reason, () => left, () => left = false));

            await Task.Delay(500);
            left.Should().BeTrue();

            node.Held = true;
            node.InvokeInFlight = 0;
            node.Quiesced = true;
            node.AppliedVersion = 0;
            await new PlatformHoldNodeRepository(db).UpsertAsync(node);

            await Task.Delay(500);
            left.Should().BeTrue("a report from before the hold does not count as drained");

            node.AppliedVersion = (await ReadAsync()).Version;
            await new PlatformHoldNodeRepository(db).UpsertAsync(node);

            await running.WaitAsync(TimeSpan.FromSeconds(30));
            left.Should().BeFalse();
            (await ReadAsync()).Held.Should().BeFalse();
            announcements.Should().Contain(message =>
                message.StartsWith("waiting on drain", StringComparison.Ordinal) &&
                message.Contains(instance));
            announcements.Should()
                .NotContain(message => message.StartsWith("still not drained", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ANodeThatNeverDrainsIsReportedAndTheMigrationCarriesOnAsync()
        {
            await using var db = fx.GetDbContext();
            var node = new PlatformHoldNode
            {
                Instance = instance, Held = true, InvokeInFlight = 1, JobsRunning = 2, RequestsInFlight = 4
            };
            await new PlatformHoldNodeRepository(db).UpsertAsync(node);
            var left = true;

            var version = (await ReadAsync()).Version + 1;

            Hold(TimeSpan.FromMilliseconds(300)).Run(Reason, () => left, () => left = false);

            left.Should().BeFalse();
            (await ReadAsync()).Held.Should().BeFalse();
            announcements.Should().Contain(message =>
                message.StartsWith("still not drained", StringComparison.Ordinal) &&
                message.Contains(
                    $"{instance} (held True, applied version 0 of {version}, invocations 1, jobs 2, requests 4)"));
        }
    }
}