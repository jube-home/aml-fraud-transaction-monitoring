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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Migrations.Upgrade;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Service")]
    public sealed class MigrationAdvisoryLockServiceTests
    {
        private readonly string connectionString = new DatabaseFixture().ConnectionString;

        [Fact]
        public async Task ASecondMigratorWaitsUntilTheFirstReleasesTheLockAsync()
        {
            var first = MigrationAdvisoryLock.Acquire(connectionString, TestLog.NoOp);
            var second = Task.Run(() => MigrationAdvisoryLock.Acquire(connectionString, TestLog.NoOp));

            using (first)
            {
                await Task.Delay(500);
                second.IsCompleted.Should().BeFalse("a second migrating node waits on the lock");
            }

            using var acquired = await second.WaitAsync(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task AWaitingMigratorHoldsNoSnapshotSoTheFirstCanBuildAnIndexConcurrentlyAsync()
        {
            var table = "MigrationLockProbe" + Guid.NewGuid().ToString("N")[..8];

            await using var connection = new NpgsqlConnection(connectionString);
            await TransientStep.OpenAsync(connection);

            await using (var create = new NpgsqlCommand($"create table \"{table}\" (\"Id\" integer)", connection))
            {
                await create.ExecuteNonQueryAsync();
            }

            var first = MigrationAdvisoryLock.Acquire(connectionString, TestLog.NoOp);
            var second = Task.Run(() => MigrationAdvisoryLock.Acquire(connectionString, TestLog.NoOp));

            try
            {
                using (first)
                {
                    await Task.Delay(500);
                    second.IsCompleted.Should().BeFalse("a second migrating node waits on the lock");

                    await using (var timeout = new NpgsqlCommand("set statement_timeout = '20s'", connection))
                    {
                        await timeout.ExecuteNonQueryAsync();
                    }

                    await using var index = new NpgsqlCommand(
                        $"create index concurrently \"IX_{table}\" on \"{table}\" (\"Id\")", connection);

                    // ReSharper disable once AccessToDisposedClosure
                    var build = async () => await index.ExecuteNonQueryAsync();

                    await build.Should()
                        .NotThrowAsync("the waiting node must not hold a snapshot the concurrent build waits on");
                }
            }
            finally
            {
                (await second.WaitAsync(TimeSpan.FromSeconds(30))).Dispose();

                await using var reset = new NpgsqlCommand("reset statement_timeout", connection);
                await reset.ExecuteNonQueryAsync();

                await using var drop = new NpgsqlCommand($"drop table if exists \"{table}\"", connection);
                await drop.ExecuteNonQueryAsync();
            }
        }

        [Fact]
        public async Task TheMigratedTestDatabaseHoldsTheNewestVersionAndPassesThePreflightAsync()
        {
            (await new AppliedMigrationVersionReader(connectionString)
                    .HoldsAsync(MigrationVersions.HighestDeclared(), CancellationToken.None))
                .Should().BeTrue();

            var report =
                await new UpgradePreflight(new UpgradePreflightProbe(connectionString))
                    .RunAsync(CancellationToken.None);

            report.Refused.Should().BeFalse(string.Join(" ", report.Refusals));
        }
    }
}