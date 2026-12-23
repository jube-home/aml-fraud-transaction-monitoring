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
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Query.CreateGraphEdgeEventPartitionQuery;
using Jube.Service.Query.Graph.Jobs;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Query.Graph
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class GraphJobsTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task TheRetentionJobCreatesTheMonthlyPartitionsAheadAndNeverDropsCurrentOnesAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                   ?? fx.ConnectionString;
            var job = new GraphRetentionJob(connectionString, null, TestLog.NoOp, 365);

            await job.RunOnceAsync();
            var second = await job.RunOnceAsync();
            second.PartitionsCreated.Should().Be(0);
            second.PartitionsDropped.Should().Be(0);

            await using var dbContext = fx.GetDbContext();
            var partitions = await dbContext.QueryToListAsync<string>(
                "select c.relname from pg_inherits i join pg_class c on c.oid = i.inhrelid join pg_class p on p.oid = i.inhparent where p.relname = 'GraphEdgeEvent'");
            var month = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

            for (var ahead = 0; ahead <= GraphRetentionJob.MonthsAhead; ahead++)
            {
                partitions.Should().Contain(GraphRetentionJob.PartitionName(month.AddMonths(ahead)));
            }

            partitions.Should().Contain("GraphEdgeEventDefault");
        }

        [Fact]
        public async Task ThePartitionBoundsAreWrittenInTheInvariantCultureWhateverTheCultureOfTheHostAsync()
        {
            const string name = "GraphEdgeEvent_209901";
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync($"drop table if exists \"{name}\"");
            var previous = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");

                var created = await new CreateGraphEdgeEventPartitionQuery(dbContext)
                    .ExecuteAsync(name, new DateTime(2099, 1, 1), new DateTime(2099, 2, 1));

                created.Should().BeTrue();

                var bound = (await dbContext.QueryToListAsync<string>(
                    "select pg_get_expr(relpartbound, oid) from pg_class where relname = '" + name + "'")).Single();

                bound.Should().Contain("2099-01-01").And.Contain("2099-02-01");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                await dbContext.ExecuteAsync($"drop table if exists \"{name}\"");
            }
        }

        [Fact]
        public async Task APartitionThatCannotBeCreatedDoesNotStopTheLaterMonthsAndIsReportedAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                   ?? fx.ConnectionString;
            var job = new GraphRetentionJob(connectionString, null, TestLog.NoOp, 365);
            await job.RunOnceAsync();

            await using var dbContext = fx.GetDbContext();
            var month = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(1);
            var blocked = GraphRetentionJob.PartitionName(month);
            var entry = Guid.NewGuid();

            try
            {
                await dbContext.ExecuteAsync($"drop table if exists \"{blocked}\"");
                await dbContext.ExecuteAsync(
                    "insert into \"GraphEdgeEvent\" (\"TenantRegistryId\", \"GraphEdgeId\", \"ArchiveId\", " +
                    "\"EntityAnalysisModelInstanceEntryGuid\", \"Retracted\", \"OccurredDate\") " +
                    $"values (0, 0, 0, '{entry}', 0, '{month:yyyy-MM-dd} 12:00:00')");

                var result = await job.RunOnceAsync();

                result.Failure.Should().NotBeNull("the partition the default partition blocks is reported");

                var partitions = await dbContext.QueryToListAsync<string>(
                    "select c.relname from pg_inherits i join pg_class c on c.oid = i.inhrelid join pg_class p on p.oid = i.inhparent where p.relname = 'GraphEdgeEvent'");

                for (var ahead = 2; ahead <= GraphRetentionJob.MonthsAhead; ahead++)
                {
                    partitions.Should().Contain(GraphRetentionJob.PartitionName(month.AddMonths(ahead - 1)),
                        "a month that cannot be created must not stop the months after it");
                }
            }
            finally
            {
                await dbContext.ExecuteAsync(
                    $"delete from \"GraphEdgeEvent\" where \"EntityAnalysisModelInstanceEntryGuid\" = '{entry}'");
                await job.RunOnceAsync();
            }
        }

        [Fact]
        public Task ATenantWhoseCycleFailsDoesNotStopTheTenantsAfterItAndIsReportedAsync()
        {
            return EveryTenantIsAttemptedWhenEachFailsAsync("communities",
                async log => (await new GraphCommunityJob(fx.ConnectionString, log, 1.0, -1).RunOnceAsync()).Failure);
        }

        [Fact]
        public Task ADistanceCycleThatFailsStillAttemptsEveryTenantAndReportsTheFailureAsync()
        {
            return EveryTenantIsAttemptedWhenEachFailsAsync("distances",
                async log => (await new GraphDistanceJob(fx.ConnectionString, log, 4, -1).RunOnceAsync()).Failure);
        }

        [Fact]
        public Task APatternCycleThatFailsStillAttemptsEveryTenantAndReportsTheFailureAsync()
        {
            return EveryTenantIsAttemptedWhenEachFailsAsync("patterns",
                async log => (await new GraphPatternJob(fx.ConnectionString, log, 30, -1, 1.0).RunOnceAsync()).Failure);
        }

        [Fact]
        public Task AHubCycleThatFailsStillAttemptsEveryTenantAndReportsTheFailureAsync()
        {
            return EveryTenantIsAttemptedWhenEachFailsAsync("hubs",
                async log => (await new GraphHubJob(fx.ConnectionString, log, 2.0, 1).RunOnceAsync()).Failure,
                true);
        }

        [Fact]
        public Task TheHubCycleWaitsForTheWriterLockOfItsTenantBeforeItWritesAsync()
        {
            return TheCycleWaitsForTheWriterLockOfItsTenantAsync((dbContext, tenant) =>
                new GraphHubJob(fx.ConnectionString, TestLog.NoOp, 2.0, 1).RunTenantAsync(dbContext, tenant));
        }

        [Fact]
        public Task TheDistanceCycleWaitsForTheWriterLockOfItsTenantBeforeItWritesAsync()
        {
            return TheCycleWaitsForTheWriterLockOfItsTenantAsync((dbContext, tenant) =>
                new GraphDistanceJob(fx.ConnectionString, TestLog.NoOp, 4, 1000).RunTenantAsync(dbContext, tenant));
        }

        [Fact]
        public Task TheCommunityCycleWaitsForTheWriterLockOfItsTenantBeforeItWritesAsync()
        {
            return TheCycleWaitsForTheWriterLockOfItsTenantAsync((dbContext, tenant) =>
                new GraphCommunityJob(fx.ConnectionString, TestLog.NoOp, 1.0, 1000).RunTenantAsync(dbContext, tenant));
        }

        private async Task TheCycleWaitsForTheWriterLockOfItsTenantAsync(Func<DbContext, int, Task> run)
        {
            var tenant = Random.Shared.Next(800000, 900000);
            await using var holder = fx.GetDbContext();
            await holder.BeginTransactionAsync();
            await holder.ExecuteAsync($"select pg_advisory_xact_lock(7304022, {tenant})");

            await using var dbContext = fx.GetDbContext();
            var cycle = run(dbContext, tenant);

            (await TransientStep.HoldsAsync(() => cycle.IsCompleted, TimeSpan.FromMilliseconds(750))).Should()
                .BeFalse("the cycle writes the nodes of the tenant only under the lock the build holds");

            await holder.CommitTransactionAsync();
            await cycle.WaitAsync(TimeSpan.FromSeconds(60));
        }

        private async Task EveryTenantIsAttemptedWhenEachFailsAsync(string cycle,
            Func<TestLog, Task<Exception?>> run, bool withEdges = false)
        {
            var seed = new GraphJobsSeed(fx);
            var log = new TestLog();
            await using var dbContext = fx.GetDbContext();
            Data.Poco.GraphRegistry? other = null;

            try
            {
                await seed.SetupAsync(dbContext);
                other = await new Jube.Data.Repository.GraphRegistryRepository(dbContext, fx.Seed.UserTenantB)
                    .InsertAsync(new Data.Poco.GraphRegistry
                    {
                        Name = $"{DatabaseFixture.Prefix}GraphRegistryOther{Guid.NewGuid():N}"[..40], Active = 1,
                        Locked = 0, Deleted = 0, ContextKindId = 1, DefaultHops = 2, DefaultWindowDays = 30,
                        RenderCap = 150, HubPolicyId = 1
                    });

                var otherTenant = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserTenantB)
                    .Select(s => s.TenantRegistryId).FirstAsync();

                if (withEdges)
                {
                    await InsertOneEdgeAsync(dbContext, seed, seed.TenantRegistryId, seed.PaysDefinition);
                    await InsertOneEdgeAsync(dbContext, seed, otherTenant, Guid.NewGuid());
                }

                var failure = await run(log);

                failure.Should().NotBeNull();
                log.Entries.Should().Contain(e => e.Level == "ERROR"
                                                  && e.Message.Contains(
                                                      $"{cycle} of tenant {seed.TenantRegistryId} failed"));
                log.Entries.Should().Contain(e => e.Level == "ERROR"
                                                  && e.Message.Contains($"{cycle} of tenant {otherTenant} failed"),
                    "a tenant that fails must not stop the tenants after it");
            }
            finally
            {
                if (other != null)
                {
                    await dbContext.GraphRegistryRole.Where(r => r.GraphRegistryGuid == other.Guid).DeleteAsync();
                    await dbContext.GraphRegistry.Where(r => r.Id == other.Id).DeleteAsync();
                }

                await seed.CleanupAsync(dbContext);
            }
        }

        private static async Task InsertOneEdgeAsync(DbContext dbContext, GraphJobsSeed seed, int tenant,
            Guid definition)
        {
            var now = DateTime.UtcNow;
            var from = await dbContext.InsertWithInt64IdentityAsync(new Data.Poco.GraphNode
            {
                TenantRegistryId = tenant, Key = seed.AccountKey, Value = "From" + tenant, FirstSeen = now,
                LastSeen = now
            });
            var to = await dbContext.InsertWithInt64IdentityAsync(new Data.Poco.GraphNode
            {
                TenantRegistryId = tenant, Key = seed.BeneficiaryKey, Value = "To" + tenant, FirstSeen = now,
                LastSeen = now
            });

            await dbContext.InsertAsync(new Data.Poco.GraphEdge
            {
                TenantRegistryId = tenant, GraphRegistryEdgeGuid = definition, KindId = 1, FromNodeId = from,
                ToNodeId = to, Count = 1, AmountSum = 1, FirstSeen = now, LastSeen = now, DecayedCount = 1,
                DecayedAmount = 1, DecayedAt = now, Specificity = 1, Confidence = 1, Weight = 1
            });
        }

        [Fact]
        public async Task TheRetentionJobDeletesEventsOlderThanTheCutoffIncludingThoseInTheDefaultPartitionAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                   ?? fx.ConnectionString;
            var seed = new GraphJobsSeed(fx);
            await using var dbContext = fx.GetDbContext();

            try
            {
                await seed.SetupAsync(dbContext);
                var old = await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddYears(-12), "A1", "B1", 100, "D1");
                var recent = await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-2), "A2", "B2", 50, "D2");
                var stale = await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-380), "A3", "B3", 70, "D3");
                var definitions = (await new Jube.Data.Repository.GraphRegistryEdgeRepository(dbContext,
                        seed.TenantRegistryId).GetByGraphRegistryGuidOrderByIdActiveOnlyAsync(seed.Registry))
                    .Select(d => new Jube.Service.Query.Graph.Jobs.Models.GraphBuildDefinition(d.Guid, d.KindId!.Value,
                        d.HalfLifeDays ?? 90, d.KindPrior ?? 1, d.Restricted ?? 0)).ToList();
                await new GraphBuildJob(fx.ConnectionString, TestLog.NoOp, 5000, 50, 36500, 1000, false)
                    .BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);

                var inDefault = await dbContext.QueryToListAsync<long>(
                    "select count(*) from \"GraphEdgeEventDefault\" where \"EntityAnalysisModelInstanceEntryGuid\" = '"
                    + old + "'");
                inDefault.Single().Should()
                    .BeGreaterThan(0, "a twelve year old date is before every monthly partition");

                await new GraphRetentionJob(connectionString, null, TestLog.NoOp, 365).RunOnceAsync();

                (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == old))
                    .Should().Be(0);
                (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == stale))
                    .Should().Be(0, "an event past the cutoff goes without waiting for its whole month to pass");
                (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == recent))
                    .Should().BeGreaterThan(0);
            }
            finally
            {
                await seed.CleanupAsync(dbContext);
            }
        }

        [Fact]
        public async Task TheArchiveKeyIndexJobLeavesAValidIndexAndIsIdempotentAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                   ?? fx.ConnectionString;
            var job = new GraphArchiveKeyIndexJob(connectionString, null, TestLog.NoOp);

            var result = await job.RunOnceAsync();
            result.Valid.Should().BeTrue();
            var again = await job.RunOnceAsync();
            again.Valid.Should().BeTrue();
            again.Created.Should().BeFalse();

            await using var dbContext = fx.GetDbContext();
            (await GraphBuildJob.IndexIsValidAsync(dbContext, CancellationToken.None)).Should().BeTrue();
        }

        [Fact]
        public async Task ATimedOutIndexBuildDropsTheInvalidIndexAndReleasesTheAdvisoryLockAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                   ?? fx.ConnectionString;
            var suffix = Guid.NewGuid().ToString("N")[..10];
            var table = "ZzArchiveKey" + suffix;
            var index = "IX_ZzArchiveKey" + suffix;
            var log = new TestLog();

            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"create table \"{table}\" (\"EntityAnalysisModelInstanceEntryGuid\" uuid, \"Key\" text, \"KeyValueString\" text, " +
                "\"KeyValueInteger\" int, \"KeyValueFloat\" float8, \"KeyValueLong\" bigint, \"Version\" int)");

            await using var blocker = new NpgsqlConnection(connectionString);

            try
            {
                await TransientStep.OpenAsync(blocker);
                await using var begin = new NpgsqlCommand($"begin; insert into \"{table}\" (\"KeyValueInteger\") values (1)", blocker);
                await begin.ExecuteNonQueryAsync();

                var job = new GraphArchiveKeyIndexJob(connectionString, null, log, 1, index, table);
                var running = job.RunOnceAsync();

                var deadline = DateTime.UtcNow.AddSeconds(60);

                while (!log.Entries.Any(e => e.Level == "WARN" && e.Message.Contains(index)) &&
                       DateTime.UtcNow < deadline)
                {
                    await Task.Delay(100);
                }

                log.Entries.Should().Contain(e => e.Level == "WARN" && e.Message.Contains(index) &&
                                                  e.Message.Contains("1 s"),
                    "the Warn names the index and the timeout");

                await using var commit = new NpgsqlCommand("commit", blocker);
                await commit.ExecuteNonQueryAsync();

                var result = await running;

                result.Valid.Should().BeFalse();
                result.Created.Should().BeFalse();

                (await dbContext.QueryToListAsync<long>(
                        $"select count(*) from pg_class c join pg_index i on i.indexrelid = c.oid where c.relname = '{index}'"))
                    .Single().Should().Be(0, "no invalid index is left behind by a timed out create");

                await using var other = new NpgsqlConnection(connectionString);
                await TransientStep.OpenAsync(other);
                await using var attempt = new NpgsqlCommand("select pg_try_advisory_lock(@key)", other);
                attempt.Parameters.AddWithValue("key", GraphArchiveKeyIndexJob.AdvisoryLock);
                (await attempt.ExecuteScalarAsync()).Should().Be(true, "the advisory lock was released in finally");
                await using var unlock = new NpgsqlCommand($"select pg_advisory_unlock({GraphArchiveKeyIndexJob.AdvisoryLock})", other);
                await unlock.ExecuteNonQueryAsync();
            }
            finally
            {
                if (blocker.State == System.Data.ConnectionState.Open)
                {
                    await using var rollback = new NpgsqlCommand("rollback", blocker);
                    await rollback.ExecuteNonQueryAsync();
                }

                await dbContext.ExecuteAsync($"drop table if exists \"{table}\"");
            }
        }

        [Fact]
        public async Task AnIndexBuildWithinItsTimeoutOnAScratchTableLeavesAValidIndexAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                   ?? fx.ConnectionString;
            var suffix = Guid.NewGuid().ToString("N")[..10];
            var table = "ZzArchiveKey" + suffix;
            var index = "IX_ZzArchiveKey" + suffix;

            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"create table \"{table}\" (\"EntityAnalysisModelInstanceEntryGuid\" uuid, \"Key\" text, \"KeyValueString\" text, " +
                "\"KeyValueInteger\" int, \"KeyValueFloat\" float8, \"KeyValueLong\" bigint, \"Version\" int)");

            try
            {
                var result = await new GraphArchiveKeyIndexJob(connectionString, null, TestLog.NoOp, 60, index, table)
                    .RunOnceAsync();

                result.Valid.Should().BeTrue();
                result.Created.Should().BeTrue();
            }
            finally
            {
                await dbContext.ExecuteAsync($"drop table if exists \"{table}\"");
            }
        }
    }
}