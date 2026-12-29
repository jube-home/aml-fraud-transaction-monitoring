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

namespace Jube.Migrations.Branches.ModelTestRequest
{
    using Announcements;
    using FluentMigrator;
    using VueVapor.Helpers;

    [Migration(2026122912000000)]
    public class AddModelTestRequestPermission : AnnouncedMigration
    {
        public override void Up()
        {
            Insert.IntoTable("PermissionSpecification").Row(new
            {
                Id = PermissionData.ModelTestRequestPermissionId, Name = PermissionData.ModelTestRequestName
            });
            Execute.Sql(PermissionData.BuildAdministratorGrantSql(PermissionData.ModelTestRequestPermissionId));
            Execute.Sql($"""
                         INSERT INTO "DefaultRoleRegistryPermission" ("DefaultRoleRegistryId", "PermissionSpecificationId", "CreatedDate", "CreatedUser", "Deleted")
                         SELECT r."Id", {PermissionData.ModelTestRequestPermissionId}, now() at time zone 'utc', 'Administrator', 0
                         FROM "DefaultRoleRegistry" r
                         WHERE r."Key" IN ('ProcessReviewer', 'ProcessSupervisor');
                         """);
        }

        public override void Down()
        {
        }
    }
}