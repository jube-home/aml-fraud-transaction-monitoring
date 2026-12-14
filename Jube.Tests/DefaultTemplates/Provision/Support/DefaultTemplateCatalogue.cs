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
using System.IO;
using System.Threading.Tasks;
using Jube.Test.Infrastructure.Transient;
using Npgsql;

namespace Jube.Test.DefaultTemplates.Provision.Support
{
    internal static class DefaultTemplateCatalogue
    {
        public static readonly string[] TemplateTables =
        [
            "DefaultVisualisationRegistry",
            "DefaultVisualisationRegistryParameter",
            "DefaultVisualisationRegistryDatasource",
            "DefaultVisualisationRegistryDatasourceSeries",
            "DefaultProcessDefinition",
            "DefaultRoleRegistry",
            "DefaultRoleRegistryPermission",
            "DefaultWorkingCalendar",
            "DefaultWorkingCalendarDay"
        ];

        public static readonly string[] AllTables = [.. TemplateTables, "DefaultProvision"];

        public static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")) &&
                   !File.Exists(Path.Combine(directory.FullName, "Jube.slnx")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The solution root was not found.");
        }

        public static async Task<List<T>> ListAsync<T>(string connectionString, string sql,
            params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            var rows = new List<T>();

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows.Add(await reader.IsDBNullAsync(0) ? default! : (T)reader.GetValue(0));
            }

            return rows;
        }

        public static Task<List<string>> ColumnsAsync(string connectionString, string table)
        {
            return ListAsync<string>(connectionString,
                "SELECT column_name FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = @t ORDER BY ordinal_position",
                ("t", table));
        }

        public static async Task<bool> IsNullableAsync(string connectionString, string table, string column)
        {
            var rows = await ListAsync<string>(connectionString,
                "SELECT is_nullable FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = @t AND column_name = @c",
                ("t", table), ("c", column));

            return rows.Count == 1 && string.Equals(rows[0], "YES", StringComparison.Ordinal);
        }
    }
}
