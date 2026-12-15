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
using System.Data.Common;
using System.Linq;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.DataProvider.PostgreSQL;
using Npgsql;

namespace Jube.Test.Schema.PocoSchema.Probe
{
    public sealed class ProbeDatabase : IDisposable
    {
        public const string Schema = "pocoprobes1";

        private readonly NpgsqlConnection admin;

        public ProbeDatabase()
        {
            admin = new NpgsqlConnection(ConnectionString);

            admin.Open();

            Execute($"DROP SCHEMA IF EXISTS {Schema} CASCADE");
            Execute($"CREATE SCHEMA {Schema}");
            Execute(
                $"CREATE TABLE {Schema}.\"Probe\" (\"Id\" integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY, \"Name\" varchar(255) NOT NULL, \"Note\" text, \"Amount\" double precision, \"CreatedDate\" timestamp without time zone NOT NULL DEFAULT (now() at time zone 'UTC'), \"RowGuid\" uuid NOT NULL, \"Flag\" smallint NOT NULL DEFAULT 0, \"Payload\" jsonb)");
        }

        public static string ConnectionString { get; } =
            Environment.GetEnvironmentVariable("JubeTestConnectionString") ?? string.Empty;

        public void Execute(string sql)
        {
            using var command = admin.CreateCommand();

            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        public static DataConnection Open(List<string> log)
        {
            var options = new DataOptions()
                .UseConnectionFactory(PostgreSQLTools.GetDataProvider(PostgreSQLVersion.v95),
                    _ => new NpgsqlConnection(ConnectionString))
                .WithOptions<PostgreSQLOptions>(o => o with { NormalizeTimestampData = false })
                .UseTracing(System.Diagnostics.TraceLevel.Verbose, info =>
                {
                    if (info.TraceInfoStep != TraceInfoStep.BeforeExecute)
                    {
                        return;
                    }

                    var parameters = info.Command == null
                        ? string.Empty
                        : string.Join("; ", info.Command.Parameters.Cast<DbParameter>().Select(p =>
                            $"{p.ParameterName}:{(p is NpgsqlParameter n ? n.NpgsqlDbType.ToString() : p.DbType.ToString())}"));

                    var sql = info.SqlText.Split('\n').Where(l => !l.StartsWith("DECLARE", StringComparison.Ordinal) &&
                                                                  !l.StartsWith("SET ", StringComparison.Ordinal))
                        .ToList();

                    log.Add(string.Join("\n", sql).Trim() + "\nPARAMS " + parameters);
                });

            return new DataConnection(options);
        }

        public void Dispose()
        {
            Execute($"DROP SCHEMA IF EXISTS {Schema} CASCADE");

            admin.Dispose();
        }
    }
}