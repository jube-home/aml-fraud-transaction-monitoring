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
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Reporting;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Reporting
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PostgresJitTests(DatabaseFixture fx)
    {
        private async Task<string> ServerDefaultAsync()
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand("show jit", connection);

            return (string)(await command.ExecuteScalarAsync())!;
        }

        private static async Task<string> ShowJitAsync(Postgres postgres)
        {
            var connection = (ResilientNpgsqlConnection.ResilientNpgsqlConnection)typeof(Postgres)
                .GetField("connection", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(postgres)!;
            await using var command = new ResilientNpgsqlConnection.ResilientNpgsqlCommand(connection, "show jit");

            return (string)(await command.ExecuteScalarAsync(CancellationToken.None))!;
        }

        private static async Task<(string Inside, string After)> InsideAndAfterTheGuardAsync(Postgres postgres)
        {
            var begin = typeof(Postgres).GetMethod("BeginGuardAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var task = (Task)begin.Invoke(postgres, ["select 1", CancellationToken.None])!;
            await task;
            var scope = task.GetType().GetProperty("Result")!.GetValue(task)!;

            var inside = await ShowJitAsync(postgres);
            await ((IAsyncDisposable)scope).DisposeAsync();

            return (inside, await ShowJitAsync(postgres));
        }

        [Fact]
        public async Task ByDefaultJitIsOffInsideTheGuardTransactionAsync()
        {
            Postgres.JitEnabled.Should().BeFalse("DynamicSqlJit defaults to False");

            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, true);

            (await InsideAndAfterTheGuardAsync(postgres)).Inside.Should().Be("off");
        }

        [Fact]
        public async Task WithJitEnabledTheServerSettingIsLeftAloneAsync()
        {
            var expected = await ServerDefaultAsync();
            var previous = Postgres.JitEnabled;

            try
            {
                Postgres.JitEnabled = true;

                using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, true);

                (await InsideAndAfterTheGuardAsync(postgres)).Inside.Should().Be(expected);
            }
            finally
            {
                Postgres.JitEnabled = previous;
            }
        }

        [Fact]
        public async Task AfterTheGuardEndsTheSameConnectionIsBackOnTheServerDefaultSoNothingLeaksToThePoolAsync()
        {
            var expected = await ServerDefaultAsync();

            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, true);

            var (inside, after) = await InsideAndAfterTheGuardAsync(postgres);

            inside.Should().Be("off");
            after.Should().Be(expected, "SET LOCAL ends with the transaction, so the pooled connection is unchanged");
        }
    }
}