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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Engine.CaseServiceLevel;
using Jube.Test.CaseRisk;
using Jube.Test.CaseRisk.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Audit.Features.Cases
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseServiceLevelSweepRecoveryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseRiskSeeder seeder = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.UserNotification.Where(w => w.CaseId != null && seeder.CaseIds.Contains(w.CaseId.Value))
                .DeleteAsync();
            await dbContext.CaseServiceLevelBreach.Where(w => seeder.CaseIds.Contains(w.CaseId)).DeleteAsync();
            await dbContext.GetTable<CaseStatusTransition>().Where(w => seeder.CaseIds.Contains(w.CaseId))
                .DeleteAsync();
            await seeder.CleanAsync(dbContext);
        }

        private async Task<int> BreachingCaseAsync(DbContext dbContext, CaseRiskSeeded workflow, string holder)
        {
            var caseId = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral);

            await dbContext.Case.Where(w => w.Id == caseId)
                .Set(s => s.CreatedDate, DateTime.UtcNow.AddMinutes(-120))
                .Set(s => s.LockedUser, holder)
                .Set(s => s.Locked, (byte)1)
                .UpdateAsync();

            return caseId;
        }

        private static string Dedupe(int caseId)
        {
            return $"case-sla:{caseId}:{CaseServiceLevelBreachRepository.Resolution}";
        }

        [Fact]
        public async Task ADeathWhileRecordingTheBreachWritesNothingAndTheRerunRecordsAndNotifiesOnceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var holder = fx.Seed.UserWithPermission;
            var workflow = await seeder.SeedWorkflowAsync(dbContext);
            await dbContext.CaseWorkflow.Where(w => w.Guid == workflow.WorkflowGuid)
                .Set(s => s.ResolutionTargetMinutes, 60).UpdateAsync();
            var caseId = await BreachingCaseAsync(dbContext, workflow, holder);
            var function = $"zztest_fail_breach_{caseId}";
            await dbContext.ExecuteAsync(
                $"create function {function}() returns trigger language plpgsql as $$ begin " +
                $"if new.\"CaseId\" = {caseId} then raise exception 'simulated death'; end if; return new; end $$");
            await dbContext.ExecuteAsync(
                $"create trigger {function} before insert on \"CaseServiceLevelBreach\" " +
                $"for each row execute function {function}()");

            try
            {
                // ReSharper disable once AccessToDisposedClosure
                Func<Task> dies = () => CaseServiceLevelSweep.RunAsync(dbContext, 1000, CancellationToken.None);
                await dies.Should().ThrowAsync<Exception>();
            }
            finally
            {
                await dbContext.ExecuteAsync($"drop trigger {function} on \"CaseServiceLevelBreach\"");
                await dbContext.ExecuteAsync($"drop function {function}()");
            }

            (await dbContext.UserNotification.CountAsync(w => w.CaseId == caseId)).Should().Be(0);
            (await dbContext.CaseServiceLevelBreach.AnyAsync(w => w.CaseId == caseId)).Should().BeFalse();

            await CaseServiceLevelSweep.RunAsync(dbContext, 1000, CancellationToken.None);

            (await dbContext.CaseServiceLevelBreach.CountAsync(w => w.CaseId == caseId)).Should().Be(1);
            (await dbContext.UserNotification.CountAsync(w => w.CaseId == caseId && w.DedupeKey == Dedupe(caseId)))
                .Should().Be(1);
        }

        [Fact]
        public async Task ADeathWhileNotifyingTheHolderStillNotifiesOnTheRerunAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var holder = fx.Seed.UserWithPermission;
            var workflow = await seeder.SeedWorkflowAsync(dbContext);
            await dbContext.CaseWorkflow.Where(w => w.Guid == workflow.WorkflowGuid)
                .Set(s => s.ResolutionTargetMinutes, 60).UpdateAsync();
            var caseId = await BreachingCaseAsync(dbContext, workflow, holder);
            var function = $"zztest_fail_notify_{caseId}";
            await dbContext.ExecuteAsync(
                $"create function {function}() returns trigger language plpgsql as $$ begin " +
                $"if new.\"CaseId\" = {caseId} then raise exception 'simulated death'; end if; return new; end $$");
            await dbContext.ExecuteAsync(
                $"create trigger {function} before insert on \"UserNotification\" " +
                $"for each row execute function {function}()");

            try
            {
                // ReSharper disable once AccessToDisposedClosure
                Func<Task> dies = () => CaseServiceLevelSweep.RunAsync(dbContext, 1000, CancellationToken.None);
                await dies.Should().ThrowAsync<Exception>();
            }
            finally
            {
                await dbContext.ExecuteAsync($"drop trigger {function} on \"UserNotification\"");
                await dbContext.ExecuteAsync($"drop function {function}()");
            }

            await CaseServiceLevelSweep.RunAsync(dbContext, 1000, CancellationToken.None);

            (await dbContext.UserNotification.CountAsync(w => w.CaseId == caseId && w.DedupeKey == Dedupe(caseId)))
                .Should().Be(1);
        }

        [Fact]
        public async Task
            TwoConcurrentSweepsRecordEachBreachOnceAndNotifyEachRecipientOnceAndALaterSweepWritesNothingAsync()
        {
            await using var setup = fx.GetDbContext();
            var holder = fx.Seed.UserWithPermission;
            var workflow = await seeder.SeedWorkflowAsync(setup);
            await setup.CaseWorkflow.Where(w => w.Guid == workflow.WorkflowGuid)
                .Set(s => s.ResolutionTargetMinutes, 60).UpdateAsync();
            var cases = new[]
            {
                await BreachingCaseAsync(setup, workflow, holder), await BreachingCaseAsync(setup, workflow, holder),
                await BreachingCaseAsync(setup, workflow, holder)
            };
            await using var contextA = fx.GetDbContext();
            await using var contextB = fx.GetDbContext();
            var gate = new TaskCompletionSource();

            // ReSharper disable once AccessToDisposedClosure
            var taskA = Task.Run(() => SweepAsync(contextA));
            // ReSharper disable once AccessToDisposedClosure
            var taskB = Task.Run(() => SweepAsync(contextB));
            gate.SetResult();
            var recorded = await Task.WhenAll(taskA, taskB);

            recorded.Sum().Should().BeGreaterThanOrEqualTo(3);
            var breaches = await setup.CaseServiceLevelBreach.Where(w => cases.Contains(w.CaseId)).ToListAsync();
            breaches.Should().HaveCount(3);
            breaches.Select(s => s.CaseId).Should().BeEquivalentTo(cases);
            var notifications = await setup.UserNotification
                .Where(w => w.CaseId != null && cases.Contains(w.CaseId.Value)).ToListAsync();
            notifications.GroupBy(g => (g.CaseId, g.RecipientUser)).Should().OnlyContain(g => g.Count() == 1);
            notifications.Select(s => s.CaseId).Distinct().Should().HaveCount(3);

            await CaseServiceLevelSweep.RunAsync(setup, 1000, CancellationToken.None);

            (await setup.CaseServiceLevelBreach.CountAsync(w => cases.Contains(w.CaseId))).Should().Be(3);
            (await setup.UserNotification.CountAsync(w => w.CaseId != null && cases.Contains(w.CaseId.Value)))
                .Should().Be(notifications.Count);

            return;

            async Task<int> SweepAsync(DbContext context)
            {
#pragma warning disable VSTHRD003
                await gate.Task;
#pragma warning restore VSTHRD003

                return await CaseServiceLevelSweep.RunAsync(context, 1000, CancellationToken.None);
            }
        }
    }
}