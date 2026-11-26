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

namespace Jube.Migrations.Branches.DemonstrationSeed
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026112214000000)]
    public class SeedDemonstrationSavedSearchesAndFormValidators : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            SeedSavedCaseSearches();
            SeedFormValidators();
            Execute.Sql(SeedAnchors.Done(nameof(SeedDemonstrationSavedSearchesAndFormValidators)));
        }

        public override void Down()
        {
        }

        private void SeedSavedCaseSearches()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationSavedSearchesAndFormValidators') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "CaseSearchFilter" e JOIN "CaseWorkflow" w ON w."Id" = e."CaseWorkflowId" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant)) THEN
                                RETURN;
                            END IF;

                            IF pg_temp.seed_workflow_id() IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationSavedSearchesAndFormValidators', 'The example case workflow of the target model could not be resolved.');
                                RETURN;
                            END IF;

                            INSERT INTO "CaseSearchFilter" ("Guid", "CaseWorkflowId", "Name", "FilterJson", "SelectJson", "SharedRoleRegistryGuid", "CreatedUser", "CreatedDate", "UpdatedUser", "UpdatedDate", "Version", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT '2ffe2a60-fe1a-4d32-a14d-1cf56065392b', pg_temp.seed_workflow_id(), 'Account ACC-S0019', '{"rules": [{"id": "CaseKeyValue", "type": "string", "field": "CaseKeyValue", "value": "ACC-S0019", "operator": "equal"}], "condition": "AND"}'::jsonb, '{"rules": [{"id": "CaseKeyValue", "type": "string", "field": "\"Case\".\"CaseKeyValue\"", "value": "ASC", "operator": "order"}], "condition": "AND"}'::jsonb, NULL, 'Administrator', v_now + (timestamp '2026-11-23T08:18:14.387824' - timestamp '2026-11-23T08:18:58'), NULL, NULL, 1, 0, NULL, NULL
                            WHERE pg_temp.seed_workflow_id() IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "CaseSearchFilter" e WHERE e."Guid" = '2ffe2a60-fe1a-4d32-a14d-1cf56065392b');

                            INSERT INTO "CaseSearchFilter" ("Guid", "CaseWorkflowId", "Name", "FilterJson", "SelectJson", "SharedRoleRegistryGuid", "CreatedUser", "CreatedDate", "UpdatedUser", "UpdatedDate", "Version", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT '0deb3c64-8e58-4597-9357-f4da0bb3503b', pg_temp.seed_workflow_id(), 'Account ACC-441', '{"rules": [{"id": "CaseKeyValue", "type": "string", "field": "CaseKeyValue", "value": "ACC-441", "operator": "equal"}], "condition": "AND"}'::jsonb, '{"rules": [{"id": "CaseKeyValue", "type": "string", "field": "\"Case\".\"CaseKeyValue\"", "value": "ASC", "operator": "order"}], "condition": "AND"}'::jsonb, NULL, 'Administrator', v_now + (timestamp '2026-11-23T08:18:14.423859' - timestamp '2026-11-23T08:18:58'), NULL, NULL, 1, 0, NULL, NULL
                            WHERE pg_temp.seed_workflow_id() IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "CaseSearchFilter" e WHERE e."Guid" = '0deb3c64-8e58-4597-9357-f4da0bb3503b');
                        END
                        $seed$;
                        """""");
        }

        private void SeedFormValidators()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationSavedSearchesAndFormValidators') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "CaseWorkflowFormValidator" e JOIN "CaseWorkflowForm" f ON f."Guid" = e."CaseWorkflowFormGuid" JOIN "CaseWorkflow" w ON w."Id" = f."CaseWorkflowId" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant)) THEN
                                RETURN;
                            END IF;

                            IF pg_temp.seed_workflow_id() IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationSavedSearchesAndFormValidators', 'The example case workflow of the target model could not be resolved.');
                                RETURN;
                            END IF;

                            IF (SELECT f."Guid" FROM "CaseWorkflowForm" f WHERE f."CaseWorkflowId" = pg_temp.seed_workflow_id() AND f."Name" = 'ExampleForm' AND coalesce(f."Deleted", 0) = 0 ORDER BY f."Id" LIMIT 1) IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationSavedSearchesAndFormValidators', 'The ExampleForm of the example case workflow could not be resolved.');
                                RETURN;
                            END IF;

                            INSERT INTO "CaseWorkflowFormValidator" ("Guid", "CaseWorkflowFormGuid", "Name", "FieldName", "KindId", "Argument1", "Argument2", "Sql", "Message", "Active", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedUser", "DeletedDate", "Version", "Description")
                            SELECT '992c62f3-4e3c-458e-bbba-e73fc8f11425', (SELECT f."Guid" FROM "CaseWorkflowForm" f WHERE f."CaseWorkflowId" = pg_temp.seed_workflow_id() AND f."Name" = 'ExampleForm' AND coalesce(f."Deleted", 0) = 0 ORDER BY f."Id" LIMIT 1), 'Example textbox is filled in', 'ExampleTextboxElement', 1, NULL, NULL, NULL, 'Please fill in the example textbox.', 1, v_now + (timestamp '2026-11-23T08:18:24.635387' - timestamp '2026-11-23T08:18:58'), 'Administrator', NULL, NULL, NULL, NULL, NULL, 1, 'Refuses the example form when the textbox is left empty.'
                            WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowFormValidator" e WHERE e."Guid" = '992c62f3-4e3c-458e-bbba-e73fc8f11425');

                            INSERT INTO "CaseWorkflowFormValidator" ("Guid", "CaseWorkflowFormGuid", "Name", "FieldName", "KindId", "Argument1", "Argument2", "Sql", "Message", "Active", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedUser", "DeletedDate", "Version", "Description")
                            SELECT 'fc210475-c63a-4d7e-8318-6aa01482237a', (SELECT f."Guid" FROM "CaseWorkflowForm" f WHERE f."CaseWorkflowId" = pg_temp.seed_workflow_id() AND f."Name" = 'ExampleForm' AND coalesce(f."Deleted", 0) = 0 ORDER BY f."Id" LIMIT 1), 'Example textbox is a sensible length', 'ExampleTextboxElement', 4, '3', '50', NULL, 'Please enter between 3 and 50 characters.', 1, v_now + (timestamp '2026-11-23T08:18:24.656465' - timestamp '2026-11-23T08:18:58'), 'Administrator', NULL, NULL, NULL, NULL, NULL, 1, 'Refuses an entry shorter than 3 or longer than 50 characters.'
                            WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowFormValidator" e WHERE e."Guid" = 'fc210475-c63a-4d7e-8318-6aa01482237a');
                        END
                        $seed$;
                        """""");
        }
    }
}
