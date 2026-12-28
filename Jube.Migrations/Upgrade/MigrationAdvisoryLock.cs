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
using log4net;
using Npgsql;

namespace Jube.Migrations.Upgrade
{
    public sealed class MigrationAdvisoryLock : IDisposable
    {
        // codeql[cs/missed-using-statement]
        private readonly NpgsqlConnection connection;
        private readonly ILog log;

        private MigrationAdvisoryLock(NpgsqlConnection connection, ILog log)
        {
            this.connection = connection;
            this.log = log;
        }

        private static object Execute(NpgsqlConnection connection, string sql)
        {
            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("key", Key);

            return command.ExecuteScalar();
        }

        public const long Key = 0x4A7562654D696772;

        public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(2);

        public static MigrationAdvisoryLock Acquire(string connectionString, ILog log)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false, CommandTimeout = 0 };
            var connection = new NpgsqlConnection(builder.ConnectionString);

            try
            {
                connection.Open();

                if (Execute(connection, "select pg_try_advisory_lock(@key)") is true)
                {
                    return new MigrationAdvisoryLock(connection, log);
                }

                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        "Another node holds the migration lock and is migrating this database. This node waits until that migration has finished, then migrates whatever is left.");
                }

                while (Execute(connection, "select pg_try_advisory_lock(@key)") is not true)
                {
                    Thread.Sleep(RetryInterval);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info("The migration lock is free. This node continues with the migration.");
                }

                return new MigrationAdvisoryLock(connection, log);
            }
            catch
            {
                connection.Dispose();

                throw;
            }
        }

        public void Dispose()
        {
            try
            {
                Execute(connection, "select pg_advisory_unlock(@key)");
            }
            catch (Exception e) when (e is NpgsqlException or InvalidOperationException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"The migration lock could not be released explicitly ({e.GetType().Name}); closing the session releases it.");
                }
            }
            finally
            {
                connection.Dispose();
            }
        }
    }
}