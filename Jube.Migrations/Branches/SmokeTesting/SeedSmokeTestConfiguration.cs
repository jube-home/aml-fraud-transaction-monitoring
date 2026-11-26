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

namespace Jube.Migrations.Branches.SmokeTesting
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026111794000000)]
    public class SeedSmokeTestConfiguration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_model integer;
                            v_tenant integer;
                            v_role uuid;
                            v_wf1_id integer;
                            v_wf1 uuid;
                            v_wf2_id integer;
                            v_wf2 uuid := pg_temp.seed_model_key('CaseWorkflow', 'Smoke: Role Gated');
                            v_wf3_id integer;
                            v_wf3 uuid := pg_temp.seed_model_key('CaseWorkflow', 'Smoke: Queue Volume');
                            v_analyst_id integer;
                            v_analyst uuid := pg_temp.seed_guid('RoleRegistry', 'Smoke: Case Analyst');
                            v_supervisor_id integer;
                            v_supervisor uuid := pg_temp.seed_guid('RoleRegistry', 'Smoke: Case Supervisor');
                            v_status uuid;
                            v_now timestamp := date_trunc('minute', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedSmokeTestConfiguration') THEN
                                RETURN;
                            END IF;

                            v_model := pg_temp.seed_model_id();
                            v_tenant := pg_temp.seed_tenant();
                            v_role := pg_temp.seed_role_guid();

                            IF v_role IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedSmokeTestConfiguration', 'v_role could not be resolved.');
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "CaseWorkflow" WHERE "Name" = 'Smoke: Queue Volume' AND "EntityAnalysisModelId" = v_model AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            SELECT pg_temp.seed_workflow_id(), pg_temp.seed_workflow_guid() INTO v_wf1_id, v_wf1;

                            IF v_wf1 IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedSmokeTestConfiguration', 'v_wf1 could not be resolved.');
                                RETURN;
                            END IF;

                            INSERT INTO "RoleRegistry" ("Name", "CreatedDate", "CreatedUser", "Active", "Locked", "Deleted", "Version", "TenantRegistryId", "Guid")
                            VALUES ('Smoke: Case Analyst', v_now, 'Administrator', 1, 0, 0, 1, v_tenant, v_analyst)
                            RETURNING "Id" INTO v_analyst_id;
                            INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid")
                            SELECT v_analyst_id, p, 1, 0, v_now, 'Administrator', 0, 1, pg_temp.seed_guid('RoleRegistryPermission', 'Smoke: Case Analyst/' || p) FROM unnest(ARRAY[1,2]) AS p;

                            INSERT INTO "RoleRegistry" ("Name", "CreatedDate", "CreatedUser", "Active", "Locked", "Deleted", "Version", "TenantRegistryId", "Guid")
                            VALUES ('Smoke: Case Supervisor', v_now, 'Administrator', 1, 0, 0, 1, v_tenant, v_supervisor)
                            RETURNING "Id" INTO v_supervisor_id;
                            INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid")
                            SELECT v_supervisor_id, p, 1, 0, v_now, 'Administrator', 0, 1, pg_temp.seed_guid('RoleRegistryPermission', 'Smoke: Case Supervisor/' || p) FROM unnest(ARRAY[1,2,18,62,68,70,71,75,76,77,78,79]) AS p;

                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', pg_temp.seed_workflow_name() || '/Smoke: Admin Only');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "EscalationReleaseLock")
                            SELECT v_wf1_id, 6, 'Smoke: Admin Only', 1, 0, v_now, 'Administrator', 0, 1, v_status, 0, 0
                            WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_wf1_id AND s."Name" = 'Smoke: Admin Only' AND coalesce(s."Deleted", 0) = 0);
                            SELECT s."Guid" INTO v_status FROM "CaseWorkflowStatus" s
                            WHERE s."CaseWorkflowId" = v_wf1_id AND s."Name" = 'Smoke: Admin Only' AND coalesce(s."Deleted", 0) = 0 ORDER BY s."Id" LIMIT 1;
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Administrator'), v_status, v_role, v_now, 'Administrator', 0, 1
                            WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowStatusRole" r WHERE r."CaseWorkflowStatusGuid" = v_status AND r."RoleRegistryGuid" = v_role AND coalesce(r."Deleted", 0) = 0);
                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', pg_temp.seed_workflow_name() || '/Smoke: Ungranted');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "EscalationReleaseLock")
                            VALUES (v_wf1_id, 7, 'Smoke: Ungranted', 1, 0, v_now, 'Administrator', 0, 1, v_status, 0, 0);
                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', pg_temp.seed_workflow_name() || '/Smoke: Inactive');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "EscalationReleaseLock")
                            VALUES (v_wf1_id, 8, 'Smoke: Inactive', 0, 0, v_now, 'Administrator', 0, 1, v_status, 0, 0);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Administrator'), v_status, v_role, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Analyst'), v_status, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Supervisor'), v_status, v_supervisor, v_now, 'Administrator', 0, 1);
                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', pg_temp.seed_workflow_name() || '/Smoke: Deleted');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "EscalationReleaseLock")
                            VALUES (v_wf1_id, 9, 'Smoke: Deleted', 1, 0, v_now, 'Administrator', 1, 1, v_status, 0, 0);

                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', pg_temp.seed_workflow_name() || '/Smoke: Case Analyst'), v_wf1, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowStatusRole', pg_temp.seed_natural('CaseWorkflowStatus', s."Guid") || '/Smoke: Case Analyst'), s."Guid", v_analyst, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowStatus" s JOIN "CaseWorkflowStatusRole" g ON g."CaseWorkflowStatusGuid" = s."Guid" AND g."RoleRegistryGuid" = v_role AND coalesce(g."Deleted", 0) = 0
                            WHERE s."CaseWorkflowId" = v_wf1_id AND coalesce(s."Deleted", 0) = 0 AND s."Name" <> 'Smoke: Admin Only'
                              AND NOT EXISTS (SELECT 1 FROM "CaseWorkflowStatusRole" x WHERE x."CaseWorkflowStatusGuid" = s."Guid" AND x."RoleRegistryGuid" = v_analyst);
                            INSERT INTO "CaseWorkflowActionRole" ("Guid", "CaseWorkflowActionGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowActionRole', pg_temp.seed_natural('CaseWorkflowAction', x."CaseWorkflowActionGuid") || '/Smoke: Case Analyst'), x."CaseWorkflowActionGuid", v_analyst, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowActionRole" x JOIN "CaseWorkflowAction" a ON a."Guid" = x."CaseWorkflowActionGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowFormRole', pg_temp.seed_natural('CaseWorkflowForm', x."CaseWorkflowFormGuid") || '/Smoke: Case Analyst'), x."CaseWorkflowFormGuid", v_analyst, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowFormRole" x JOIN "CaseWorkflowForm" a ON a."Guid" = x."CaseWorkflowFormGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowDisplayRole" ("Guid", "CaseWorkflowDisplayGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowDisplayRole', pg_temp.seed_natural('CaseWorkflowDisplay', x."CaseWorkflowDisplayGuid") || '/Smoke: Case Analyst'), x."CaseWorkflowDisplayGuid", v_analyst, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowDisplayRole" x JOIN "CaseWorkflowDisplay" a ON a."Guid" = x."CaseWorkflowDisplayGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowMacroRole" ("Guid", "CaseWorkflowMacroGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowMacroRole', pg_temp.seed_natural('CaseWorkflowMacro', x."CaseWorkflowMacroGuid") || '/Smoke: Case Analyst'), x."CaseWorkflowMacroGuid", v_analyst, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowMacroRole" x JOIN "CaseWorkflowMacro" a ON a."Guid" = x."CaseWorkflowMacroGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowXPathRole" ("Guid", "CaseWorkflowXPathGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowXPathRole', pg_temp.seed_natural('CaseWorkflowXPath', x."CaseWorkflowXPathGuid") || '/Smoke: Case Analyst'), x."CaseWorkflowXPathGuid", v_analyst, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowXPathRole" x JOIN "CaseWorkflowXPath" a ON a."Guid" = x."CaseWorkflowXPathGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', pg_temp.seed_workflow_name() || '/Smoke: Case Supervisor'), v_wf1, v_supervisor, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowStatusRole', pg_temp.seed_natural('CaseWorkflowStatus', s."Guid") || '/Smoke: Case Supervisor'), s."Guid", v_supervisor, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowStatus" s JOIN "CaseWorkflowStatusRole" g ON g."CaseWorkflowStatusGuid" = s."Guid" AND g."RoleRegistryGuid" = v_role AND coalesce(g."Deleted", 0) = 0
                            WHERE s."CaseWorkflowId" = v_wf1_id AND coalesce(s."Deleted", 0) = 0 AND s."Name" <> 'Smoke: Admin Only'
                              AND NOT EXISTS (SELECT 1 FROM "CaseWorkflowStatusRole" x WHERE x."CaseWorkflowStatusGuid" = s."Guid" AND x."RoleRegistryGuid" = v_supervisor);
                            INSERT INTO "CaseWorkflowActionRole" ("Guid", "CaseWorkflowActionGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowActionRole', pg_temp.seed_natural('CaseWorkflowAction', x."CaseWorkflowActionGuid") || '/Smoke: Case Supervisor'), x."CaseWorkflowActionGuid", v_supervisor, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowActionRole" x JOIN "CaseWorkflowAction" a ON a."Guid" = x."CaseWorkflowActionGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowFormRole', pg_temp.seed_natural('CaseWorkflowForm', x."CaseWorkflowFormGuid") || '/Smoke: Case Supervisor'), x."CaseWorkflowFormGuid", v_supervisor, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowFormRole" x JOIN "CaseWorkflowForm" a ON a."Guid" = x."CaseWorkflowFormGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowDisplayRole" ("Guid", "CaseWorkflowDisplayGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowDisplayRole', pg_temp.seed_natural('CaseWorkflowDisplay', x."CaseWorkflowDisplayGuid") || '/Smoke: Case Supervisor'), x."CaseWorkflowDisplayGuid", v_supervisor, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowDisplayRole" x JOIN "CaseWorkflowDisplay" a ON a."Guid" = x."CaseWorkflowDisplayGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowMacroRole" ("Guid", "CaseWorkflowMacroGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowMacroRole', pg_temp.seed_natural('CaseWorkflowMacro', x."CaseWorkflowMacroGuid") || '/Smoke: Case Supervisor'), x."CaseWorkflowMacroGuid", v_supervisor, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowMacroRole" x JOIN "CaseWorkflowMacro" a ON a."Guid" = x."CaseWorkflowMacroGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;
                            INSERT INTO "CaseWorkflowXPathRole" ("Guid", "CaseWorkflowXPathGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT pg_temp.seed_guid('CaseWorkflowXPathRole', pg_temp.seed_natural('CaseWorkflowXPath', x."CaseWorkflowXPathGuid") || '/Smoke: Case Supervisor'), x."CaseWorkflowXPathGuid", v_supervisor, v_now, 'Administrator', 0, 1
                            FROM "CaseWorkflowXPathRole" x JOIN "CaseWorkflowXPath" a ON a."Guid" = x."CaseWorkflowXPathGuid" AND a."CaseWorkflowId" IN (v_wf1_id, v_wf2_id, v_wf3_id)
                            WHERE x."RoleRegistryGuid" = v_role AND coalesce(x."Deleted", 0) = 0;

                            INSERT INTO "CaseWorkflow" ("Name", "TenantRegistryId", "Active", "Locked", "EnableVisualisation", "CreatedDate", "CreatedUser", "Deleted", "EntityAnalysisModelId", "Version", "Guid", "FirstViewTargetMinutes", "OwnershipTargetMinutes", "ResolutionTargetMinutes", "DailyGoal", "TypologySeverityId")
                            VALUES ('Smoke: Role Gated', v_tenant, 1, 0, 0, v_now, 'Administrator', 0, v_model, 1, v_wf2, 240, 480, 2880, 10, 3)
                            RETURNING "Id" INTO v_wf2_id;
                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', 'Smoke: Role Gated/Gated Review');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "EscalationReleaseLock")
                            VALUES (v_wf2_id, 1, 'Gated Review', 1, 0, v_now, 'Administrator', 0, 1, v_status, 0, 0);
                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', v_wf2::text || '/Smoke: Case Analyst'), v_wf2, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Analyst'), v_status, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', v_wf2::text || '/Smoke: Case Supervisor'), v_wf2, v_supervisor, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Supervisor'), v_status, v_supervisor, v_now, 'Administrator', 0, 1);

                            INSERT INTO "CaseWorkflow" ("Name", "TenantRegistryId", "Active", "Locked", "EnableVisualisation", "CreatedDate", "CreatedUser", "Deleted", "EntityAnalysisModelId", "Version", "Guid", "FirstViewTargetMinutes", "OwnershipTargetMinutes", "ResolutionTargetMinutes", "DailyGoal", "TypologySeverityId")
                            VALUES ('Smoke: Queue Volume', v_tenant, 1, 0, 0, v_now, 'Administrator', 0, v_model, 1, v_wf3, 60, 120, 480, 25, 3)
                            RETURNING "Id" INTO v_wf3_id;
                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', 'Smoke: Queue Volume/Queue');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "MaxDwellMinutes", "EscalationReleaseLock")
                            VALUES (v_wf3_id, 2, 'Queue', 1, 0, v_now, 'Administrator', 0, 1, v_status, 0, 720, 0);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Administrator'), v_status, v_role, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Analyst'), v_status, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Supervisor'), v_status, v_supervisor, v_now, 'Administrator', 0, 1);
                            v_status := pg_temp.seed_model_key('CaseWorkflowStatus', 'Smoke: Queue Volume/Resolved');
                            INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "OutcomeId", "MaxDwellMinutes", "EscalationReleaseLock")
                            VALUES (v_wf3_id, 1, 'Resolved', 1, 0, v_now, 'Administrator', 0, 1, v_status, 2, NULL, 0);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Administrator'), v_status, v_role, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Analyst'), v_status, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/Smoke: Case Supervisor'), v_status, v_supervisor, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', v_wf3::text || '/Administrator'), v_wf3, v_role, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', v_wf3::text || '/Smoke: Case Analyst'), v_wf3, v_analyst, v_now, 'Administrator', 0, 1);
                            INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowRole', v_wf3::text || '/Smoke: Case Supervisor'), v_wf3, v_supervisor, v_now, 'Administrator', 0, 1);

                            INSERT INTO "CaseWorkflowReleaseHook" ("Guid", "CaseWorkflowGuid", "Name", "Active", "Locked", "SourceField", "SourceValue", "ReleaseUrl", "RefuseUrl", "HttpEndpointTypeId", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowReleaseHook', pg_temp.seed_workflow_name() || '/Smoke release hook (unreachable)'), v_wf1, 'Smoke release hook (unreachable)', 1, 0, NULL, NULL, 'http://127.0.0.1:9/release', 'http://127.0.0.1:9/refuse', 1, v_now, 'Administrator', 0, 1),
                                   (pg_temp.seed_guid('CaseWorkflowReleaseHook', pg_temp.seed_workflow_name() || '/Smoke ATM hook (no release url)'), v_wf1, 'Smoke ATM hook (no release url)', 1, 0, 'ChannelId', 'ATM', NULL, 'http://127.0.0.1:9/refuse', 1, v_now, 'Administrator', 0, 1);

                            v_status := pg_temp.seed_model_key('CaseWorkflowFilter', pg_temp.seed_workflow_name() || '/Smoke: Broken filter');
                            INSERT INTO "CaseWorkflowFilter" ("CaseWorkflowId", "Name", "FilterSql", "FilterJson", "SelectJson", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid")
                            VALUES (v_wf1_id, 'Smoke: Broken filter', '"Case"."NoSuchColumn" = @1', '{"rules": [{"id": "NoSuchColumn", "type": "integer", "field": "\"Case\".\"NoSuchColumn\"", "input": "select", "value": 1, "operator": "equal"}], "valid": true, "condition": "AND"}', coalesce((SELECT f."SelectJson" FROM "CaseWorkflowFilter" f WHERE f."Name" = 'OpenCasesNotLockedByCreatedDate' LIMIT 1), '{}'), 1, 0, v_now, 'Administrator', 0, 1, v_status);
                            INSERT INTO "CaseWorkflowFilterRole" ("Guid", "CaseWorkflowFilterGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('CaseWorkflowFilterRole', v_status::text || '/Administrator'), v_status, v_role, v_now, 'Administrator', 0, 1);
                        END
                        $seed$;
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(SeedSmokeTestConfiguration)));
        }

        public override void Down()
        {
        }
    }
}
