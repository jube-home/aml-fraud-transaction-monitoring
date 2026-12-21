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
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Repository.Case;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Features.Cases
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseUpdateEventMatrixTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<(Jube.Dto.Repository.Case.CaseDto Case, CaseService Service, Guid WorkflowGuid, Guid
                StatusGuid)>
            OpenCaseAsync(Data.Context.DbContext dbContext)
        {
            var user = fx.Seed.UserWithPermission;
            var (workflowGuid, statusGuid, modelId) = await harness.CreateWorkflowWithRoleAsync(dbContext, user);
            var created = await harness.CreateCaseAsync(dbContext, user, workflowGuid, statusGuid, modelId);
            var service = await harness.BuildServiceAsync(dbContext, user);

            return (created, service, workflowGuid, statusGuid);
        }

        [Fact]
        public async Task ClosingAnOpenCaseStoresTheCloserTheTrimmedNoteAndOneTypeFiveEventAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var (created, service, _, _) = await OpenCaseAsync(dbContext);
            var start = DateTime.UtcNow.AddSeconds(-2);

            await service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.ClosedStatusId = 3;
                d.ClosedReasonId = 0;
                d.ClosedReasonNote = "  done  ";
            }));

            var end = DateTime.UtcNow.AddSeconds(2);
            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.ClosedStatusId.Should().Be(3);
            row.ClosedUser.Should().Be(user);
            row.ClosedDate.Should().NotBeNull();
            row.ClosedDate!.Value.Should().BeOnOrAfter(start).And.BeOnOrBefore(end);
            row.ClosedReasonId.Should().BeNull();
            row.ClosedReasonNote.Should().Be("done");

            var events = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id && w.CaseEventTypeId == 5)
                .ToListAsync();
            var closeEvent = events.Should().ContainSingle().Which;
            closeEvent.CaseKey.Should().Be(created.CaseKey);
            closeEvent.CaseKeyValue.Should().Be(created.CaseKeyValue);
            closeEvent.CreatedUser.Should().Be(user);
        }

        [Theory]
        [InlineData(0, 2, 12)]
        [InlineData(0, 1, 13)]
        [InlineData(1, 2, 12)]
        [InlineData(2, 1, 13)]
        [InlineData(3, 2, 12)]
        [InlineData(3, 1, 13)]
        public async Task MovingBetweenTheSuspendedStatesWritesTheSuspendEventAndNeverTheCloseEventAsync(
            byte from, byte to, int expectedEventType)
        {
            await using var dbContext = fx.GetDbContext();
            var (created, service, _, _) = await OpenCaseAsync(dbContext);
            await dbContext.Case.Where(w => w.Id == created.Id).Set(s => s.ClosedStatusId, from).UpdateAsync();

            await service.UpdateAsync(CaseHarness.Change(created, d => d.ClosedStatusId = to));

            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.ClosedStatusId.Should().Be(to);
            row.ClosedReasonId.Should().BeNull();
            row.ClosedReasonNote.Should().BeNull();
            var types = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id)
                .Select(s => s.CaseEventTypeId).ToListAsync();
            types.Should().Equal(expectedEventType);
        }

        [Fact]
        public async Task ReopeningAClosedCaseClearsTheReasonWritesNoEventAndEntersAReopenedTransitionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (created, service, _, _) = await OpenCaseAsync(dbContext);
            await service.UpdateAsync(CaseHarness.Change(created, d => d.ClosedStatusId = 3));
            await dbContext.Case.Where(w => w.Id == created.Id)
                .Set(s => s.ClosedReasonId, (byte)2).Set(s => s.ClosedReasonNote, "x").UpdateAsync();

            var closeEvents = await dbContext.CaseEvent.CountAsync(w => w.CaseId == created.Id);

            await service.UpdateAsync(CaseHarness.Change(created, d => d.ClosedStatusId = 0));

            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.ClosedStatusId.Should().Be(0);
            row.ClosedReasonId.Should().BeNull();
            row.ClosedReasonNote.Should().BeNull();
            (await dbContext.CaseEvent.CountAsync(w => w.CaseId == created.Id)).Should().Be(closeEvents);
            var transitions = await new CaseStatusTransitionRepository(dbContext)
                .GetByCaseIdOrderByEnteredDateAsync(created.Id);
            transitions.Last().EnterReasonId.Should().Be((byte)CaseTransitionEnterReason.Reopened);
        }

        [Fact]
        public async Task TurningTheDiaryOnWritesOneDiaryOnEventAndEachNewDateOneDateEventAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var (created, service, _, _) = await OpenCaseAsync(dbContext);
            var first = new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);
            var second = new DateTimeOffset(2030, 2, 2, 3, 4, 5, TimeSpan.Zero);

            await service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Diary = true;
                d.DiaryDate = first;
            }));

            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.Diary.Should().Be(1);
            row.DiaryUser.Should().Be(user);
            var afterFirst = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id).OrderBy(o => o.Id)
                .ToListAsync();
            afterFirst.Count(c => c.CaseEventTypeId == 7).Should().Be(1);
            var dateEvent = afterFirst.Should().ContainSingle(c => c.CaseEventTypeId == 10).Which;
            dateEvent.After.Should()
                .Be(first.UtcDateTime.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

            await service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Diary = true;
                d.DiaryDate = second;
            }));

            var afterSecond = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id).OrderBy(o => o.Id)
                .ToListAsync();
            afterSecond.Count(c => c.CaseEventTypeId == 7).Should().Be(1);
            var secondDate = afterSecond.Where(c => c.CaseEventTypeId == 10).ToList();
            secondDate.Should().HaveCount(2);
            secondDate[1].Before.Should().Be(dateEvent.After);
            secondDate[1].After.Should()
                .Be(second.UtcDateTime.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

            await service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.Diary = true;
                d.DiaryDate = second;
            }));

            (await dbContext.CaseEvent.CountAsync(w => w.CaseId == created.Id)).Should().Be(afterSecond.Count);
        }

        [Fact]
        public async Task MovingToAnotherStatusWritesOneStatusEventCarryingBothGuidsAndNoDispatchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var (created, service, workflowGuid, statusGuid) = await OpenCaseAsync(dbContext);
            var other = await harness.AddStatusAsync(dbContext, workflowGuid, user, 2);

            var updated = await service.UpdateAsync(CaseHarness.Change(created, d => d.CaseWorkflowStatusGuid = other));

            updated.CaseWorkflowStatusGuid.Should().Be(other);
            var events = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id).ToListAsync();
            var moved = events.Should().ContainSingle(c => c.CaseEventTypeId == 9).Which;
            moved.Before.Should().Be(statusGuid.ToString());
            moved.After.Should().Be(other.ToString());
            (await dbContext.GetTable<Data.Poco.CaseWorkflowDispatch>().CountAsync(w => w.CaseId == created.Id))
                .Should().Be(0);
        }

        [Fact]
        public async Task EditingTheRatingOfAClosedCaseIsAcceptedAndLeavesTheCloseRecordAloneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (created, service, _, _) = await OpenCaseAsync(dbContext);
            await service.UpdateAsync(CaseHarness.Change(created, d => d.ClosedStatusId = 3));
            var closed = await dbContext.Case.FirstAsync(w => w.Id == created.Id);

            await service.UpdateAsync(CaseHarness.Change(created, d =>
            {
                d.ClosedStatusId = 3;
                d.Rating = 5;
            }));

            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.Rating.Should().Be(5);
            row.ClosedStatusId.Should().Be(3);
            row.ClosedUser.Should().Be(closed.ClosedUser);
            row.ClosedDate.Should().Be(closed.ClosedDate);
            var events = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id).ToListAsync();
            events.Count(c => c.CaseEventTypeId == 5).Should().Be(1);
            var rating = events.Should().ContainSingle(c => c.CaseEventTypeId == 11).Which;
            rating.After.Should().Be("5");
        }

        [Fact]
        public async Task
            OneUpdateChangingEveryAttributeWritesOneEventOfEachTypeInMastersOrderAndARepeatWritesNoneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var (created, service, workflowGuid, _) = await OpenCaseAsync(dbContext);
            var other = await harness.AddStatusAsync(dbContext, workflowGuid, user, 2);
            var diaryDate = new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);

            await service.UpdateAsync(CaseHarness.Change(created, Everything));

            var events = await dbContext.CaseEvent.Where(w => w.CaseId == created.Id).OrderBy(o => o.Id)
                .ToListAsync();
            events.Select(s => s.CaseEventTypeId).Should().Equal(14, 6, 10, 7, 9, 11);
            events.Should().OnlyContain(c => c.CreatedUser == user);
            events.Single(c => c.CaseEventTypeId == 11).Before.Should().Be(created.Rating.ToString());
            events.Single(c => c.CaseEventTypeId == 11).After.Should().Be("4");

            await service.UpdateAsync(CaseHarness.Change(created, Everything));

            (await dbContext.CaseEvent.CountAsync(w => w.CaseId == created.Id)).Should().Be(events.Count);

            return;

            void Everything(Jube.Dto.Repository.Case.CaseDto d)
            {
                d.Rating = 4;
                d.Diary = true;
                d.DiaryDate = diaryDate;
                d.CaseWorkflowStatusGuid = other;
                d.Locked = true;
                d.LockedUser = user;
            }
        }
    }
}