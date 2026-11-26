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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ForbiddenException = Jube.Service.Exceptions.Query.CaseSupervision.ForbiddenException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessTaskCaseLockTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const int CaseSupervisionPermission = 18;

        private readonly DatabaseFixture fixture = fx;

        private Func<int, string?, Task> LockFor(string user)
        {
            return ProcessTaskCaseLock.Create(Track(fixture.GetDbContext()), user, TestLog.NoOp, localizers,
                new NullServiceChangeBus(),
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ConnectionString"] = fixture.ConnectionString
                }), jsonSerializationHelper, CancellationToken.None);
        }

        private async Task<string> SupervisorAsync(GovernedDecisionWorld world)
        {
            var supervisor = await SeedUserAsync(world.Tenant, null, 1, CaseSupervisionPermission);

            await using var dbContext = fixture.GetDbContext();

            await dbContext.InsertAsync(new CaseWorkflowRole
            {
                Guid = Guid.NewGuid(), CaseWorkflowGuid = world.WorkflowGuid, RoleRegistryGuid = supervisor.RoleGuid,
                Deleted = 0, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new CaseWorkflowStatusRole
            {
                Guid = Guid.NewGuid(), CaseWorkflowStatusGuid = world.StatusGuid, RoleRegistryGuid = supervisor.RoleGuid,
                Deleted = 0, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            return supervisor.User;
        }

        [Fact]
        public async Task ReassigningToAnotherPersonLocksTheUnlockedCaseToThemAndNotToTheSupervisorAsync()
        {
            var world = await SeedAsync(false);
            var supervisor = await SupervisorAsync(world);

            await LockFor(supervisor)(world.CaseId, world.Approver);

            var read = await ReadCaseAsync(world);

            read.Locked.Should().Be(1);
            read.LockedUser.Should().Be(world.Approver);
        }

        [Fact]
        public async Task ReassigningTakesTheCaseFromThePreviousAssigneeAsync()
        {
            var world = await SeedAsync(false);
            var supervisor = await SupervisorAsync(world);

            await LockFor(world.Requester)(world.CaseId, world.Requester);
            (await ReadCaseAsync(world)).LockedUser.Should().Be(world.Requester);

            await LockFor(supervisor)(world.CaseId, world.Approver);

            (await ReadCaseAsync(world)).LockedUser.Should().Be(world.Approver);
        }

        [Fact]
        public async Task AReassignerWithoutCaseSupervisionIsRefusedAndTheCaseIsNotLockedToThemAsync()
        {
            var world = await SeedAsync(false);

            var refused = await Record.ExceptionAsync(() => LockFor(world.Administrator)(world.CaseId, world.Approver));

            refused.Should().BeOfType<ForbiddenException>();
            (await ReadCaseAsync(world)).Locked.Should().Be(0);
        }

        [Fact]
        public async Task ClaimingLocksToTheClaimantAndReleasingUnlocksAsync()
        {
            var world = await SeedAsync(false);
            var claim = LockFor(world.Requester);

            await claim(world.CaseId, world.Requester);
            var claimed = await ReadCaseAsync(world);

            claimed.Locked.Should().Be(1);
            claimed.LockedUser.Should().Be(world.Requester);

            await claim(world.CaseId, null);

            (await ReadCaseAsync(world)).Locked.Should().Be(0);
        }
    }
}
