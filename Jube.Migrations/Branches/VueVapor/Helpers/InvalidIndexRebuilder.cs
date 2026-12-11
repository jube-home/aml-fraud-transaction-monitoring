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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Data;

    public static class InvalidIndexRebuilder
    {
        public static void Rebuild(IDbConnection connection, IEnumerable<string> indexNames, Action<string> announce)
        {
            foreach (var name in indexNames)
            {
                if (!IsInvalid(connection, name))
                {
                    continue;
                }

                announce($"{name} was left invalid by an earlier attempt and is being rebuilt.");

                using var reindex = connection.CreateCommand();
                reindex.CommandTimeout = 0;
                reindex.CommandText = $"REINDEX INDEX CONCURRENTLY \"{name}\"";
                reindex.ExecuteNonQuery();
            }
        }

        private static bool IsInvalid(IDbConnection connection, string name)
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                                  SELECT NOT i.indisvalid
                                  FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
                                  WHERE c.relname = @name AND c.relnamespace = current_schema()::regnamespace
                                  """;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "name";
            parameter.Value = name;
            command.Parameters.Add(parameter);

            return command.ExecuteScalar() is true;
        }
    }
}
