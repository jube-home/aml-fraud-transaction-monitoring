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
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Npgsql;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeSession : IAsyncDisposable
    {
        private static readonly TimeSpan progressInterval = TimeSpan.FromSeconds(10);

        private readonly Action<string> log;
        private readonly Stopwatch sinceProgress = Stopwatch.StartNew();

        public ArchiveKeyUpgradeSession(string connectionString, int batchSize, Action<string> log,
            Action<int> walkBatchCommitted, CancellationToken token)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString) { Timezone = "UTC" };

            BatchSize = batchSize;
            WalkBatchCommitted = walkBatchCommitted;
            Token = token;
            this.log = log;
            Connection = new NpgsqlConnection(builder.ConnectionString);
            DbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(builder.ConnectionString);
            DbContext.CommandTimeout = 0;
        }

        public NpgsqlConnection Connection { get; }

        public DbContext DbContext { get; }

        public int BatchSize { get; }

        public int ScanSpan => BatchSize * 10;

        public Action<int> WalkBatchCommitted { get; }

        public CancellationToken Token { get; }

        public Task OpenAsync()
        {
            return Connection.OpenAsync(Token);
        }

        public void Log(string message)
        {
            log("Archive Keys upgrade: " + message);
            sinceProgress.Restart();
        }

        public void Progress(string message)
        {
            if (sinceProgress.Elapsed < progressInterval)
            {
                return;
            }

            Log(message);
        }

        public async Task<int> ExecuteAsync(string sql, params NpgsqlParameter[] parameters)
        {
            await using var command = Command(sql, parameters);

            return await command.ExecuteNonQueryAsync(Token).ConfigureAwait(false);
        }

        public async Task<T> ScalarAsync<T>(string sql, params NpgsqlParameter[] parameters)
        {
            await using var command = Command(sql, parameters);
            var value = await command.ExecuteScalarAsync(Token).ConfigureAwait(false);

            return value is null or DBNull
                ? default
                : (T)Convert.ChangeType(value, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
        }

        public async Task<List<T>> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> map,
            params NpgsqlParameter[] parameters)
        {
            await using var command = Command(sql, parameters);
            await using var reader = await command.ExecuteReaderAsync(Token).ConfigureAwait(false);
            var rows = new List<T>();

            while (await reader.ReadAsync(Token).ConfigureAwait(false))
            {
                rows.Add(map(reader));
            }

            return rows;
        }

        public async ValueTask DisposeAsync()
        {
            await Connection.DisposeAsync().ConfigureAwait(false);
            await DbContext.DisposeAsync().ConfigureAwait(false);
        }

        private NpgsqlCommand Command(string sql, NpgsqlParameter[] parameters)
        {
            var command = new NpgsqlCommand(sql, Connection) { CommandTimeout = 0 };
            command.Parameters.AddRange(parameters);

            return command;
        }
    }
}