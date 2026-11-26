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
    using FluentMigrator;

    [Migration(2026111712000000)]
    public class AddProcessPermissions : Migration
    {
        public const int AuthorDefinitionsId = 81;
        public const int StartProcessesId = 82;
        public const int CompleteTasksId = 83;
        public const int AdministerIncidentsId = 84;
        public const int AdministerHooksId = 85;

        private static readonly (int Id, string Name)[] permissions =
        [
            (AuthorDefinitionsId, "Author Process Definitions"),
            (StartProcessesId, "Start Processes"),
            (CompleteTasksId, "Complete Process Tasks"),
            (AdministerIncidentsId, "Administer Process Incidents"),
            (AdministerHooksId, "Administer Process Hooks")
        ];

        public override void Up()
        {
            foreach (var (id, name) in permissions)
            {
                Insert.IntoTable("PermissionSpecification").Row(new { Id = id, Name = name });

                Execute.Sql($"""
                            INSERT INTO public."RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "CreatedDate", "CreatedUser", "Version", "Guid")
                            SELECT r."Id", {id}, 1, now() at time zone 'utc', 'Administrator', 1,
                                   md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM public."TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {id})::uuid
                            FROM public."RoleRegistry" r
                            WHERE r."Name" = 'Administrator' AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                              AND NOT EXISTS (SELECT 1 FROM public."RoleRegistryPermission" x WHERE x."RoleRegistryId" = r."Id"
                                  AND x."PermissionSpecificationId" = {id} AND (x."Deleted" = 0 OR x."Deleted" IS NULL));
                            """);
            }
        }

        public override void Down()
        {
        }
    }
}
