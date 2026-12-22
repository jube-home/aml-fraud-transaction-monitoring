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
using System.Diagnostics;
using System.Threading.Tasks;
using Npgsql;

namespace Jube.Test.Infrastructure
{
    public static class SlowCaseQuery
    {
        public const int HeldMilliseconds = 1200;

        public static async Task<int> RunAsync(string connectionString, Func<Task> query)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);

            await using var hold = new NpgsqlCommand("LOCK TABLE \"Case\" IN ACCESS EXCLUSIVE MODE", connection,
                transaction);
            await hold.ExecuteNonQueryAsync().ConfigureAwait(false);

            await using var waiting = new NpgsqlCommand(
                "SELECT count(*) FROM pg_locks WHERE relation = '\"Case\"'::regclass " +
                "AND pg_backend_pid() = ANY(pg_blocking_pids(pid))", connection, transaction);

            var elapsed = Stopwatch.StartNew();
            var running = Task.Run(query);

            while ((long)(await waiting.ExecuteScalarAsync().ConfigureAwait(false))! == 0)
            {
                if (running.IsCompleted || elapsed.Elapsed > TimeSpan.FromSeconds(30))
                {
                    throw new InvalidOperationException("The query never waited on the held Case table.");
                }

                await Task.Delay(10).ConfigureAwait(false);
            }

            await Task.Delay(HeldMilliseconds + 50).ConfigureAwait(false);
            await transaction.CommitAsync().ConfigureAwait(false);
            await running.ConfigureAwait(false);

            return (int)Math.Ceiling(elapsed.Elapsed.TotalMilliseconds);
        }
    }
}