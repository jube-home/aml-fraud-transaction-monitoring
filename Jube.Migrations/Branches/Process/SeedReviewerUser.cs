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

namespace Jube.Migrations.Branches.Process
{
    using Data.Security;
    using DynamicEnvironment;
    using FluentMigrator;

    [Migration(2026111730000000)]
    public class SeedReviewerUser(DynamicEnvironment dynamicEnvironment) : Migration
    {
        public const string ReviewerName = "Reviewer";

        public override void Up()
        {
            var hash = HashPassword.Argon2(ReviewerName, dynamicEnvironment.AppSettings("PasswordHashingKey"))
                .Replace("'", "''");

            Execute.Sql($"""
                        DO $seed$
                        DECLARE
                            v_role uuid;
                            v_tenant integer;
                            v_now timestamp := now() at time zone 'utc';
                        BEGIN
                            IF EXISTS (SELECT 1 FROM "UserRegistry" WHERE lower("Name") = lower('{ReviewerName}') AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            SELECT r."Guid" INTO v_role FROM "UserRegistry" u JOIN "RoleRegistry" r ON r."Guid" = u."RoleRegistryGuid" WHERE u."Name" = 'Administrator' AND coalesce(u."Deleted", 0) = 0 LIMIT 1;
                            SELECT "TenantRegistryId" INTO v_tenant FROM "UserInTenant" WHERE "User" = 'Administrator' ORDER BY "Id" LIMIT 1;

                            IF v_role IS NULL OR v_tenant IS NULL THEN
                                RETURN;
                            END IF;

                            INSERT INTO "UserRegistry" ("Name", "Email", "Password", "PasswordExpiryDate", "PasswordCreatedDate", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "RoleRegistryGuid")
                            VALUES ('{ReviewerName}', 'sink@jube.io', '{hash}', v_now, v_now, 1, v_now, 'Administrator', 0, 1, gen_random_uuid(), v_role);

                            IF NOT EXISTS (SELECT 1 FROM "UserInTenant" WHERE "User" = '{ReviewerName}' AND "TenantRegistryId" = v_tenant) THEN
                                INSERT INTO "UserInTenant" ("User", "TenantRegistryId", "SwitchedUser", "SwitchedDate")
                                VALUES ('{ReviewerName}', v_tenant, '{ReviewerName}', v_now);
                            END IF;
                        END
                        $seed$;
                        """);
        }

        public override void Down()
        {
        }
    }
}
