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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Test.Infrastructure.ModelScaffolding;
using Npgsql;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelManager
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldShutdownEngineTests : IAsyncLifetime
    {
        public Task InitializeAsync()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();

            return Task.CompletedTask;
        }

        public Task DisposeAsync()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();

            return Task.CompletedTask;
        }

        private static async Task<long> LiveNodeRowsAsync()
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "select count(*) from \"EntityAnalysisModelSynchronisationNodeStatusEntry\" " +
                "where \"Instance\" = @instance and \"Deleted\" = 0", connection);
            command.Parameters.AddWithValue("instance", Dns.GetHostName());

            return (long)(await command.ExecuteScalarAsync())!;
        }

        private static async Task RetireNodeRowsAsync()
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "update \"EntityAnalysisModelSynchronisationNodeStatusEntry\" set \"Deleted\" = 1, " +
                "\"DeletedDate\" = now() at time zone 'utc', \"DeletedUser\" = 'ZzTest' " +
                "where \"Instance\" = @instance and \"Deleted\" = 0", connection);
            command.Parameters.AddWithValue("instance", Dns.GetHostName());

            await command.ExecuteNonQueryAsync();
        }

        private static async Task WaitUntilAsync(Func<bool> condition, string because)
        {
            var deadline = DateTime.UtcNow.AddSeconds(60);

            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(20, CancellationToken.None);
            }
        }

        [Fact]
        public async Task StoppingAnEngineWhileHeldEndsEveryParkedLoopAndWritesNothingToTheStoreAsync()
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            var host = await ModelEngineHost.StartAsync();

            try
            {
                await ModelSync.SyncAsync(host, scaffold);

                var liveBefore = await LiveNodeRowsAsync();
                liveBefore.Should().BeGreaterThan(0);

                PlatformHoldGate.Set(true);

                await WaitUntilAsync(() => PlatformHoldGate.Snapshot().ParkedNames
                        .Any(a => a.StartsWith("ModelSyncTask:", StringComparison.Ordinal)),
                    "the model synchronisation loop to park");

                await host.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromMinutes(2));

                PlatformHoldGate.Snapshot().ParkedNames.Should()
                    .NotContain(n => n.StartsWith("ModelSyncTask:", StringComparison.Ordinal),
                        "every parked wait ended when the engine stopped");

                host.Log.Entries.Should().Contain(e => e.Message.Contains("ModelSyncTask: the drain on stop was skipped"));

                (await LiveNodeRowsAsync()).Should().Be(liveBefore, "the node was not retired while the store may be away");
            }
            finally
            {
                PlatformHoldGate.Reset();
                await RetireNodeRowsAsync();
            }
        }

        [Fact]
        public async Task StoppingAnEngineWhenNotHeldStillRetiresTheNodeAsync()
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            var host = await ModelEngineHost.StartAsync();

            try
            {
                await ModelSync.SyncAsync(host, scaffold);

                (await LiveNodeRowsAsync()).Should().BeGreaterThan(0);

                await host.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromMinutes(2));

                (await LiveNodeRowsAsync()).Should().Be(0);
                host.Log.Entries.Should().NotContain(e => e.Message.Contains("the drain on stop was skipped"));
            }
            finally
            {
                await RetireNodeRowsAsync();
            }
        }
    }
}
