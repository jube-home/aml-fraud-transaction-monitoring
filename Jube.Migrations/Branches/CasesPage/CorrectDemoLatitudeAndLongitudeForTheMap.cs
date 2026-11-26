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

namespace Jube.Migrations.Branches.CasesPage
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(20263108090000)]
    public class CorrectDemoLatitudeAndLongitudeForTheMap : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql("""
                        DO $seed$
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:CorrectDemoLatitudeAndLongitudeForTheMap') THEN
                                RETURN;
                            END IF;

                            CREATE TEMP TABLE seed_corrected ON COMMIT DROP AS
                            SELECT f."Id", f."EntityAnalysisModelId", m."TenantRegistryId"
                            FROM "EntityAnalysisModelRequestXpath" f
                            JOIN "EntityAnalysisModel" m ON m."Id" = f."EntityAnalysisModelId" AND coalesce(m."Deleted", 0) = 0
                                AND m."Guid" IN (pg_temp.seed_example_guid(), pg_temp.seed_copy_guid())
                            WHERE f."XPath" = '$.' || f."Name"
                              AND ((f."Name" = 'AccountLatitude' AND f."DataTypeId" = 7)
                                OR (f."Name" = 'AccountLongitude' AND f."DataTypeId" = 6))
                              AND coalesce(f."Deleted", 0) = 0
                              AND pg_temp.seed_is_as_seeded('EntityAnalysisModelRequestXpath', f."Guid");

                            UPDATE "EntityAnalysisModelRequestXpath" f
                            SET "DataTypeId" = CASE f."Name" WHEN 'AccountLatitude' THEN 6 ELSE 7 END
                            FROM seed_corrected c
                            WHERE f."Id" = c."Id";

                            UPDATE "EntityAnalysisModelRequestXpathVersion" v
                            SET "DataTypeId" = CASE v."Name" WHEN 'AccountLatitude' THEN 6 ELSE 7 END
                            FROM seed_corrected c
                            WHERE v."EntityAnalysisModelRequestXpathId" = c."Id"
                              AND v."Name" IN ('AccountLatitude', 'AccountLongitude');

                            INSERT INTO "EntityAnalysisModelSynchronisationSchedule"
                                ("CreatedDate", "ScheduleDate", "TenantRegistryId", "CreatedUser", "EntityAnalysisModelId")
                            SELECT DISTINCT now() at time zone 'utc', now() at time zone 'utc', c."TenantRegistryId", 'Administrator',
                                   c."EntityAnalysisModelId"
                            FROM seed_corrected c
                            WHERE c."TenantRegistryId" IS NOT NULL;

                            INSERT INTO "CaseWorkflowXPath"
                                ("CaseWorkflowId", "Name", "XPath", "Active", "CreatedDate", "CreatedUser", "Version", "Guid",
                                 "BoldLineFormatForeColor", "BoldLineFormatBackColor",
                                 "ConditionalFormatForeColor", "ConditionalFormatBackColor")
                            SELECT w."Id", n."Name", 'payload.' || n."Name", 1, now() at time zone 'utc', 'Administrator', 1,
                                   md5('jube-seed:CaseWorkflowXPath:' || m."Guid" || '/' || lower(w."Name") || '/' || n."Name")::uuid,
                                   '#000000', '#ffffff', '#000000', '#ffffff'
                            FROM "CaseWorkflow" w
                            JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId" AND coalesce(m."Deleted", 0) = 0
                                AND m."Guid" IN (pg_temp.seed_example_guid(), pg_temp.seed_copy_guid())
                            CROSS JOIN (VALUES ('AccountLatitude'), ('AccountLongitude')) AS n("Name")
                            WHERE coalesce(w."Deleted", 0) = 0
                              AND w."Id" = pg_temp.seed_workflow_id()
                              AND EXISTS (SELECT 1
                                          FROM "EntityAnalysisModelRequestXpath" f
                                          WHERE f."EntityAnalysisModelId" = m."Id"
                                            AND f."Name" = n."Name"
                                            AND f."XPath" = '$.' || n."Name"
                                            AND coalesce(f."Deleted", 0) = 0)
                              AND NOT EXISTS (SELECT 1
                                              FROM "CaseWorkflowXPath" x
                                              WHERE x."CaseWorkflowId" = w."Id"
                                                AND x."XPath" = 'payload.' || n."Name"
                                                AND coalesce(x."Deleted", 0) = 0);

                            INSERT INTO "CaseWorkflowXPathRole"
                                ("RoleRegistryGuid", "CaseWorkflowXPathGuid", "Guid", "CreatedDate", "CreatedUser", "Version")
                            SELECT pg_temp.seed_role_guid(), x."Guid",
                                   pg_temp.seed_guid('CaseWorkflowXPathRole', x."Guid"::text || '/Administrator'),
                                   now() at time zone 'utc', 'Administrator', 1
                            FROM "CaseWorkflowXPath" x
                            JOIN seed_mark k ON k.table_name = 'CaseWorkflowXPath' AND x."Id" > k.max_id
                            WHERE pg_temp.seed_role_guid() IS NOT NULL
                              AND NOT EXISTS (SELECT 1
                                              FROM "CaseWorkflowXPathRole" own
                                              WHERE own."CaseWorkflowXPathGuid" = x."Guid"
                                                AND own."RoleRegistryGuid" = pg_temp.seed_role_guid()
                                                AND coalesce(own."Deleted", 0) = 0);
                        END
                        $seed$;
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(CorrectDemoLatitudeAndLongitudeForTheMap)));
        }

        public override void Down()
        {
        }
    }
}