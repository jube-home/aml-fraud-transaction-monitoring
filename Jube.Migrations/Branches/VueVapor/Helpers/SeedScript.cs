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
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using Jube.Data.Seeding;

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class SeedScript
    {
        public const string PasswordHashToken = "{PasswordHash}";

        public static string Read(string name)
        {
            var resource = $"Jube.Migrations.Branches.VueVapor.Seeds.{name}.sql";

            using var stream = typeof(SeedScript).Assembly.GetManifestResourceStream(resource)
                               ?? throw new FileNotFoundException(resource);
            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }

        public static string Compose(string sql)
        {
            return SeedAnchors.Sql + "\n" + sql;
        }

        public static string ComposeProvisioningDefaultVisualisations(string sql)
        {
            return SeedAnchors.Sql + "\n" + DefaultProvisionSql.Visualisation + "\n" + sql;
        }

        public static string ComposeProvisioningDefaultProcesses(string sql)
        {
            return SeedAnchors.Sql + "\n" + DefaultProvisionSql.Process + "\n" + sql;
        }

        public static string ComposeProvisioningDefaultRoles(string sql)
        {
            return SeedAnchors.Sql + "\n" + DefaultProvisionSql.Role + "\n" + sql;
        }

        public static string ExampleModel()
        {
            return Compose(ExampleModelDefinition.Sql + "\nSELECT pg_temp.seed_bring_in();\n" +
                           SeedAnchors.Done("EnsureExampleModel"));
        }

        public static void Run(Migration migration, string name)
        {
            migration.Execute.Sql(Compose(Read(name)));
        }

        public static void RunProvisioningDefaultVisualisations(Migration migration, string name)
        {
            migration.Execute.Sql(ComposeProvisioningDefaultVisualisations(Read(name)));
        }

        public static void RunProvisioningDefaultProcesses(Migration migration, string name)
        {
            migration.Execute.Sql(ComposeProvisioningDefaultProcesses(Read(name)));
        }

        public static void RunProvisioningDefaultRoles(Migration migration, string name)
        {
            migration.Execute.Sql(ComposeProvisioningDefaultRoles(Read(name)));
        }

        public static void RunWithPasswordHashes(Migration migration, string name, Func<string> passwordHash)
        {
            var parts = Read(name).Split(PasswordHashToken);

            migration.Execute.WithConnection((connection, transaction) =>
            {
                var sql = new StringBuilder(parts[0]);

                foreach (var part in parts.Skip(1))
                {
                    sql.Append(passwordHash().Replace("'", "''")).Append(part);
                }

                Execute(connection, transaction, Compose(sql.ToString()), 30);
            });
        }

        public static void RunWithoutTimeout(Migration migration, string name)
        {
            var sql = Compose(Read(name));

            migration.Execute.WithConnection((connection, transaction) => Execute(connection, transaction, sql, 0));
        }

        private static void Execute(IDbConnection connection, IDbTransaction transaction, string sql, int timeout)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = timeout;
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
    }
}