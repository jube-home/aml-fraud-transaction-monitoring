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
    using Jube.Data.Seeding;
    using DynamicEnvironment;
    using FluentMigrator;

    [Migration(2026111734000000)]
    public class SeedSupervisorAndAnalystUsers(DynamicEnvironment dynamicEnvironment) : Migration
    {
        public const string SupervisorName = "Supervisor";
        public const string AnalystName = "Analyst";
        public const string SupervisorRole = "Process Supervisor";
        public const string AnalystRole = "Process Analyst";

        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Seed(SupervisorName, SupervisorRole,
                "p.\"PermissionSpecificationId\" NOT IN (81, 85, 86)");

            Seed(AnalystName, AnalystRole,
                "p.\"PermissionSpecificationId\" IN (1, 37, 68, 77, 83)");

            Execute.Sql(SeedAnchors.Done(nameof(SeedSupervisorAndAnalystUsers)));
        }

        public override void Down()
        {
        }

        private void Seed(string userName, string roleName, string permissionFilter)
        {
            var hash = HashPassword.Argon2(HashPassword.CreateSecurePassword(48), dynamicEnvironment.AppSettings("PasswordHashingKey"))
                .Replace("'", "''");

            Execute.Sql($"""
                        DO $seed$
                        DECLARE
                            v_admin_role_id integer := pg_temp.seed_role_id();
                            v_role_id integer;
                            v_role uuid;
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := now() at time zone 'utc';
                        BEGIN
                            IF pg_temp.seed_skip('{SeedAnchors.Key(nameof(SeedSupervisorAndAnalystUsers))}') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "UserRegistry" WHERE lower("Name") = lower('{userName}') AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            IF v_admin_role_id IS NULL OR v_tenant IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('{SeedAnchors.Key(nameof(SeedSupervisorAndAnalystUsers))}', 'The Administrator role of the resolved tenant could not be resolved.');
                                RETURN;
                            END IF;

                            SELECT r."Id", r."Guid" INTO v_role_id, v_role FROM "RoleRegistry" r WHERE r."Name" = '{roleName}' AND r."TenantRegistryId" = v_tenant AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

                            IF v_role_id IS NULL THEN
                                v_role := pg_temp.seed_guid('RoleRegistry', v_tenant || '/{roleName}');

                                INSERT INTO "RoleRegistry" ("Name", "CreatedDate", "CreatedUser", "Active", "Deleted", "Version", "TenantRegistryId", "Guid")
                                VALUES ('{roleName}', v_now, 'Administrator', 1, 0, 1, v_tenant, v_role)
                                RETURNING "Id" INTO v_role_id;

                                INSERT INTO "RoleRegistryPermission" ("Guid", "PermissionSpecificationId", "RoleRegistryId", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version")
                                SELECT pg_temp.seed_guid('RoleRegistryPermission', v_role::text || '/' || p."PermissionSpecificationId"), p."PermissionSpecificationId", v_role_id, 1, v_now, 'Administrator', 0, 1
                                FROM "RoleRegistryPermission" p
                                WHERE p."RoleRegistryId" = v_admin_role_id AND coalesce(p."Deleted", 0) = 0 AND {permissionFilter};
                            END IF;

                            INSERT INTO "UserRegistry" ("Name", "Email", "Password", "PasswordExpiryDate", "PasswordCreatedDate", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "RoleRegistryGuid")
                            VALUES ('{userName}', 'sink@jube.io', '{hash}', v_now, v_now, 1, v_now, 'Administrator', 0, 1, pg_temp.seed_guid('UserRegistry', '{userName}'), v_role);

                            IF NOT EXISTS (SELECT 1 FROM "UserInTenant" WHERE "User" = '{userName}' AND "TenantRegistryId" = v_tenant) THEN
                                INSERT INTO "UserInTenant" ("User", "TenantRegistryId", "SwitchedUser", "SwitchedDate")
                                VALUES ('{userName}', v_tenant, '{userName}', v_now);
                            END IF;
                        END
                        $seed$;
                        """);
        }
    }
}
