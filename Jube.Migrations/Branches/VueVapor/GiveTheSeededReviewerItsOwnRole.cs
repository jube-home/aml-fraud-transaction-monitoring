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
    using Jube.Data.Seeding;
    using Jube.Migrations.Branches.Process;
    using FluentMigrator;

    [Migration(2026112416000000)]
    public class GiveTheSeededReviewerItsOwnRole : Migration
    {
        public static string Sql => SeedAnchors.Sql + "\n" + Block;

        private static string Block => $"""
                        DO $repoint$
                        DECLARE
                            v_user_id integer;
                            v_user_role uuid;
                            v_user_version integer;
                            v_admin_role uuid;
                            v_tenant integer;
                            v_admin_role_id integer;
                            v_role_id integer;
                            v_role uuid;
                            v_role_name text;
                            v_now timestamp := now() at time zone 'utc';
                        BEGIN
                            SELECT u."Id", u."RoleRegistryGuid", u."Version" INTO v_user_id, v_user_role, v_user_version
                            FROM "UserRegistry" u
                            WHERE lower(u."Name") = lower('{SeedReviewerUser.ReviewerName}') AND coalesce(u."Deleted", 0) = 0
                            ORDER BY u."Id" LIMIT 1;

                            IF v_user_id IS NULL OR coalesce(v_user_version, 1) <> 1 THEN
                                RETURN;
                            END IF;

                            SELECT a."RoleRegistryGuid" INTO v_admin_role FROM "UserRegistry" a
                            WHERE lower(a."Name") = 'administrator' AND coalesce(a."Deleted", 0) = 0
                            ORDER BY a."Id" LIMIT 1;

                            IF v_admin_role IS NULL THEN
                                RETURN;
                            END IF;

                            SELECT r."Id", r."TenantRegistryId" INTO v_admin_role_id, v_tenant FROM "RoleRegistry" r
                            WHERE r."Guid" = v_admin_role AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

                            IF v_admin_role_id IS NULL THEN
                                RETURN;
                            END IF;

                            IF v_user_role = v_admin_role THEN
                                SELECT r."Id", r."Guid" INTO v_role_id, v_role FROM "RoleRegistry" r
                                WHERE r."Name" = '{SeedReviewerUser.ReviewerRole}' AND r."TenantRegistryId" = v_tenant AND coalesce(r."Deleted", 0) = 0
                                ORDER BY r."Id" LIMIT 1;

                                IF v_role_id IS NULL THEN
                                    v_role := pg_temp.seed_guid('RoleRegistry', v_tenant || '/{SeedReviewerUser.ReviewerRole}');

                                    INSERT INTO "RoleRegistry" ("Name", "CreatedDate", "CreatedUser", "Active", "Deleted", "Version", "TenantRegistryId", "Guid")
                                    VALUES ('{SeedReviewerUser.ReviewerRole}', v_now, 'Administrator', 1, 0, 1, v_tenant, v_role)
                                    RETURNING "Id" INTO v_role_id;
                                END IF;

                                UPDATE "UserRegistry" SET "RoleRegistryGuid" = v_role WHERE "Id" = v_user_id AND "RoleRegistryGuid" = v_admin_role;
                            ELSE
                                v_role := v_user_role;

                                SELECT r."Id", r."Name" INTO v_role_id, v_role_name FROM "RoleRegistry" r
                                WHERE r."Guid" = v_role AND r."TenantRegistryId" = v_tenant AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

                                IF v_role_id IS NULL OR v_role_name <> '{SeedReviewerUser.ReviewerRole}' THEN
                                    RETURN;
                                END IF;
                            END IF;

                            INSERT INTO "RoleRegistryPermission" ("Guid", "PermissionSpecificationId", "RoleRegistryId", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('RoleRegistryPermission', v_role::text || '/' || p."PermissionSpecificationId"), p."PermissionSpecificationId", v_role_id, 1, v_now, 'Administrator', 0, 1
                            FROM "RoleRegistryPermission" p
                            WHERE p."RoleRegistryId" = v_admin_role_id AND coalesce(p."Deleted", 0) = 0
                              AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" x WHERE x."RoleRegistryId" = v_role_id AND x."PermissionSpecificationId" = p."PermissionSpecificationId");
                        END
                        $repoint$;
                        """;

        public override void Up()
        {
            Execute.Sql(Sql);
        }

        public override void Down()
        {
        }
    }
}
