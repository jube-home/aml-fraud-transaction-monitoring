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
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Reporting;
using ResilientConnection = Jube.ResilientNpgsqlConnection.ResilientNpgsqlConnection;
using ResilientCommand = Jube.ResilientNpgsqlConnection.ResilientNpgsqlCommand;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.Graph.Jobs;
using Jube.BackgroundJobs;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ConnectionLeak;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Npgsql;
using Xunit;

namespace Jube.Test.ConnectionLeak
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HeldConnectionTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task TheProcessWorkerPollLoopOnlyStopsWhenTheHostIsStoppingNotOnAnyOtherCancellationAsync()
        {
            var calls = 0;
            using var host = new CancellationTokenSource();

            DbContext Factory()
            {
                calls++;

                if (calls == 1)
                {
                    throw new OperationCanceledException("a timeout inside a step, which is not the host stopping");
                }

                // ReSharper disable once AccessToDisposedClosure
                _ = host.CancelAsync();

                // ReSharper disable once AccessToDisposedClosure
                throw new OperationCanceledException(host.Token);
            }

            var log = new TestLog(false);
            var worker = new ProcessStepWorker(Factory, null!, null!, null!, [], new ProcessWorkerOptions(), log);
            var service =
                new ProcessWorkerJobs(null!, log, null!, null!, [], null!, null!, new BackgroundJobRegistry());
            var job = new BackgroundJobRegistry().Register("ZzTestPoll" + Guid.NewGuid().ToString("N"));

            var poll = typeof(ProcessWorkerJobs)
                .GetMethod("PollAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            // ReSharper disable once MethodSupportsCancellation
            var polling = ((Task)poll.Invoke(service, [worker, job, host.Token])!).WaitAsync(TimeSpan.FromSeconds(60));

#pragma warning disable VSTHRD003
            await FluentActions.Awaiting(() => polling).Should()
#pragma warning restore VSTHRD003
                .ThrowAsync<OperationCanceledException>("the loop ends with the host stopping");

            calls.Should().Be(2,
                "the first cancellation was not the host stopping, so the loop logged it and polled again; only the second, with the host token cancelled, ended it");
            log.Entries.Should().Contain(e =>
                string.Equals(e.Level, "Warn", StringComparison.OrdinalIgnoreCase) &&
                e.Message.Contains("a poll failed"));
        }

        [Fact]
        public async Task TheGuardScopeClosesTheConnectionWhenTheRollbackThatEndsTheGuardTransactionFailsAsync()
        {
            await using var guarded = new ResilientConnection(fx.ConnectionString, new TestLog(false), 0);
            await guarded.OpenAsync(CancellationToken.None);

            await using (var begin = new ResilientCommand(guarded, "BEGIN READ ONLY"))
            {
                await begin.ExecuteNonQueryAsync();
            }

            var pid = guarded.UnderlyingConnection.ProcessID;

            await using (var admin = new NpgsqlConnection(fx.ConnectionString))
            {
                await admin.OpenAsync();
                await using var kill = new NpgsqlCommand("select pg_terminate_backend(@p)", admin);
                kill.Parameters.AddWithValue("p", pid);
                await kill.ExecuteScalarAsync();
            }

            await new GuardScope(guarded, "test", "select 1", CancellationToken.None).DisposeAsync();

            guarded.State.Should().Be(ConnectionState.Closed,
                "the ROLLBACK could not run on the killed connection, so the scope closes it rather than leave it to be reused inside the guard transaction");
        }

        [Fact]
        public async Task TheGuardScopeLeavesTheConnectionOpenWhenTheRollbackSucceedsAsync()
        {
            await using var guarded = new ResilientConnection(fx.ConnectionString, new TestLog(false), 0);
            await guarded.OpenAsync(CancellationToken.None);

            await using (var begin = new ResilientCommand(guarded, "BEGIN READ ONLY"))
            {
                await begin.ExecuteNonQueryAsync();
            }

            await new GuardScope(guarded, "test", "select 1", CancellationToken.None).DisposeAsync();

            guarded.State.Should().Be(ConnectionState.Open);
        }

        [Fact]
        public async Task
            TheNarrativeAdvisoryLockIsReleasedOnDisposeEvenWhenTheCallersTokenHasAlreadyBeenCancelledAsync()
        {
            var key = $"{DatabaseFixture.Prefix}HeldConnection|{Guid.NewGuid():N}";
            using var caller = new CancellationTokenSource();

            var held = await CaseNarrativeAdvisoryLock.TryAcquireAsync(fx.ConnectionString, key, caller.Token);
            held.Should().NotBeNull();

            (await AnotherSessionCanTakeAsync(key)).Should().BeFalse("the session lock is held");

            await caller.CancelAsync();
            await held!.DisposeAsync();

            (await AnotherSessionCanTakeAsync(key)).Should().BeTrue(
                "the unlock does not use the caller's token, so a cancelled caller still releases the lock");
        }

        [Fact]
        public async Task
            TheGraphJobUnlockWorksWithTheNoneTokenAfterTheCallersTokenIsCancelledWhereACancelledTokenWouldNotAsync()
        {
            const string cycle = $"{DatabaseFixture.Prefix}HeldConnection";
            const int tenant = 987654;
            var key = $"Graph:{cycle}:{tenant}";

            await using var dbContext = fx.GetDbContext();
            using var caller = new CancellationTokenSource();

            (await GraphAlgorithmSupport.TryLockAsync(dbContext, cycle, tenant, caller.Token)).Should().BeTrue();
            (await AnotherSessionCanTakeAsync(key)).Should().BeFalse();

            await caller.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var cancelled = async () => await GraphAlgorithmSupport.UnlockAsync(dbContext, cycle, tenant, caller.Token);
            await cancelled.Should().ThrowAsync<OperationCanceledException>(
                "this is why the jobs must not pass their own token to the unlock in a finally block");
            (await AnotherSessionCanTakeAsync(key)).Should().BeFalse("the cancelled unlock never ran");

            await GraphAlgorithmSupport.UnlockAsync(dbContext, cycle, tenant, CancellationToken.None);

            (await AnotherSessionCanTakeAsync(key)).Should().BeTrue();
        }

        [Fact]
        public void EveryGraphJobUnlocksWithTheNoneTokenAndNeverWithItsOwnToken()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            var jobs = Path.Combine(directory.Required().FullName, "Jube.Service", "Query", "Graph", "Jobs");
            var calls = new List<string>();

            foreach (var path in Directory.EnumerateFiles(jobs, "*.cs")
                         .Where(p => !p.EndsWith("GraphAlgorithmSupport.cs")))
            {
                calls.AddRange(File.ReadAllLines(path).Where(l => l.Contains("GraphAlgorithmSupport.UnlockAsync("))
                    .Select(l => $"{Path.GetFileName(path)}: {l.Trim()}"));
            }

            calls.Should().HaveCountGreaterThanOrEqualTo(3);
            calls.Should().OnlyContain(c => c.Contains("CancellationToken.None"));
        }

        [Fact]
        public async Task AContextThatHasBeenClosedReturnsItsConnectionToThePoolAndReopensForTheNextQueryAsync()
        {
            var isolated = PoolHeadroom.CreateIsolatedConnectionString(fx.ConnectionString, 1);

            try
            {
                await using var context = DataConnectionDbContext.GetResilientDbContextDataConnection(isolated,
                    new TestLog(false));

                (await context.ExecuteAsync<int>("select 1")).Should().Be(1);

                await context.CloseAsync();

                await using (var other = new NpgsqlConnection(isolated))
                {
                    await other.OpenAsync();
                }

                (await context.ExecuteAsync<int>("select 2")).Should().Be(2,
                    "the single pooled connection was free for another user while the context was closed, and the context reopened it on demand");
            }
            finally
            {
                PoolHeadroom.ClearPool(isolated);
            }
        }

        private async Task<bool> AnotherSessionCanTakeAsync(string key)
        {
            await using var other = new NpgsqlConnection(fx.ConnectionString);
            await other.OpenAsync();

            await using var take = new NpgsqlCommand("select pg_try_advisory_lock(hashtext(@key))", other);
            take.Parameters.AddWithValue("key", key);

            var taken = await take.ExecuteScalarAsync() is true;

            if (!taken)
            {
                return false;
            }

            await using var release = new NpgsqlCommand("select pg_advisory_unlock(hashtext(@key))", other);
            release.Parameters.AddWithValue("key", key);
            await release.ExecuteScalarAsync();

            return true;
        }
    }
}