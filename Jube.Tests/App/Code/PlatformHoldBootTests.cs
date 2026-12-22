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
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldBootTests : IAsyncLifetime
    {
        private readonly string connectionString = new DatabaseFixture().ConnectionString;
        private PlatformHoldRowLock rowLock = null!;

        public async Task InitializeAsync()
        {
            rowLock = await PlatformHoldRowLock.EnterAsync(connectionString);
        }

        public async Task DisposeAsync()
        {
            await rowLock.DisposeAsync();
        }

        private async Task SetSwitchAsync(bool held)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            var repository = new PlatformHoldRepository(dbContext);
            var current = await repository.GetAsync();

            await repository.SetAsync(held, held ? "ZzTest boot" : null, current.Version, "ZzTestUser");
        }

        [Fact]
        public async Task AMissingTableMeansNotHeldAsync()
        {
            var scratch = "zztestholdboot" + Guid.NewGuid().ToString("N");
            var builder = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false };

            await using (var admin = new NpgsqlConnection(builder.ConnectionString))
            {
                await TransientStep.OpenAsync(admin);
                await using var create = new NpgsqlCommand($"create database {scratch}", admin);
                await create.ExecuteNonQueryAsync();
            }

            try
            {
                builder.Database = scratch;

                PlatformHoldBoot.ReadHeld(builder.ConnectionString).Should().BeFalse();

                var connection = builder.ConnectionString;

                await Task.Run(() => PlatformHoldBoot.WaitUntilReleased(connection, 50, TestLog.NoOp,
                    CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(60));
            }
            finally
            {
                builder.Database = new NpgsqlConnectionStringBuilder(connectionString).Database;

                await using var admin = new NpgsqlConnection(builder.ConnectionString);
                await TransientStep.OpenAsync(admin);
                await using var drop = new NpgsqlCommand($"drop database if exists {scratch} with (force)", admin);
                await drop.ExecuteNonQueryAsync();
            }
        }

        [Fact]
        public async Task TheRowIsReadAndANodeWaitsWhileHeldUntilReleasedAsync()
        {
            PlatformHoldBoot.ReadHeld(connectionString).Should().BeFalse();

            await SetSwitchAsync(true);

            PlatformHoldBoot.ReadHeld(connectionString).Should().BeTrue();

            var waiting = Task.Run(() => PlatformHoldBoot.WaitUntilReleased(connectionString, 50, TestLog.NoOp,
                CancellationToken.None));

            await Task.Delay(300);

            waiting.IsCompleted.Should().BeFalse("a held node waits and starts nothing");

            await SetSwitchAsync(false);

            await waiting.WaitAsync(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task AHeldNodeStopsWaitingWhenItIsShuttingDownAsync()
        {
            await SetSwitchAsync(true);

            using var shutdown = new CancellationTokenSource();

            // ReSharper disable once MethodSupportsCancellation
            var waiting = Task.Run(() => PlatformHoldBoot.WaitUntilReleased(connectionString, 50, TestLog.NoOp,
                // ReSharper disable once AccessToDisposedClosure
                shutdown.Token));

            // ReSharper disable once MethodSupportsCancellation
            await Task.Delay(200);
            waiting.IsCompleted.Should().BeFalse();

            await shutdown.CancelAsync();

            // ReSharper disable once MethodSupportsCancellation
            await waiting.WaitAsync(TimeSpan.FromSeconds(30));

            PlatformHoldBoot.ReadHeld(connectionString).Should().BeTrue();
        }

        private Jube.DynamicEnvironment.DynamicEnvironment Booting(bool migrating)
        {
            return TestDynamicEnvironment.Create(new System.Collections.Generic.Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString,
                ["PlatformHoldPollMilliseconds"] = "50",
                ["EnableMigration"] = migrating ? "True" : "False"
            });
        }

        [Fact]
        public async Task AHeldMigratingNodeMigratesAndThenWaitsForTheReleaseAsync()
        {
            await SetSwitchAsync(true);

            var environment = Booting(true);
            var migrated = false;
            var started = false;

            var booting = Task.Run(() =>
            {
                PlatformHoldBoot.WaitUnlessMigrating(environment, TestLog.NoOp);
                // ReSharper disable once AccessToModifiedClosure
                PlatformHoldBoot.MigrateThenWait(environment, () => Volatile.Write(ref migrated, true),
                    TestLog.NoOp);
                // ReSharper disable once AccessToModifiedClosure
                Volatile.Write(ref started, true);
            });

            await Task.Delay(1000);
            await TransientStep.HoldsAsync(() => Volatile.Read(ref migrated), TimeSpan.FromSeconds(30));

            Volatile.Read(ref migrated).Should().BeTrue("the migrations run whether or not the platform is held");
            Volatile.Read(ref started).Should().BeFalse("nothing else starts while held");
            PlatformHoldBoot.ReadHeld(connectionString).Should().BeTrue("the migration does not release the hold");

            await SetSwitchAsync(false);

            await booting.WaitAsync(TimeSpan.FromSeconds(30));
            started.Should().BeTrue();
        }

        [Fact]
        public async Task AHeldNodeThatDoesNotMigrateWaitsAndMigratesNothingAsync()
        {
            await SetSwitchAsync(true);

            var environment = Booting(false);
            var migrated = false;

            var booting = Task.Run(() =>
            {
                PlatformHoldBoot.WaitUnlessMigrating(environment, TestLog.NoOp);
                PlatformHoldBoot.MigrateThenWait(environment, () => migrated = true, TestLog.NoOp);
            });

            await Task.Delay(500);
            booting.IsCompleted.Should().BeFalse();

            await SetSwitchAsync(false);

            await booting.WaitAsync(TimeSpan.FromSeconds(30));
            migrated.Should().BeFalse();
        }

        [Fact]
        public async Task AFailedMigrationLeavesThePlatformHeldAsync()
        {
            await SetSwitchAsync(true);

            var environment = Booting(true);

            var booting = () => PlatformHoldBoot.MigrateThenWait(environment,
                () => throw new InvalidOperationException("The migration failed."), TestLog.NoOp);

            booting.Should().Throw<InvalidOperationException>();
            PlatformHoldBoot.ReadHeld(connectionString).Should().BeTrue();
        }

        [Fact]
        public async Task AZeroPollIntervalDisablesTheBootWaitEvenWhenTheRowIsHeldAsync()
        {
            await SetSwitchAsync(true);

            var disabled = TestDynamicEnvironment.Create(new System.Collections.Generic.Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString,
                ["PlatformHoldPollMilliseconds"] = "0"
            });

            PlatformHoldBoot.Disabled(disabled).Should().BeTrue();

            await Task.Run(() => PlatformHoldBoot.WaitUntilReleased(disabled, TestLog.NoOp))
                .WaitAsync(TimeSpan.FromSeconds(30));

            PlatformHoldBoot.ReadHeld(connectionString).Should().BeTrue();
        }

        [Fact]
        public void ATestEnvironmentDisablesTheMonitorByDefaultAndAnOrdinaryOneDoesNot()
        {
            PlatformHoldBoot.Disabled(TestDynamicEnvironment.Create()).Should().BeTrue();

            PlatformHoldBoot.Disabled(TestDynamicEnvironment.Create(
                new System.Collections.Generic.Dictionary<string, string>
                {
                    ["PlatformHoldPollMilliseconds"] = "2000"
                })).Should().BeFalse();
        }
    }
}