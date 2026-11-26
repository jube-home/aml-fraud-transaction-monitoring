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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessTaskCaseLockReleaseTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private ProcessTaskCaseLockRelease Release()
        {
            return new ProcessTaskCaseLockRelease(
                TestDynamicEnvironment.Create(new Dictionary<string, string> { ["ConnectionString"] = Fixture.ConnectionString }),
                TestLog.NoOp, localizers, new NullServiceChangeBus());
        }

        private async Task LockAsync(GovernedDecisionWorld world, string? user)
        {
            await using var dbContext = Fixture.GetDbContext();

            await dbContext.Case.Where(w => w.Id == world.CaseId).Set(s => s.Locked, (byte?)(user is null ? 0 : 1))
                .Set(s => s.LockedUser, user).UpdateAsync();
        }

        [Fact]
        public async Task ALockTheUserHoldsIsReleasedWhenNoDecisionIsPendingAsync()
        {
            var world = await SeedAsync();
            await LockAsync(world, world.Requester);

            await Release().ReleaseAsync(world.Requester, world.CaseId);

            var read = await ReadCaseAsync(world);
            read.Locked.Should().NotBe((byte)1);
            read.LockedUser.Should().BeNull();
        }

        [Fact]
        public async Task ALockSomeoneElseHoldsIsLeftAloneAsync()
        {
            var world = await SeedAsync();
            await LockAsync(world, world.Approver);

            await Release().ReleaseAsync(world.Requester, world.CaseId);

            var read = await ReadCaseAsync(world);
            read.Locked.Should().Be((byte)1);
            read.LockedUser.Should().Be(world.Approver);
        }

        [Fact]
        public async Task ACaseThatIsNotLockedOrDoesNotExistIsLeftAloneWithoutErrorAsync()
        {
            var world = await SeedAsync();
            await LockAsync(world, null);

            await Release().ReleaseAsync(world.Requester, world.CaseId);
            await Release().ReleaseAsync(world.Requester, int.MaxValue);

            (await ReadCaseAsync(world)).LockedUser.Should().BeNull();
        }

        [Fact]
        public async Task ALockIsKeptWhileADecisionOnTheCaseIsStillPendingAsync()
        {
            var world = await SeedAsync();
            await RequestCloseAsync(world);
            await LockAsync(world, world.Requester);

            await Release().ReleaseAsync(world.Requester, world.CaseId);

            var read = await ReadCaseAsync(world);
            read.Locked.Should().Be((byte)1);
            read.LockedUser.Should().Be(world.Requester);
        }
    }
}
