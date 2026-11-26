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

namespace Jube.Migrations.Branches.VueVapor
{
    using System.Collections.Generic;
    using Data.Security;
    using DynamicEnvironment;
    using FluentMigrator;

    [Migration(2026112322000000)]
    public class NeutraliseSeededDemonstrationUserPasswords(DynamicEnvironment dynamicEnvironment) : Migration
    {
        private static readonly string[] userNames = ["Reviewer", "Supervisor", "Analyst"];

        public override void Up()
        {
            var key = dynamicEnvironment.AppSettings("PasswordHashingKey");

            Execute.WithConnection((connection, transaction) =>
            {
                var seeded = new List<(int Id, string Hash)>();

                foreach (var userName in userNames)
                {
                    using var select = connection.CreateCommand();
                    select.Transaction = transaction;
                    select.CommandText = "SELECT \"Id\", \"Password\" FROM \"UserRegistry\" WHERE \"Name\" = @name";

                    var name = select.CreateParameter();
                    name.ParameterName = "name";
                    name.Value = userName;
                    select.Parameters.Add(name);

                    using var reader = select.ExecuteReader();

                    while (reader.Read())
                    {
                        if (reader.IsDBNull(1))
                        {
                            continue;
                        }

                        var hash = reader.GetString(1);

                        if (HashPassword.Verify(hash, userName, key))
                        {
                            seeded.Add((reader.GetInt32(0), hash));
                        }
                    }
                }

                foreach (var (id, hash) in seeded)
                {
                    using var update = connection.CreateCommand();
                    update.Transaction = transaction;
                    update.CommandText = """
                                         UPDATE "UserRegistry"
                                         SET "Password" = @replacement, "PasswordExpiryDate" = now() at time zone 'utc', "PasswordCreatedDate" = now() at time zone 'utc'
                                         WHERE "Id" = @id AND "Password" = @hash
                                         """;

                    var replacement = update.CreateParameter();
                    replacement.ParameterName = "replacement";
                    replacement.Value = HashPassword.Argon2(HashPassword.CreateSecurePassword(48), key);
                    update.Parameters.Add(replacement);

                    var idParameter = update.CreateParameter();
                    idParameter.ParameterName = "id";
                    idParameter.Value = id;
                    update.Parameters.Add(idParameter);

                    var hashParameter = update.CreateParameter();
                    hashParameter.ParameterName = "hash";
                    hashParameter.Value = hash;
                    update.Parameters.Add(hashParameter);

                    update.ExecuteNonQuery();
                }
            });
        }

        public override void Down()
        {
        }
    }
}
