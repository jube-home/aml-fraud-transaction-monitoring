/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Migrations.Maintenance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class UnanalysedTableAnalyserTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Table = "ZzUnanalysedTableProbe";

        private const string AnalysedTable = "ZzAnalysedTableProbe";

        public async Task InitializeAsync()
        {
            await ExecuteAsync($"DROP TABLE IF EXISTS public.\"{Table}\"; DROP TABLE IF EXISTS public.\"{AnalysedTable}\";");
        }

        public async Task DisposeAsync()
        {
            await ExecuteAsync($"DROP TABLE IF EXISTS public.\"{Table}\"; DROP TABLE IF EXISTS public.\"{AnalysedTable}\";");
        }

        private async Task ExecuteAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }

        private async Task<bool> HasStatisticsAsync(string table)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_user_tables WHERE relname = @t AND (last_analyze IS NOT NULL OR last_autoanalyze IS NOT NULL)",
                connection);
            command.Parameters.AddWithValue("t", table);

            return (long)(await command.ExecuteScalarAsync())! == 1;
        }

        private async Task<bool> WaitForStatisticsAsync(string table)
        {
            for (var attempt = 0; attempt < 40; attempt++)
            {
                if (await HasStatisticsAsync(table))
                {
                    return true;
                }

                await Task.Delay(250);
            }

            return false;
        }

        [Fact]
        public async Task ATableThatHasNeverBeenAnalysedIsAnalysedAndOneThatHasIsLeftAloneAsync()
        {
            await ExecuteAsync($"CREATE TABLE public.\"{Table}\" (\"Id\" integer, \"Name\" text); " +
                               $"INSERT INTO public.\"{Table}\" SELECT g, 'n' || g FROM generate_series(1, 3) g; " +
                               $"CREATE TABLE public.\"{AnalysedTable}\" (\"Id\" integer); ANALYZE public.\"{AnalysedTable}\";");

            await WaitForStatisticsAsync(AnalysedTable);

            (await HasStatisticsAsync(Table)).Should().BeFalse();

            var analysed = UnanalysedTableAnalyser.Run(fx.ConnectionString, TestLog.NoOp);

            analysed.Should().BeGreaterThan(0);
            (await WaitForStatisticsAsync(Table)).Should().BeTrue();
        }

        [Fact]
        public void AnUnreachableDatabaseIsReportedAsNothingAnalysedRatherThanThrowing()
        {
            UnanalysedTableAnalyser.Run("Host=127.0.0.1;Port=1;Database=none;Timeout=2", TestLog.NoOp).Should().Be(0);
        }
    }
}
