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

namespace Jube.Migrations.Branches.ExecutiveDashboards
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026111793000001)]
    public class AttachCaseWorkflowDashboardToExampleWorkflow : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql("""
                        UPDATE "CaseWorkflow" w SET "VisualisationRegistryGuid" = d."Guid", "EnableVisualisation" = 1
                        FROM "VisualisationRegistry" d
                        WHERE w."Id" = pg_temp.seed_workflow_id()
                          AND d."Guid" = pg_temp.seed_guid('VisualisationRegistry', 'Case: Workflow Dashboard') AND coalesce(d."Deleted", 0) = 0
                          AND pg_temp.seed_is_as_seeded('CaseWorkflow', w."Guid")
                          AND (w."VisualisationRegistryGuid" IS NULL
                               OR w."VisualisationRegistryGuid" IN (SELECT e."Guid" FROM "VisualisationRegistry" e
                                                                    WHERE e."Name" = 'ExampleEmbeddedVisualisation'
                                                                      AND e."TenantRegistryId" = pg_temp.seed_tenant()
                                                                      AND coalesce(e."Deleted", 0) = 0));
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(AttachCaseWorkflowDashboardToExampleWorkflow)));
        }

        public override void Down()
        {
        }
    }
}
