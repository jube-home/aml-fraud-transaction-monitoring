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
    using Jube.Data.Seeding;

    [Migration(2026112214400000)]
    public class GrantProcessRolesTheExampleCaseWorkflow : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            GrantWorkflow(SeedSupervisorAndAnalystUsers.SupervisorRole);
            GrantWorkflow(SeedSupervisorAndAnalystUsers.AnalystRole);

            foreach (var part in new[] { "Status", "Display", "Action", "Form", "Macro", "XPath", "Filter" })
            {
                GrantPart(SeedSupervisorAndAnalystUsers.SupervisorRole, part);
                GrantPart(SeedSupervisorAndAnalystUsers.AnalystRole, part);
            }

            Execute.Sql(SeedAnchors.Done(nameof(GrantProcessRolesTheExampleCaseWorkflow)));
        }

        public override void Down()
        {
        }

        private void GrantWorkflow(string roleName)
        {
            Execute.Sql($"""
                        INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                        SELECT pg_temp.seed_model_key('CaseWorkflowRole', w."Name" || '/{roleName}'), w."Guid", r."Guid", now() at time zone 'utc', 'Administrator', 0, 1
                        FROM "CaseWorkflow" w
                        JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
                        JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = '{roleName}' AND coalesce(r."Deleted", 0) = 0
                        WHERE w."Id" = pg_temp.seed_workflow_id() AND coalesce(w."Deleted", 0) = 0
                          AND NOT EXISTS (SELECT 1 FROM "CaseWorkflowRole" e WHERE e."CaseWorkflowGuid" = w."Guid" AND e."RoleRegistryGuid" = r."Guid" AND coalesce(e."Deleted", 0) = 0);
                        """);
        }

        private void GrantPart(string roleName, string part)
        {
            Execute.Sql($"""
                        INSERT INTO "CaseWorkflow{part}Role" ("Guid", "CaseWorkflow{part}Guid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                        SELECT pg_temp.seed_guid('CaseWorkflow{part}Role', pg_temp.seed_natural('CaseWorkflow{part}', p."Guid") || '/{roleName}'), p."Guid", r."Guid", now() at time zone 'utc', 'Administrator', 0, 1
                        FROM "CaseWorkflow" w
                        JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
                        JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = '{roleName}' AND coalesce(r."Deleted", 0) = 0
                        JOIN "CaseWorkflow{part}" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
                        JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND coalesce(a."Deleted", 0) = 0
                        JOIN "CaseWorkflow{part}Role" g ON g."CaseWorkflow{part}Guid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND coalesce(g."Deleted", 0) = 0
                        WHERE w."Id" = pg_temp.seed_workflow_id() AND coalesce(w."Deleted", 0) = 0
                          AND NOT EXISTS (SELECT 1 FROM "CaseWorkflow{part}Role" e WHERE e."CaseWorkflow{part}Guid" = p."Guid" AND e."RoleRegistryGuid" = r."Guid" AND coalesce(e."Deleted", 0) = 0);
                        """);
        }
    }
}
