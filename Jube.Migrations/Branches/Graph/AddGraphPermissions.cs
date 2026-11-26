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

namespace Jube.Migrations.Branches.Graph
{
    using FluentMigrator;

    [Migration(20263108330000)]
    public class AddGraphPermissions : Migration
    {
        public override void Up()
        {
            Insert.IntoTable("PermissionSpecification").Row(new
            {
                Id = 49,
                Name = "View Graph"
            });

            Insert.IntoTable("PermissionSpecification").Row(new
            {
                Id = 50,
                Name = "Author Graph"
            });

            Insert.IntoTable("PermissionSpecification").Row(new
            {
                Id = 51,
                Name = "Resolve Graph Entities and Patterns"
            });

            foreach (var permission in new[] { 49, 50, 51 })
            {
                Execute.Sql($"""
                            INSERT INTO public."RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "CreatedDate", "CreatedUser", "Version", "Guid")
                            SELECT r."Id", {permission}, 1, now() at time zone 'utc', 'Administrator', 1,
                                   md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM public."TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {permission})::uuid
                            FROM public."RoleRegistry" r
                            WHERE r."Name" = 'Administrator' AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                              AND NOT EXISTS (SELECT 1 FROM public."RoleRegistryPermission" x WHERE x."RoleRegistryId" = r."Id"
                                  AND x."PermissionSpecificationId" = {permission} AND (x."Deleted" = 0 OR x."Deleted" IS NULL));
                            """);
            }
        }

        public override void Down()
        {
        }
    }
}
