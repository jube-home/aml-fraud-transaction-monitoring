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
using System.Collections.Generic;
using log4net;
using Npgsql;

namespace Jube.Migrations.Maintenance
{
    public static class UnanalysedTableAnalyser
    {
        private const string FindSql = """
                                       SELECT s.relname
                                       FROM pg_stat_user_tables s
                                       WHERE s.schemaname = current_schema()
                                         AND s.last_analyze IS NULL
                                         AND s.last_autoanalyze IS NULL
                                       ORDER BY s.relname
                                       """;

        public static int Run(string connectionString, ILog log)
        {
            try
            {
                using var connection = new NpgsqlConnection(connectionString);
                connection.Open();

                var tables = new List<string>();

                using (var find = new NpgsqlCommand(FindSql, connection))
                using (var reader = find.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tables.Add(reader.GetString(0));
                    }
                }

                var analysed = 0;

                foreach (var table in tables)
                {
                    try
                    {
                        using var analyse = new NpgsqlCommand($"ANALYZE \"{table.Replace("\"", "\"\"")}\"", connection);
                        analyse.ExecuteNonQuery();
                        analysed++;
                    }
                    catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
                    {
                        log.Warn($"UnanalysedTableAnalyser: {table} could not be analysed ({ex.GetType().Name}).");
                    }
                }

                return analysed;
            }
            catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
            {
                log.Warn($"UnanalysedTableAnalyser: the tables could not be listed ({ex.GetType().Name}).");

                return 0;
            }
        }
    }
}
