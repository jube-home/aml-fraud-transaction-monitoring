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

using System.Threading;
using System.Threading.Tasks;
using Jube.Migrations.Upgrade.Interfaces;
using Npgsql;

namespace Jube.Migrations.Upgrade
{
    public sealed class AppliedMigrationVersionReader(string connectionString) : IAppliedMigrationVersionReader
    {
        private const string Sql = "select exists (select 1 from \"VersionInfo\" where \"Version\" = @version)";

        public async Task<bool> HoldsAsync(long version, CancellationToken token)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(token).ConfigureAwait(false);

                await using var command = new NpgsqlCommand(Sql, connection);
                command.Parameters.AddWithValue("version", version);

                return await command.ExecuteScalarAsync(token).ConfigureAwait(false) is true;
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                return false;
            }
        }
    }
}
