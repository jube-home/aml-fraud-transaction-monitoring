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
using Jube.BackgroundJobs.PlatformHold;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelManager
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldModelSyncTests(ModelScaffoldFixture fixture)
        : IClassFixture<ModelScaffoldFixture>, IAsyncLifetime
    {
        private const string TaggingTable = "EntityAnalysisModelTag";
        private const string ScheduleTable = "EntityAnalysisModelSynchronisationSchedule";

        public Task InitializeAsync()
        {
            PlatformHoldGate.Reset();

            return Task.CompletedTask;
        }

        public Task DisposeAsync()
        {
            PlatformHoldGate.Reset();

            return Task.CompletedTask;
        }

        private static Task WaitUntilAsync(Func<Task<bool>> condition, string because)
        {
            return TransientStep.UntilAsync(condition, because, TimeSpan.FromSeconds(60));
        }

        private static Task<bool> ASessionIsBlockedOnTheTableAsync()
        {
            return ASessionIsBlockedOnAsync(TaggingTable);
        }

        private static async Task<bool> ASessionIsBlockedOnAsync(string table)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(
                "select count(*) from pg_stat_activity where datname = current_database() " +
                "and wait_event_type = 'Lock' and query ilike '%" + table + "%'", connection);

            return (long)(await command.ExecuteScalarAsync())! > 0;
        }

        [Fact]
        public async Task AHeldNodeParksAtTheTopOfTheLoopAndReadsNoScheduleWhileHeldAsync()
        {
            PlatformHoldGate.Set(true);

            await WaitUntilAsync(() => Task.FromResult(PlatformHoldGate.Snapshot().ParkedNames
                    .Any(a => a.StartsWith("ModelSyncTask:", StringComparison.Ordinal))),
                "the model synchronisation loop to park at a safe point");

            await using (var connection = new NpgsqlConnection(ModelScaffold.ConnectionString))
            {
                await TransientStep.OpenAsync(connection);
                await using var transaction = await connection.BeginTransactionAsync();

                await using (var lockTable = new NpgsqlCommand(
                                 $"lock table \"{ScheduleTable}\" in access exclusive mode", connection, transaction))
                {
                    await lockTable.ExecuteNonQueryAsync();
                }

                await Task.Delay(TimeSpan.FromSeconds(3));

                (await ASessionIsBlockedOnAsync(ScheduleTable)).Should()
                    .BeFalse("a held node reads no schedule");

                await transaction.RollbackAsync();
            }

            PlatformHoldGate.Set(false);

            var result = await ModelSync.SyncAsync(fixture.Engine, fixture.Shared, TimeSpan.FromMinutes(3));

            result.ErrorRowsAdded.Should().Be(0);
        }

        [Fact]
        public async Task AHoldLandingMidPassLetsThePassReachItsPublishThenParksAndResumesWithoutAnErrorAsync()
        {
            var tenant = fixture.Shared.TenantRegistryId;
            var errorsBefore = await ModelSync.ErrorRowsAsync();
            var synchronisedBefore = await ModelSync.SynchronisedDateAsync(tenant);

            Task<ModelSyncResult> sync;

            await using (var connection = new NpgsqlConnection(ModelScaffold.ConnectionString))
            {
                await TransientStep.OpenAsync(connection);
                await using var transaction = await connection.BeginTransactionAsync();

                await using (var lockTable = new NpgsqlCommand(
                                 $"lock table \"{TaggingTable}\" in access exclusive mode", connection, transaction))
                {
                    await lockTable.ExecuteNonQueryAsync();
                }

                sync = ModelSync.SyncAsync(fixture.Engine, fixture.Shared, TimeSpan.FromMinutes(3));

                await WaitUntilAsync(ASessionIsBlockedOnTheTableAsync, "the pass to be inside a phase");

                PlatformHoldGate.Set(true);

                await transaction.RollbackAsync();
            }

            var parked = await TransientStep.HoldsAsync(
                () => PlatformHoldGate.ParkedUnder("ModelSyncTask:Published") > 0, TimeSpan.FromSeconds(60));

            parked.Should().BeTrue(
                "the pass reaches its publish and parks there, and what is parked now is [{0}] while the wait for the synchronisation has {1}",
                string.Join(", ", PlatformHoldGate.Snapshot().ParkedNames), sync.IsCompleted ? "ended" : "not ended");

            sync.IsCompleted.Should().BeFalse("the writes that follow the publish wait for the release");
            (await ModelSync.SynchronisedDateAsync(tenant)).Should().Be(synchronisedBefore);
            PlatformHoldGate.Snapshot().ParkedNames.Should().NotContain("ModelSyncTask:Idle");

            PlatformHoldGate.Set(false);

            var result = await sync.WaitAsync(TimeSpan.FromMinutes(3));

            result.ErrorRowsAdded.Should().Be(0);
            result.SynchronisedDate.Should().BeAfter(synchronisedBefore ?? DateTime.MinValue);

            var again = await ModelSync.SyncAsync(fixture.Engine, fixture.Shared, TimeSpan.FromMinutes(3));

            again.ErrorRowsAdded.Should().Be(0, "the loop is still alive and still synchronises");
            (await ModelSync.ErrorRowsAsync()).Should().Be(errorsBefore);
        }

        [Fact]
        public async Task AHeldLoopStartsNoPassAndResumesWhenReleasedAsync()
        {
            var tenant = fixture.Shared.TenantRegistryId;

            PlatformHoldGate.Set(true);

            await WaitUntilAsync(() => Task.FromResult(PlatformHoldGate.Snapshot().ParkedNames
                    .Any(a => a.StartsWith("ModelSyncTask:", StringComparison.Ordinal))),
                "the model synchronisation loop to park at a safe point");

            var before = await ModelSync.SynchronisedDateAsync(tenant);
            var sync = ModelSync.SyncAsync(fixture.Engine, fixture.Shared, TimeSpan.FromMinutes(3));

            await Task.Delay(TimeSpan.FromSeconds(3));

            sync.IsCompleted.Should().BeFalse("a held loop starts no pass");
            (await ModelSync.SynchronisedDateAsync(tenant)).Should().Be(before);

            PlatformHoldGate.Set(false);

            var result = await sync.WaitAsync(TimeSpan.FromMinutes(3));

            result.ErrorRowsAdded.Should().Be(0);
        }
    }
}