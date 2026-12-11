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
using System.Runtime.CompilerServices;
using Jube.App.Code;
using Jube.Data.Schema;
using Jube.Data.Schema.Exceptions;
using Npgsql;

namespace Jube.Test.Infrastructure
{
    public static class ApplicationSchemaOfTestDatabase
    {
        private const string Variable = "JubeTestConnectionString";

        [ModuleInitializer]
        internal static void Publish()
        {
            var connectionString = Environment.GetEnvironmentVariable(Variable);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return;
            }

            try
            {
                ApplicationSchema.Name = ApplicationSchemaStartup.Resolve(connectionString).Schema;
            }
            catch (Exception ex) when (ex is NpgsqlException or ArgumentException or ApplicationSchemaStateException)
            {
                Console.Error.WriteLine(
                    $"The application schema of the test database could not be read ({ex.GetType().Name}).");
            }
        }
    }
}
