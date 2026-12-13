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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Service.EnvironmentSettingRefresh;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;
using Xunit;

namespace Jube.Test.Engine
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PostgresConnectionStringSwitchEngineTests : IAsyncLifetime
    {
        private const string User = "ZzTestSwitchUser";
        private readonly List<Guid> archiveGuids = [];
        private readonly string connectionA = ModelScaffold.ConnectionString;
        private readonly string databaseB = "zz_hold_switch_" + Guid.NewGuid().ToString("N");
        private readonly string instance = "ZzTestSwitch" + Guid.NewGuid().ToString("N");
        private string connectionB = string.Empty;
        private PlatformHoldRowLock rowLock = null!;

        public async Task InitializeAsync()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();

            var builder = new NpgsqlConnectionStringBuilder(connectionA) { Pooling = false, Database = databaseB };
            connectionB = builder.ConnectionString;

            rowLock = await PlatformHoldRowLock.EnterAsync(connectionA);
        }

        public async Task DisposeAsync()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();

            NpgsqlConnection.ClearAllPools();

            await using (var admin = new NpgsqlConnection(AdminConnectionString()))
            {
                await admin.OpenAsync();
                await using var drop =
                    new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseB}\" WITH (FORCE)", admin);
                await drop.ExecuteNonQueryAsync();
            }

            await using (var a = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionA, TestLog.NoOp))
            {
                await ArchiveKeySeed.CleanupAsync(a, archiveGuids: archiveGuids);

                await a.PlatformHoldNode.Where(w => w.Instance == instance).DeleteAsync();
                await a.EnvironmentSettingVersion.Where(w => w.Instance == instance).DeleteAsync();
                await a.EnvironmentSetting.Where(w => w.Instance == instance).DeleteAsync();

                await a.ExecuteAsync(
                    "update \"EntityAnalysisModelSynchronisationNodeStatusEntry\" set \"Deleted\" = 1, " +
                    "\"DeletedDate\" = now() at time zone 'utc', \"DeletedUser\" = 'ZzTest' " +
                    "where \"Instance\" = @instance and \"Deleted\" = 0",
                    new DataParameter("instance", Dns.GetHostName()));
            }

            await rowLock.DisposeAsync();
        }

        private string AdminConnectionString()
        {
            return new NpgsqlConnectionStringBuilder(connectionA) { Database = "postgres", Pooling = false }
                .ConnectionString;
        }

        private async Task CopyAToBAsync()
        {
            var sourceDatabase = new NpgsqlConnectionStringBuilder(connectionA).Database;
            var deadline = DateTime.UtcNow.AddSeconds(90);

            while (true)
            {
                NpgsqlConnection.ClearAllPools();

                await using var admin = new NpgsqlConnection(AdminConnectionString());
                await admin.OpenAsync();

                await using (var terminate = new NpgsqlCommand(
                                 "select pg_terminate_backend(pid) from pg_stat_activity " +
                                 "where datname = @database and pid <> pg_backend_pid()", admin))
                {
                    terminate.Parameters.AddWithValue("database", sourceDatabase!);
                    await terminate.ExecuteNonQueryAsync();
                }

                try
                {
                    await using var create = new NpgsqlCommand(
                        $"CREATE DATABASE \"{databaseB}\" TEMPLATE \"{sourceDatabase}\"", admin);
                    await create.ExecuteNonQueryAsync();

                    return;
                }
                catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ObjectInUse &&
                                                  DateTime.UtcNow < deadline)
                {
                    await Task.Delay(250);
                }
            }
        }

        private static async Task WaitUntilAsync(Func<Task<bool>> condition, string because, int seconds = 90)
        {
            var deadline = DateTime.UtcNow.AddSeconds(seconds);

            while (!await condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(100, CancellationToken.None);
            }
        }

        private static async Task<long> ArchiveRowsAsync(string connectionString, IReadOnlyCollection<Guid> guids)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "select count(*) from \"Archive\" where \"EntityAnalysisModelInstanceEntryGuid\" = any(@guids)",
                connection);
            command.Parameters.AddWithValue("guids", guids.ToArray());

            return (long)(await command.ExecuteScalarAsync())!;
        }

        private static async Task<DateTime?> SynchronisedDateAsync(string connectionString, int tenantRegistryId)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "select \"SynchronisedDate\" from \"EntityAnalysisModelSynchronisationNodeStatusEntry\" " +
                "where \"TenantRegistryId\" = @tenant and \"Instance\" = @instance and \"Deleted\" = 0", connection);
            command.Parameters.AddWithValue("tenant", tenantRegistryId);
            command.Parameters.AddWithValue("instance", Dns.GetHostName());

            return await command.ExecuteScalarAsync() is DateTime date ? date : null;
        }

        private static async Task SetHoldAsync(string connectionString, bool held)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            var repository = new PlatformHoldRepository(dbContext);
            var current = await repository.GetAsync();

            await repository.SetAsync(held, held ? "ZzTest connection string switch" : null, current.Version, User);
        }

        private async Task<List<Guid>> InvokeAsync(ModelInvokeHost api, ModelScaffold scaffold, string label, int count)
        {
            var guids = new List<Guid>();

            for (var i = 0; i < count; i++)
            {
                var response = await api.InvokeAsync(scaffold, Payloads.Example()
                    .With("TxnId", $"{instance}-{label}-{i}")
                    .With("AccountId", $"{instance}-{label}-{i}"));

                response.Status.Should().Be(200, response.Body);

                var guid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
                guids.Add(guid);
                archiveGuids.Add(guid);
            }

            return guids;
        }

        [Fact]
        public async Task ARunningEngineTakesANewPostgresConnectionStringFromTheNextConnectionWithNoRestartAsync()
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            await using var host = await ModelEngineHost.StartAsync();

            await ModelSync.SyncAsync(host, scaffold);

            await using var api = await ModelInvokeHost.StartAsync(host);

            var clears = 0;
            var invalidations = 0;

            var reaction = new ConnectionStringChangeReaction(host.Log, () =>
                {
                    Interlocked.Increment(ref clears);
                    NpgsqlConnection.ClearAllPools();
                    // ReSharper disable once AccessToDisposedClosure
                }, () => ApplicationSchemaStartup.Refresh(host.Environment),
                () => Interlocked.Increment(ref invalidations));

            host.Environment.Changed += reaction.OnChanged;

            var monitor = new PlatformHoldMonitor(host.Environment, host.Log,
                host.Engine.Context.Services.BackgroundJobs);

            var before = await InvokeAsync(api, scaffold, "before", 3);

            await WaitUntilAsync(async () => await ArchiveRowsAsync(connectionA, before) == before.Count,
                "the first transactions to be archived in the first database");

            await SetHoldAsync(connectionA, true);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue();

            await WaitUntilAsync(async () =>
            {
                await monitor.PollOnceAsync(instance);

                return monitor.Build(1, true).Quiesced;
            }, "the held engine to quiesce");

            await CopyAToBAsync();

            var refresh = new DynamicEnvironmentRefreshService(host.Environment, host.Log, null!);

            await refresh.RefreshOnceAsync(instance);

            await using (var a = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionA, host.Log))
            {
                var repository = new EnvironmentSettingRepository(a);

                await repository.SetOverrideAsync(instance, "ConnectionString", connectionB, false, null, User);
                await repository.SetOverrideAsync(instance, "ReportConnectionString", connectionB, false, null, User);
            }

            clears.Should().Be(0);

            await refresh.RefreshOnceAsync(instance);

            host.Environment.AppSettings("ConnectionString").Should().Be(connectionB);
            host.Environment.AppSettings("ReportConnectionString").Should().Be(connectionB);
            clears.Should().Be(1, "both keys changed in one swap and the reaction ran once");
            invalidations.Should().Be(1);

            await using (var b = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionB))
            {
                var rows = await b.EnvironmentSetting.Where(w => w.Instance == instance).ToListAsync();

                rows.Single(r => r.Key == "ConnectionString").Should()
                    .Match<EnvironmentSetting>(r => r.OverrideValue == connectionB && r.Version == 1);
                rows.Single(r => r.Key == "ReportConnectionString").Should()
                    .Match<EnvironmentSetting>(r => r.OverrideValue == connectionB && r.Version == 1);

                (await b.PlatformHold.OrderBy(o => o.Id).FirstAsync()).Held.Should()
                    .BeTrue("the copy carries the held row");
            }

            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue("the monitor now reads the held row from the new database");

            await using (var b = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionB))
            {
                (await b.PlatformHoldNode.CountAsync(w => w.Instance == instance)).Should()
                    .Be(1, "the node wrote its report to the new database once the connection string changed");
            }

            await SetHoldAsync(connectionB, false);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeFalse("the release was written in the new database only");

            await using (var a = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionA))
            {
                (await a.PlatformHold.OrderBy(o => o.Id).FirstAsync()).Held.Should().BeTrue();
            }

            var after = await InvokeAsync(api, scaffold, "after", 3);

            await WaitUntilAsync(async () => await ArchiveRowsAsync(connectionB, after) == after.Count,
                "the later transactions to be archived in the second database");

            (await ArchiveRowsAsync(connectionA, after)).Should()
                .Be(0, "nothing after the switch lands in the first one");
            (await ArchiveRowsAsync(connectionB, before)).Should()
                .Be(before.Count, "the copy carried the earlier rows");

            var synchronisedA = await SynchronisedDateAsync(connectionA, scaffold.TenantRegistryId);
            var synchronisedB = await SynchronisedDateAsync(connectionB, scaffold.TenantRegistryId);

            var now = DateTime.UtcNow;
            var scheduleDate = synchronisedB is { } last && last < now ? last + (now - last) / 2 : now.AddSeconds(-5);

            await using (var b = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionB))
            {
                await b.InsertAsync(new EntityAnalysisModelSynchronisationSchedule
                {
                    CreatedDate = DateTime.UtcNow,
                    ScheduleDate = scheduleDate,
                    TenantRegistryId = scaffold.TenantRegistryId,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            await WaitUntilAsync(async () =>
                    await SynchronisedDateAsync(connectionB, scaffold.TenantRegistryId) is { } date
                    && (synchronisedB == null || date > synchronisedB),
                "a synchronisation pass to read a schedule row that exists only in the second database");

            (await SynchronisedDateAsync(connectionA, scaffold.TenantRegistryId)).Should()
                .Be(synchronisedA, "the first database is no longer read");
        }
    }
}