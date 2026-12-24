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
using Jube.Service.Exceptions.Repository.Case;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Features.Cases
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseUpdateLockTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<(Jube.Dto.Repository.Case.CaseDto Case, Guid WorkflowGuid, Guid StatusGuid)>
            SharedCaseAsync(Data.Context.DbContext dbContext, string analystA, string analystB)
        {
            var (workflowGuid, statusGuid, modelId) = await harness.CreateWorkflowWithRoleAsync(dbContext, analystA);
            await harness.GrantWorkflowAsync(dbContext, workflowGuid, analystB);
            await harness.GrantStatusAsync(dbContext, statusGuid, analystB);
            var created = await harness.CreateCaseAsync(dbContext, analystA, workflowGuid, statusGuid, modelId);

            return (created, workflowGuid, statusGuid);
        }

        [Fact]
        public async Task AnotherAnalystCannotEditACaseHeldByAnAnalystAndNothingIsWrittenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var analystA = fx.Seed.UserWithPermission;
            var analystB = fx.Seed.UserWithPermissionNoApproval;
            var (created, _, _) = await SharedCaseAsync(dbContext, analystA, analystB);
            await dbContext.Case.Where(w => w.Id == created.Id).Set(s => s.Locked, (byte)1)
                .Set(s => s.LockedUser, analystA).Set(s => s.LockedDate, DateTime.UtcNow).UpdateAsync();
            var before = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            var eventsBefore = await dbContext.CaseEvent.CountAsync(w => w.CaseId == created.Id);
            var serviceB = await harness.BuildServiceAsync(dbContext, analystB);

            var act = () => serviceB.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Rating = 4;
                d.Locked = true;
                d.LockedUser = analystA;
            }));

            await act.Should().ThrowAsync<ConflictException>();
            var after = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            after.Rating.Should().Be(before.Rating);
            after.Locked.Should().Be(1);
            after.LockedUser.Should().Be(analystA);
            after.LockedDate.Should().Be(before.LockedDate);
            (await dbContext.CaseEvent.CountAsync(w => w.CaseId == created.Id)).Should().Be(eventsBefore);
        }

        [Fact]
        public async Task AnAnalystCanReleaseTheirLockAndThenAnotherAnalystClaimsItWithTheLockEventsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var analystA = fx.Seed.UserWithPermission;
            var analystB = fx.Seed.UserWithPermissionNoApproval;
            var (created, _, _) = await SharedCaseAsync(dbContext, analystA, analystB);
            var serviceA = await harness.BuildServiceAsync(dbContext, analystA);
            var serviceB = await harness.BuildServiceAsync(dbContext, analystB);
            await serviceA.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Locked = true;
                d.LockedUser = analystA;
            }));

            await serviceA.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Locked = false;
                d.LockedUser = analystA;
            }));

            var released = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            released.Locked.Should().Be(0);
            released.LockedDate.Should().BeNull();

            await serviceB.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Locked = true;
                d.LockedUser = analystB;
            }));

            var claimed = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            claimed.Locked.Should().Be(1);
            claimed.LockedUser.Should().Be(analystB);
            claimed.LockedDate.Should().NotBeNull();
            var events = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id).OrderBy(o => o.Id)
                .ToListAsync();
            var claimEvents = events.Where(w => w.CreatedUser == analystB).ToList();
            claimEvents.Should().ContainSingle(c => c.CaseEventTypeId == 6);
            var handOver = claimEvents.Should().ContainSingle(c => c.CaseEventTypeId == 14).Which;
            handOver.Before.Should().Be(analystA);
            handOver.After.Should().Be(analystB);
        }

        [Fact]
        public async Task TwoAnalystsClaimingTheSameFreeCaseTogetherLeaveExactlyOneWinnerAsync()
        {
            var analystA = fx.Seed.UserWithPermission;
            var analystB = fx.Seed.UserWithPermissionNoApproval;

            for (var round = 0; round < 20; round++)
            {
                await using var setup = fx.GetDbContext();
                var (created, _, _) = await SharedCaseAsync(setup, analystA, analystB);
                await using var contextA = fx.GetDbContext();
                await using var contextB = fx.GetDbContext();
                var serviceA = await harness.BuildServiceAsync(contextA, analystA);
                var serviceB = await harness.BuildServiceAsync(contextB, analystB);
                var gate = new TaskCompletionSource();

                async Task<Exception?> ClaimAsync(Jube.Service.Repository.Case.CaseService service, string user)
                {
#pragma warning disable VSTHRD003
                    await gate.Task;
#pragma warning restore VSTHRD003

                    try
                    {
                        await service.UpdateAsync(CaseHarness.Change(created, d =>
                        {
                            d.Locked = true;
                            d.LockedUser = user;
                        }));

                        return null;
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        return ex;
                    }
                }

                var taskA = Task.Run(() => ClaimAsync(serviceA, analystA));
                var taskB = Task.Run(() => ClaimAsync(serviceB, analystB));
                gate.SetResult();
                var outcomes = await Task.WhenAll(taskA, taskB);

                outcomes.Count(c => c == null).Should().Be(1);
                outcomes.Single(c => c != null).Should().BeOfType<ConflictException>();
                var row = await setup.Case.FirstAsync(w => w.Id == created.Id);
                row.Locked.Should().Be(1);
                row.LockedUser.Should().Be(outcomes[0] == null ? analystA : analystB);
                (await setup.CaseEvent.CountAsync(w => w.CaseId == created.Id && w.CaseEventTypeId == 6))
                    .Should().Be(1);
            }
        }

        [Fact]
        public async Task HandingTheLockToAUserWhoDoesNotExistIsRefusedAndTheLockStaysWithTheHolderAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var analystA = fx.Seed.UserWithPermission;
            var (workflowGuid, statusGuid, modelId) = await harness.CreateWorkflowWithRoleAsync(dbContext, analystA);
            var created = await harness.CreateCaseAsync(dbContext, analystA, workflowGuid, statusGuid, modelId);
            var service = await harness.BuildServiceAsync(dbContext, analystA);
            await service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Locked = true;
                d.LockedUser = analystA;
            }));

            var act = () => service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Locked = true;
                d.LockedUser = "ZzTestNoSuchUser";
            }));

            var refused = await act.Should().ThrowAsync<DtoValidationException>();
            refused.Which.Result.Errors.Should().Contain(e => e.ErrorCode == "LockedUserInTenant");
            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.Locked.Should().Be(1);
            row.LockedUser.Should().Be(analystA);
        }
    }
}