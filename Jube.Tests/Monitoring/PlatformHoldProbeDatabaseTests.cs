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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Monitoring;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Monitoring
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldProbeDatabaseTests : IAsyncLifetime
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

            await repository.SetAsync(held, held ? "ZzTest monitoring" : null, current.Version, "ZzTestUser");
        }

        [Fact]
        public async Task TheLiveRowDrivesTheProbeAsync()
        {
            var log = new List<string>();
            var probe = PlatformHoldProbe.ForConnectionString(connectionString, log.Add);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();

            await SetSwitchAsync(true);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();

            await SetSwitchAsync(false);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();
            log.Should().HaveCount(2);
        }

        [Fact]
        public async Task ADatabaseWithNoPlatformHoldTableIsNotHeldAsync()
        {
            var scratch = "zztestholdprobe" + Guid.NewGuid().ToString("N");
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

                var probe = PlatformHoldProbe.ForConnectionString(builder.ConnectionString, _ => { });

                (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();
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
        public async Task AnUnreachableDatabaseKeepsThePreviousAnswerAsync()
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Pooling = false, Port = 1, Timeout = 3
            };

            var probe = PlatformHoldProbe.ForConnectionString(builder.ConnectionString, _ => { });

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();
        }
    }
}
