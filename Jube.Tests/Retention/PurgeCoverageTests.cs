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
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.BackgroundJobs;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB.Data;
using Xunit;
using Jube.Data.Helpers.Models;

namespace Jube.Test.Retention
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PurgeCoverageTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly BackgroundJobRegistry registry = new();

        private const string TenYears = "3650";
        private static readonly DateTime old = new(1990, 3, 3, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime future = new(2099, 3, 3, 12, 0, 0, DateTimeKind.Utc);
        private readonly string marker = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";
        private readonly List<Func<DbContext, Task>> cleanups = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var cleanup in cleanups.AsEnumerable().Reverse())
            {
                await cleanup(dbContext);
            }
        }

        private Task RunPurgeAsync(Dictionary<string, string> settings)
        {
            var values = new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["InfrastructureHealthMetricsPurgeIntervalType"] = "d",
                ["InfrastructureHealthMetricsPurgeIntervalValue"] = TenYears,
                ["InfrastructureHealthMetricsPurgeDeleteLimit"] = "2"
            };

            foreach (var setting in InfrastructureHealthMetricsPurgeStarter.RetentionSettings
                         .Where(w => w != "OperationalLogRetentionDays"))
            {
                values[setting] = "0";
            }

            foreach (var (key, value) in settings)
            {
                values[key] = value;
            }

            var context = new Jube.Engine.BackgroundTasks.Context.Context
            {
                Services =
                {
                    Log = new TestLog(false),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider(), null, registry),
                    DynamicEnvironment = ModelEngineHost.CreateEnvironment(values)
                }
            };

            var starter = new InfrastructureHealthMetricsPurgeStarter(context);
            var purge = typeof(InfrastructureHealthMetricsPurgeStarter)
                .GetMethod("PurgeAllAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            return (Task)purge.Invoke(starter, [CancellationToken.None])!;
        }

        private static Task<int> ExecAsync(DbContext dbContext, string sql, params DataParameter[] parameters)
        {
            return dbContext.ExecuteAsync(sql, parameters);
        }

        private static async Task<long> CountAsync(DbContext dbContext, string sql, params DataParameter[] parameters)
        {
            return (await dbContext.QueryToListAsync<long>(sql, parameters)).Single();
        }

        private static string JobName(string table)
        {
            return $"Purge:{table}";
        }

        private long Drain(string table)
        {
            return registry.Find(JobName(table))?.Sample().Items ?? 0;
        }

        private long RunsSince(string table)
        {
            return registry.Find(JobName(table))?.Sample().Runs ?? 0;
        }

        private void Reset(params string[] tables)
        {
            foreach (var table in tables)
            {
                registry.Find(JobName(table))?.Sample();
            }
        }

        [Fact]
        public void TheFamilyStatementDeletesEveryChildBeforeTheParentInOneStatementAndTakesOnlyAChunkAtATime()
        {
            var sql = ChunkedPurge.FamilyChunkSql("Parent", "p.\"CreatedDate\" < @cutoff",
                [new PurgeChild("ChildA", "ParentId"), new PurgeChild("ChildB", "OtherParentId")], 7);

            sql.Should()
                .StartWith(
                    "WITH doomed AS (SELECT p.\"Id\" AS id FROM \"Parent\" p WHERE p.\"CreatedDate\" < @cutoff ORDER BY p.\"Id\" LIMIT 7)");
            sql.Should().Contain("c0 AS (DELETE FROM \"ChildA\" WHERE \"ParentId\" IN (SELECT id FROM doomed))");
            sql.Should().Contain("c1 AS (DELETE FROM \"ChildB\" WHERE \"OtherParentId\" IN (SELECT id FROM doomed))");
            sql.Should().EndWith("DELETE FROM \"Parent\" WHERE \"Id\" IN (SELECT id FROM doomed) RETURNING 1");
            sql.IndexOf("c0 AS", StringComparison.Ordinal).Should()
                .BeLessThan(sql.LastIndexOf("DELETE FROM \"Parent\"", StringComparison.Ordinal));
        }

        [Fact]
        public async Task AFamilyPurgeRemovesOldParentsWithTheirChildrenInChunksAndKeepsRecentOnesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var counter = Guid.NewGuid();

            cleanups.Add(async db =>
            {
                await ExecAsync(db,
                    "DELETE FROM \"CacheTtlCounterEntryRemovalBatchEntry\" WHERE \"CacheTtlCounterEntryRemovalBatchId\" IN (SELECT \"Id\" FROM \"CacheTtlCounterEntryRemovalBatch\" WHERE \"EntityAnalysisModelTtlCounterGuid\" = @g)",
                    new DataParameter("g", counter));
                await ExecAsync(db,
                    "DELETE FROM \"CacheTtlCounterEntryRemovalBatchResponseTime\" WHERE \"CacheTtlCounterEntryRemovalBatchId\" IN (SELECT \"Id\" FROM \"CacheTtlCounterEntryRemovalBatch\" WHERE \"EntityAnalysisModelTtlCounterGuid\" = @g)",
                    new DataParameter("g", counter));
                await ExecAsync(db,
                    "DELETE FROM \"CacheTtlCounterEntryRemovalBatch\" WHERE \"EntityAnalysisModelTtlCounterGuid\" = @g",
                    new DataParameter("g", counter));
            });

            var recentId = 0L;

            foreach (var created in new[] { old, old, old, old, old, future })
            {
                var id = (await dbContext.QueryToListAsync<long>(
                    "INSERT INTO \"CacheTtlCounterEntryRemovalBatch\" (\"EntityAnalysisModelTtlCounterGuid\", \"CreatedDate\", \"ExpiredHashSetCount\") VALUES (@g, @c, 1) RETURNING \"Id\"",
                    new DataParameter("g", counter), new DataParameter("c", created))).Single();

                await ExecAsync(dbContext,
                    "INSERT INTO \"CacheTtlCounterEntryRemovalBatchEntry\" (\"CacheTtlCounterEntryRemovalBatchId\") VALUES (@i), (@i)",
                    new DataParameter("i", id));
                await ExecAsync(dbContext,
                    "INSERT INTO \"CacheTtlCounterEntryRemovalBatchResponseTime\" (\"CacheTtlCounterEntryRemovalBatchId\") VALUES (@i)",
                    new DataParameter("i", id));

                if (created == future)
                {
                    recentId = id;
                }
            }

            Reset("CacheTtlCounterEntryRemovalBatch");

            await RunPurgeAsync([]);

            (await dbContext.QueryToListAsync<long>(
                    "SELECT \"Id\" FROM \"CacheTtlCounterEntryRemovalBatch\" WHERE \"EntityAnalysisModelTtlCounterGuid\" = @g",
                    new DataParameter("g", counter)))
                .Should().Equal(recentId);
            (await CountAsync(dbContext,
                    "SELECT count(*) FROM \"CacheTtlCounterEntryRemovalBatchEntry\" WHERE \"CacheTtlCounterEntryRemovalBatchId\" = @i",
                    new DataParameter("i", recentId)))
                .Should().Be(2);
            (await CountAsync(dbContext,
                    "SELECT count(*) FROM \"CacheTtlCounterEntryRemovalBatchResponseTime\" WHERE \"CacheTtlCounterEntryRemovalBatchId\" = @i",
                    new DataParameter("i", recentId)))
                .Should().Be(1);
            Drain("CacheTtlCounterEntryRemovalBatch").Should().BeGreaterThanOrEqualTo(5,
                "the Purge job records the parent rows deleted as its items");
        }

        [Fact]
        public async Task
            OperationalLogsAndFinishedQueueHistoryAreRemovedWhenOldAndKeptWhenRecentAndTheJobRecordsTheRowsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant =
                (await dbContext.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();

            cleanups.Add(async db =>
            {
                await ExecAsync(db, "DELETE FROM \"DynamicSqlQueryLog\" WHERE \"Sql\" = @m",
                    new DataParameter("m", marker));
                await ExecAsync(db,
                    "DELETE FROM \"EntityAnalysisModelSynchronisationError\" WHERE \"ErrorMessage\" = @m",
                    new DataParameter("m", marker));
                await ExecAsync(db, "DELETE FROM \"ProcessOutbox\" WHERE \"BusinessKey\" = @m",
                    new DataParameter("m", marker));
            });

            foreach (var created in new[] { old, future })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"DynamicSqlQueryLog\" (\"Sql\", \"Succeeded\", \"DurationMs\", \"CreatedDate\") VALUES (@m, true, 1, @c)",
                    new DataParameter("m", marker), new DataParameter("c", created));
                await ExecAsync(dbContext,
                    "INSERT INTO \"EntityAnalysisModelSynchronisationError\" (\"SynchronisationStepId\", \"ErrorMessage\", \"CreatedDate\") VALUES (1, @m, @c)",
                    new DataParameter("m", marker), new DataParameter("c", created));
            }

            foreach (var (status, created) in new (short, DateTime)[]
                         { (3, old), (4, old), (1, old), (2, old), (3, future) })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"ProcessOutbox\" (\"TenantRegistryId\", \"EventKindId\", \"BusinessKey\", \"CorrelationId\", \"CreatedDate\", \"StatusId\", \"Attempts\", \"NextAttemptDate\") VALUES (@t, 1, @m, @g, @c, @s, 0, @c)",
                    new DataParameter("t", tenant), new DataParameter("m", marker),
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("c", created),
                    new DataParameter("s", status));
            }

            Reset("DynamicSqlQueryLog", "EntityAnalysisModelSynchronisationError", "ProcessOutbox");

            await RunPurgeAsync(new Dictionary<string, string> { ["OperationalLogRetentionDays"] = TenYears });

            (await CountAsync(dbContext,
                "SELECT count(*) FROM \"DynamicSqlQueryLog\" WHERE \"Sql\" = @m AND \"CreatedDate\" = @c",
                new DataParameter("m", marker), new DataParameter("c", old))).Should().Be(0);
            (await CountAsync(dbContext,
                "SELECT count(*) FROM \"DynamicSqlQueryLog\" WHERE \"Sql\" = @m AND \"CreatedDate\" = @c",
                new DataParameter("m", marker), new DataParameter("c", future))).Should().Be(1);
            (await CountAsync(dbContext,
                "SELECT count(*) FROM \"EntityAnalysisModelSynchronisationError\" WHERE \"ErrorMessage\" = @m",
                new DataParameter("m", marker))).Should().Be(1);

            (await dbContext.QueryToListAsync<short>(
                    "SELECT \"StatusId\" FROM \"ProcessOutbox\" WHERE \"BusinessKey\" = @m ORDER BY \"StatusId\", \"CreatedDate\"",
                    new DataParameter("m", marker)))
                .Should().Equal([1, 2, 3, 4],
                    "only the finished (Done) row that is old goes; dead, pending and processing rows are never purged, and a recent Done row stays");
            Drain("DynamicSqlQueryLog").Should().BeGreaterThanOrEqualTo(1);
            Drain("ProcessOutbox").Should().BeGreaterThanOrEqualTo(1);
        }

        [Fact]
        public async Task OperationalLogRetentionOfZeroTurnsTheLogGroupOffAndItsRowsStayAsync()
        {
            await using var dbContext = fx.GetDbContext();

            cleanups.Add(db => ExecAsync(db, "DELETE FROM \"DynamicSqlQueryLog\" WHERE \"Sql\" = @m",
                new DataParameter("m", marker)));

            await ExecAsync(dbContext,
                "INSERT INTO \"DynamicSqlQueryLog\" (\"Sql\", \"Succeeded\", \"DurationMs\", \"CreatedDate\") VALUES (@m, true, 1, @c)",
                new DataParameter("m", marker), new DataParameter("c", old));

            Reset("DynamicSqlQueryLog");

            await RunPurgeAsync(new Dictionary<string, string> { ["OperationalLogRetentionDays"] = "0" });

            (await CountAsync(dbContext, "SELECT count(*) FROM \"DynamicSqlQueryLog\" WHERE \"Sql\" = @m",
                new DataParameter("m", marker))).Should().Be(1);
            RunsSince("DynamicSqlQueryLog").Should().Be(0, "no purge job is started for a group that is off");
        }

        [Fact]
        public async Task AuditAndBusinessRecordTablesAreKeptForEverWhenEveryRetentionIsZeroWhateverTheirAgeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await SeedAuditRowsAsync(dbContext);

            Reset(classTwoTables);

            await RunPurgeAsync([]);

            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker))).Should().Be(1);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserNotification\" WHERE \"DedupeKey\" = @m",
                new DataParameter("m", marker))).Should().Be(3);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"ProcessEmission\" WHERE \"BusinessKey\" = @m",
                new DataParameter("m", marker))).Should().Be(1);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"ActivationWatcher\" WHERE \"Key\" = @m",
                new DataParameter("m", marker))).Should().Be(1);

            foreach (var table in classTwoTables)
            {
                RunsSince(table).Should().Be(0, $"{table} has no retention set, so no purge job should even start");
            }
        }

        [Fact]
        public async Task AuditAndBusinessRecordTablesAreRemovedOnceTheirRetentionIsSetAndOnlyWhenOldEnoughAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await SeedAuditRowsAsync(dbContext);

            Reset(classTwoTables);

            await RunPurgeAsync(new Dictionary<string, string>
            {
                ["SecurityEventRetentionDays"] = TenYears,
                ["UserNotificationRetentionDays"] = TenYears,
                ["ProcessRecordRetentionDays"] = TenYears,
                ["ActivationWatcherRetentionDays"] = TenYears
            });

            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker))).Should().Be(0);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker + "future"))).Should().Be(1);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"ProcessEmission\" WHERE \"BusinessKey\" = @m",
                new DataParameter("m", marker))).Should().Be(0);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"ActivationWatcher\" WHERE \"Key\" = @m",
                new DataParameter("m", marker))).Should().Be(0);

            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"RecipientUser\" FROM \"UserNotification\" WHERE \"DedupeKey\" = @m ORDER BY \"RecipientUser\"",
                    new DataParameter("m", marker)))
                .Should().Equal(["open-old", "resolved-future"],
                    "an old notification that is neither resolved nor dismissed is never removed, and a recent resolved one is kept");
            Drain("UserLogin").Should().BeGreaterThanOrEqualTo(1);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("abc")]
        public async Task ARetentionThatIsZeroNegativeOrNotANumberKeepsEverythingAsync(string value)
        {
            await using var dbContext = fx.GetDbContext();
            await SeedAuditRowsAsync(dbContext);

            await RunPurgeAsync(new Dictionary<string, string> { ["SecurityEventRetentionDays"] = value });

            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker))).Should().Be(1);
        }

        [Fact]
        public async Task AnEmptyRetentionIsAbsentAndTakesTheDefaultOfSixYearsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await SeedAuditRowsAsync(dbContext);

            await RunPurgeAsync(new Dictionary<string, string> { ["SecurityEventRetentionDays"] = "" });

            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker))).Should().Be(0,
                "an empty value is the same as an absent one, so the six year default applies and a 1990 row goes");
            (await CountAsync(dbContext, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker + "future"))).Should().Be(1);
        }

        [Fact]
        public async Task AParentChildFamilyOfAnOldRunIsRemovedWithItsCallsAndARunWithALiveChildRunIsLeftAsync()
        {
            await using var dbContext = fx.GetDbContext();

            cleanups.Add(async db =>
            {
                await ExecAsync(db,
                    "DELETE FROM \"AskJoobyToolCall\" WHERE \"AskJoobyRunId\" IN (SELECT \"Id\" FROM \"AskJoobyRun\" WHERE \"CreatedUser\" = @m)",
                    new DataParameter("m", marker));
                await ExecAsync(db,
                    "DELETE FROM \"AskJoobyRun\" WHERE \"ParentAskJoobyRunId\" IS NOT NULL AND \"CreatedUser\" = @m",
                    new DataParameter("m", marker));
                await ExecAsync(db, "DELETE FROM \"AskJoobyRun\" WHERE \"CreatedUser\" = @m",
                    new DataParameter("m", marker));
            });

            var plain = await RunAsync(old, null);
            var parent = await RunAsync(old, null);
            var liveChild = await RunAsync(future, parent);
            var recent = await RunAsync(future, null);

            await RunPurgeAsync(new Dictionary<string, string> { ["AskJoobyRunRetentionDays"] = TenYears });

            (await dbContext.QueryToListAsync<int>(
                    "SELECT \"Id\" FROM \"AskJoobyRun\" WHERE \"CreatedUser\" = @m ORDER BY \"Id\"",
                    new DataParameter("m", marker)))
                .Should().Equal([parent, liveChild, recent],
                    "the old run with no children goes with its tool call, the old parent of a live child run stays so no foreign key is violated, and recent runs stay");
            (await CountAsync(dbContext, "SELECT count(*) FROM \"AskJoobyToolCall\" WHERE \"AskJoobyRunId\" = @i",
                new DataParameter("i", plain))).Should().Be(0);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"AskJoobyToolCall\" WHERE \"AskJoobyRunId\" = @i",
                new DataParameter("i", parent))).Should().Be(1);

            return;

            async Task<int> RunAsync(DateTime created, int? parentId)
            {
                // ReSharper disable once AccessToDisposedClosure
                var id = (await dbContext.QueryToListAsync<int>(
                        "INSERT INTO \"AskJoobyRun\" (\"CreatedUser\", \"CreatedDate\", \"ParentAskJoobyRunId\") VALUES (@m, @c, @p) RETURNING \"Id\"",
                        new DataParameter("m", marker), new DataParameter("c", created),
                        new DataParameter("p", parentId)))
                    .Single();

                // ReSharper disable once AccessToDisposedClosure
                await ExecAsync(dbContext,
                    "INSERT INTO \"AskJoobyToolCall\" (\"AskJoobyRunId\", \"CreatedDate\") VALUES (@i, @c)",
                    new DataParameter("i", id), new DataParameter("c", created));

                return id;
            }
        }

        [Fact]
        public async Task CaseKeyJournalUndoRowsOfAnOldFinishedJobAreRemovedAndTheJobRowAndRecentJobsStayAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = Guid.NewGuid();

            cleanups.Add(async db =>
            {
                await ExecAsync(db,
                    "DELETE FROM \"CaseKeyJournalTagJobRow\" WHERE \"CaseKeyJournalTagJobId\" IN (SELECT \"Id\" FROM \"CaseKeyJournalTagJob\" WHERE \"RequestedUser\" = @m)",
                    new DataParameter("m", marker));
                await ExecAsync(db, "DELETE FROM \"CaseKeyJournalTagJob\" WHERE \"RequestedUser\" = @m",
                    new DataParameter("m", marker));
            });

            var oldJob = await JobAsync(old);
            var recentJob = await JobAsync(future);

            await RunPurgeAsync(new Dictionary<string, string> { ["CaseKeyJournalJobRetentionDays"] = TenYears });

            (await CountAsync(dbContext,
                "SELECT count(*) FROM \"CaseKeyJournalTagJobRow\" WHERE \"CaseKeyJournalTagJobId\" = @i",
                new DataParameter("i", oldJob))).Should().Be(0);
            (await CountAsync(dbContext,
                "SELECT count(*) FROM \"CaseKeyJournalTagJobRow\" WHERE \"CaseKeyJournalTagJobId\" = @i",
                new DataParameter("i", recentJob))).Should().Be(1);
            (await CountAsync(dbContext, "SELECT count(*) FROM \"CaseKeyJournalTagJob\" WHERE \"RequestedUser\" = @m",
                new DataParameter("m", marker))).Should().Be(2);

            return;

            async Task<long> JobAsync(DateTime finished)
            {
                // ReSharper disable once AccessToDisposedClosure
                var id = (await dbContext.QueryToListAsync<long>(
                    "INSERT INTO \"CaseKeyJournalTagJob\" (\"Guid\", \"CaseWorkflowGuid\", \"RequestedUser\", \"KindId\", \"StateId\", \"CaseKey\", \"KeyValue\", \"FromDate\", \"ToDate\", \"ActivationsOnly\", \"ResponseElevation\", \"Total\", \"Processed\", \"Changed\", \"Skipped\", \"Locked\", \"CancelRequested\", \"CreatedDate\", \"FinishedDate\") VALUES (@g, @w, @m, 1, 3, 'k', 'v', @f, @f, 0, 0, 1, 1, 1, 0, 0, 0, @f, @f) RETURNING \"Id\"",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("w", workflow),
                    new DataParameter("m", marker), new DataParameter("f", finished))).Single();

                // ReSharper disable once AccessToDisposedClosure
                await ExecAsync(dbContext,
                    "INSERT INTO \"CaseKeyJournalTagJobRow\" (\"CaseKeyJournalTagJobId\", \"EntityAnalysisModelInstanceEntryGuid\", \"PreviousTagJson\") VALUES (@i, @g, '[]')",
                    new DataParameter("i", id), new DataParameter("g", Guid.NewGuid()));

                return id;
            }
        }

        [Fact]
        public async Task TaskEmailAndTaskCompletionFollowTheProcessPeriodAndAnUnacknowledgedCompletionIsKeptAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant =
                (await dbContext.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();

            cleanups.Add(async db =>
            {
                await ExecAsync(db, "DELETE FROM \"ProcessTaskEmail\" WHERE \"RecipientUser\" LIKE @m",
                    new DataParameter("m", marker + "%"));
                await ExecAsync(db, "DELETE FROM \"ProcessTaskCompletion\" WHERE \"CompletedUser\" LIKE @m",
                    new DataParameter("m", marker + "%"));
            });

            foreach (var (label, created) in new[] { ("old", old), ("future", future) })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"ProcessTaskEmail\" (\"TenantRegistryId\", \"EngineTaskId\", \"RecipientUser\", \"KindId\", \"StatusId\", \"CreatedDate\") VALUES (@t, @e, @u, 1, 1, @c)",
                    new DataParameter("t", tenant), new DataParameter("e", marker + label),
                    new DataParameter("u", marker + label), new DataParameter("c", created));
                await ExecAsync(dbContext,
                    "INSERT INTO \"ProcessTaskCompletion\" (\"TenantRegistryId\", \"EngineTaskId\", \"ProcessInstanceId\", \"CompletedUser\", \"StartedDate\", \"AcknowledgedDate\") VALUES (@t, @e, 'engine', @u, @c, @c)",
                    new DataParameter("t", tenant), new DataParameter("e", marker + label),
                    new DataParameter("u", marker + label), new DataParameter("c", created));
            }

            await ExecAsync(dbContext,
                "INSERT INTO \"ProcessTaskCompletion\" (\"TenantRegistryId\", \"EngineTaskId\", \"ProcessInstanceId\", \"CompletedUser\", \"StartedDate\") VALUES (@t, @e, 'engine', @u, @c)",
                new DataParameter("t", tenant), new DataParameter("e", marker + "open"),
                new DataParameter("u", marker + "open"), new DataParameter("c", old));

            await RunPurgeAsync(new Dictionary<string, string> { ["ProcessRecordRetentionDays"] = TenYears });

            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"RecipientUser\" FROM \"ProcessTaskEmail\" WHERE \"RecipientUser\" LIKE @m",
                    new DataParameter("m", marker + "%")))
                .Should().Equal(marker + "future");
            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"CompletedUser\" FROM \"ProcessTaskCompletion\" WHERE \"CompletedUser\" LIKE @m ORDER BY 1",
                    new DataParameter("m", marker + "%")))
                .Should().Equal(marker + "future", marker + "open");
        }

        [Fact]
        public async Task
            RescreenHitsAndRunsAndDriftObservationsFollowTheOperationalPeriodAndKeepWhatTheNextPassNeedsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant =
                (await dbContext.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();
            const int upTo = 1_900_000_000;

            cleanups.Add(async db =>
            {
                await ExecAsync(db, "DELETE FROM \"SanctionRescreenHit\" WHERE \"ScreenedName\" LIKE @m",
                    new DataParameter("m", marker + "%"));
                await ExecAsync(db, "DELETE FROM \"SanctionRescreenRun\" WHERE \"UpToImportId\" BETWEEN @a AND @b",
                    new DataParameter("a", upTo), new DataParameter("b", upTo + 10));
                await ExecAsync(db, "DELETE FROM \"ModelDriftObservation\" WHERE \"ScoreName\" LIKE @m",
                    new DataParameter("m", marker + "%"));
            });

            var runs = new List<int>();

            foreach (var offset in new[] { 0, 1, 2 })
            {
                runs.Add((await dbContext.QueryToListAsync<int>(
                    "INSERT INTO \"SanctionRescreenRun\" (\"UpToImportId\", \"StartDate\", \"EndDate\") VALUES (@u, @s, @s) RETURNING \"Id\"",
                    new DataParameter("u", upTo + offset), new DataParameter("s", old))).Single());
            }

            foreach (var (label, created) in new[] { ("old", old), ("future", future) })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"SanctionRescreenHit\" (\"RunId\", \"TenantRegistryId\", \"EntityAnalysisModelId\", \"ScreenedName\", \"NameKey\", \"SanctionEntryId\", \"SanctionEntrySourceId\", \"SanctionEntryReference\", \"ListedName\", \"Distance\", \"CreatedDate\") VALUES (@r, @t, 1, @n, @n, 1, 1, 'r', 'l', 0, @c)",
                    new DataParameter("r", runs[0]), new DataParameter("t", tenant),
                    new DataParameter("n", marker + label), new DataParameter("c", created));
            }

            foreach (var (name, observed) in new[]
                     {
                         ("series", old), ("series", old.AddDays(1)), ("recent", old), ("recent", future), ("lone", old)
                     })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"ModelDriftObservation\" (\"TenantRegistryId\", \"EntityAnalysisModelId\", \"SourceId\", \"ScoreName\", \"ObservedDate\", \"BaselineCount\", \"CurrentCount\", \"Psi\", \"StatusId\") VALUES (@t, 1, 1, @n, @o, 1, 1, 0.1, 1)",
                    new DataParameter("t", tenant), new DataParameter("n", marker + name),
                    new DataParameter("o", observed));
            }

            await RunPurgeAsync(new Dictionary<string, string> { ["OperationalLogRetentionDays"] = TenYears });

            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"ScreenedName\" FROM \"SanctionRescreenHit\" WHERE \"ScreenedName\" LIKE @m",
                    new DataParameter("m", marker + "%")))
                .Should().Equal(marker + "future");
            (await dbContext.QueryToListAsync<int>(
                    "SELECT \"UpToImportId\" FROM \"SanctionRescreenRun\" WHERE \"UpToImportId\" BETWEEN @a AND @b ORDER BY 1",
                    new DataParameter("a", upTo), new DataParameter("b", upTo + 10)))
                .Should().Equal([upTo + 2],
                    "the run holding the highest watermark is never purged, whatever its age, since the next pass starts from it");
            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"ScoreName\" || ' ' || to_char(\"ObservedDate\", 'YYYY') FROM \"ModelDriftObservation\" WHERE \"ScoreName\" LIKE @m ORDER BY 1",
                    new DataParameter("m", marker + "%")))
                .Should().Equal([$"{marker}lone 1990", $"{marker}recent 2099", $"{marker}series 1990"],
                    "the newest observation of each score is kept however old, since the next pass compares against it, and every older one goes");
        }

        [Fact]
        public async Task
            GatewayRuleCounterHistoryUploadScanEventsAndCaseSearchExecutionsAreRemovedWhenOldAndKeptWhenRecentAsync()
        {
            await using var dbContext = fx.GetDbContext();

            cleanups.Add(async db =>
            {
                await ExecAsync(db,
                    "DELETE FROM \"EntityAnalysisModelGatewayRuleCounterHistory\" WHERE \"Instance\" LIKE @m",
                    new DataParameter("m", marker + "%"));
                await ExecAsync(db, "DELETE FROM \"UploadScanEvent\" WHERE \"Instance\" LIKE @m",
                    new DataParameter("m", marker + "%"));
                await ExecAsync(db,
                    "DELETE FROM \"SessionCaseSearchCompiledSqlExecution\" WHERE \"CreatedUser\" LIKE @m",
                    new DataParameter("m", marker + "%"));
            });

            foreach (var (label, created) in new[] { ("old", old), ("future", future) })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"EntityAnalysisModelGatewayRuleCounterHistory\" (\"EvaluationCounter\", \"ActivationCounter\", \"CreatedDate\", \"Instance\") VALUES (1, 1, @c, @m)",
                    new DataParameter("c", created), new DataParameter("m", marker + label));
                await ExecAsync(dbContext,
                    "INSERT INTO \"UploadScanEvent\" (\"Guid\", \"CreatedDate\", \"SourceId\", \"OutcomeId\", \"ProviderId\", \"DurationMilliseconds\", \"Instance\") VALUES (@g, @c, 1, 2, 1, 1, @m)",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("c", created),
                    new DataParameter("m", marker + label));
                await ExecAsync(dbContext,
                    "INSERT INTO \"SessionCaseSearchCompiledSqlExecution\" (\"CreatedUser\", \"CreatedDate\", \"ResponseTime\", \"Records\") VALUES (@m, @c, 1, 1)",
                    new DataParameter("m", marker + label), new DataParameter("c", created));
            }

            await RunPurgeAsync(new Dictionary<string, string>
            {
                ["RuleCounterHistoryRetentionDays"] = TenYears, ["SecurityEventRetentionDays"] = TenYears,
                ["OperationalLogRetentionDays"] = TenYears
            });

            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"Instance\" FROM \"EntityAnalysisModelGatewayRuleCounterHistory\" WHERE \"Instance\" LIKE @m",
                    new DataParameter("m", marker + "%")))
                .Should().Equal(marker + "future");
            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"Instance\" FROM \"UploadScanEvent\" WHERE \"Instance\" LIKE @m",
                    new DataParameter("m", marker + "%")))
                .Should().Equal(marker + "future");
            (await dbContext.QueryToListAsync<string>(
                    "SELECT \"CreatedUser\" FROM \"SessionCaseSearchCompiledSqlExecution\" WHERE \"CreatedUser\" LIKE @m",
                    new DataParameter("m", marker + "%")))
                .Should().Equal(marker + "future");
        }

        [Fact]
        public async Task EveryPurgeDateIndexAndTheForeignKeyIndexesTheMigrationsAddExistAndAreValidAsync()
        {
            await using var dbContext = fx.GetDbContext();

            (string Table, string Column)[] expected =
            [
                ("CachePayloadRemovalBatch", "CreatedDate"), ("CachePayloadLatestRemovalBatch", "CreatedDate"),
                ("CacheTtlCounterEntryRemovalBatch", "CreatedDate"),
                ("HashCacheAssemblyInstanceJournal", "CreatedDate"),
                ("LocalCacheInstanceKey", "CreatedDate"), ("LocalCacheInstanceLru", "CreatedDate"),
                ("VisualisationRegistryDatasourceExecutionLog", "CreatedDate"),
                ("EntityAnalysisModelSampleExecutionLog", "CreatedDate"),
                ("EntityAnalysisModelSynchronisationError", "CreatedDate"), ("ProcessOutbox", "CreatedDate"),
                ("ProcessEmission", "CreatedDate"), ("ProcessDecisionLog", "CreatedDate"), ("CaseEvent", "CreatedDate"),
                ("ProcessInstance", "EndedDate"), ("ProcessStepLedger", "FinishedDate"),
                ("ProcessTaskEmail", "CreatedDate"),
                ("ProcessTaskCompletion", "AcknowledgedDate"), ("SanctionRescreenRun", "StartDate"),
                ("SanctionRescreenHit", "CreatedDate"), ("ModelDriftObservation", "ObservedDate"),
                ("CaseStatusTransition", "ExitedDate"), ("CaseChecklistEvent", "CreatedDate"),
                ("CaseServiceLevelBreach", "BreachedDate"), ("UserInTenantSwitchLog", "SwitchedDate"),
                ("UserNotification", "CreatedDate"), ("AskJoobyRun", "CreatedDate"), ("AskJoobyRouting", "CreatedDate"),
                ("AskJoobyAgentGuardRejection", "CreatedDate"), ("AskJoobyMessage", "CreatedDate"),
                ("EntityAnalysisModelActivationRuleCounterHistory", "CreatedDate"),
                ("EntityAnalysisModelGatewayRuleCounterHistory", "CreatedDate"),
                ("SessionCaseSearchCompiledSqlExecution", "CreatedDate"), ("UploadScanEvent", "CreatedDate"),
                ("Case", "ClosedDate"),
                ("CaseNote", "AskJoobyConversationId"), ("CaseAgentRun", "AskJoobyConversationId"),
                ("EntityAnalysisModelEngineSnapshot", "CreatedDate"), ("CaseKeyJournalTagJob", "FinishedDate"),
                ("GraphEdge", "FromNodeId"), ("GraphEdge", "ToNodeId"), ("ProcessInstance", "DefinitionVersionId"),
                ("ArchiveKeyVersion", "ArchiveKeyId"), ("ArchiveTagVersion", "ArchiveTagId"),
                ("ArchiveVersion", "EntityAnalysisModelId"), ("CaseFile", "CaseId"),
                ("AskJoobyTurnCommand", "AskJoobyRunId"),
                ("ExhaustiveSearchInstanceTrialInstanceVariable", "ExhaustiveSearchInstanceTrialInstanceId"),
                ("ExhaustiveSearchInstanceVariableMultiCollinearity", "TestExhaustiveSearchInstanceVariableId"),
                ("ExhaustiveSearchInstanceVariable", "ExhaustiveSearchInstanceId"), ("EntityAnalysisModel", "ImportId"),
                ("RoleRegistryPermission", "ImportId"), ("VisualisationRegistryDatasource", "ImportId")
            ];

            var missing = new List<string>();

            foreach (var (table, column) in expected)
            {
                var found = await CountAsync(dbContext,
                    "SELECT count(*) FROM pg_index i JOIN pg_attribute a ON a.attrelid = i.indrelid AND a.attnum = i.indkey[0] WHERE i.indrelid = ('\"' || @t || '\"')::regclass AND a.attname = @c AND i.indisvalid",
                    new DataParameter("t", table), new DataParameter("c", column));

                if (found == 0)
                {
                    missing.Add($"{table}.{column}");
                }
            }

            missing.Should().BeEmpty("each of these columns must lead a valid index");

            var unindexed = await dbContext.QueryToListAsync<string>(
                "SELECT c.conrelid::regclass::text || '.' || a.attname FROM pg_constraint c JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = c.conkey[1] WHERE c.contype = 'f' AND c.connamespace = current_schema()::regnamespace AND array_length(c.conkey, 1) = 1 AND (c.conrelid::regclass::text IN ('\"GraphEdge\"', '\"ProcessInstance\"', '\"ArchiveKeyVersion\"', '\"ArchiveTagVersion\"', '\"ArchiveVersion\"', '\"CaseFile\"', '\"AskJoobyTurnCommand\"') OR c.conrelid::regclass::text LIKE '\"ExhaustiveSearch%' OR c.confrelid::regclass::text = '\"Import\"') AND NOT EXISTS (SELECT 1 FROM pg_index i WHERE i.indrelid = c.conrelid AND i.indisvalid AND i.indpred IS NULL AND i.indkey[0] = c.conkey[1])");

            unindexed.Should()
                .BeEmpty(
                    "every foreign key the migration set out to index, including every ImportId and ExhaustiveSearch column, must lead a valid, non partial index");
        }

        private static readonly string[] classTwoTables =
            ["UserLogin", "UserNotification", "ProcessEmission", "ActivationWatcher"];

        private async Task SeedAuditRowsAsync(DbContext dbContext)
        {
            var tenant =
                (await dbContext.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();

            cleanups.Add(async db =>
            {
                await ExecAsync(db, "DELETE FROM \"UserLogin\" WHERE \"CreatedUser\" LIKE @m",
                    new DataParameter("m", marker + "%"));
                await ExecAsync(db, "DELETE FROM \"UserNotification\" WHERE \"DedupeKey\" = @m",
                    new DataParameter("m", marker));
                await ExecAsync(db, "DELETE FROM \"ProcessEmission\" WHERE \"BusinessKey\" = @m",
                    new DataParameter("m", marker));
                await ExecAsync(db, "DELETE FROM \"ActivationWatcher\" WHERE \"Key\" = @m",
                    new DataParameter("m", marker));
            });

            await ExecAsync(dbContext,
                "INSERT INTO \"UserLogin\" (\"CreatedUser\", \"CreatedDate\") VALUES (@m, @o), (@f, @fu)",
                new DataParameter("m", marker), new DataParameter("o", old), new DataParameter("f", marker + "future"),
                new DataParameter("fu", future));

            await ExecAsync(dbContext,
                "INSERT INTO \"ProcessEmission\" (\"EventKindId\", \"StatusId\", \"BusinessKey\", \"EventJson\", \"CreatedDate\") VALUES (1, 1, @m, '{}'::jsonb, @o)",
                new DataParameter("m", marker), new DataParameter("o", old));

            await ExecAsync(dbContext,
                "INSERT INTO \"ActivationWatcher\" (\"Key\", \"KeyValue\", \"ActivationRuleSummary\", \"ResponseElevationContent\", \"BackColor\", \"ForeColor\", \"CreatedDate\") VALUES (@m, 'v', 's', 'c', 'b', 'f', @o)",
                new DataParameter("m", marker), new DataParameter("o", old));

            foreach (var (user, created, resolved) in new[]
                     {
                         ("resolved-old", old, true), ("open-old", old, false), ("resolved-future", future, true)
                     })
            {
                await ExecAsync(dbContext,
                    "INSERT INTO \"UserNotification\" (\"Guid\", \"TenantRegistryId\", \"RecipientUser\", \"KindId\", \"PriorityId\", \"DedupeKey\", \"CreatedDate\", \"ResolvedDate\") VALUES (@g, @t, @u, 1, 1, @m, @c, @r)",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant),
                    new DataParameter("u", user),
                    new DataParameter("m", marker), new DataParameter("c", created),
                    new DataParameter("r", resolved ? created : null, LinqToDB.DataType.DateTime2));
            }
        }
    }
}