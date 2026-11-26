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

    [Migration(2026111792000008)]
    public class SeedCasesAnalystActivity : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_tenant integer;
                            v_role uuid;
                            v_registry_id integer;
                            v_registry_guid uuid := pg_temp.seed_guid('VisualisationRegistry', 'Cases: Analyst Activity');
                            v_datasource_id integer;
                            v_datasource_guid uuid;
                            v_parameter_guid uuid;
                            v_now timestamp := now() at time zone 'utc';
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedCasesAnalystActivity') THEN
                                RETURN;
                            END IF;

                            v_tenant := pg_temp.seed_tenant();
                            v_role := pg_temp.seed_role_guid();

                            IF v_tenant IS NULL OR v_role IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedCasesAnalystActivity', 'v_tenant or v_role could not be resolved.');
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "VisualisationRegistry" WHERE "Name" = 'Cases: Analyst Activity' AND "TenantRegistryId" = v_tenant AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "VisualisationRegistry" ("Name", "CreatedUser", "Active", "Locked", "CreatedDate", "TenantRegistryId", "Columns", "ColumnWidth", "RowHeight", "Version", "Guid", "ContextKindId", "Deleted")
                            VALUES ('Cases: Analyst Activity', 'Administrator', 1, 0, v_now, v_tenant, 12, 120, 120, 1, v_registry_guid, 1, 0)
                            RETURNING "Id" INTO v_registry_id;

                            INSERT INTO "VisualisationRegistryRole" ("Guid", "VisualisationRegistryGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryRole', v_registry_guid::text || '/Administrator'), v_registry_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_parameter_guid := pg_temp.seed_guid('VisualisationRegistryParameter', 'Cases: Analyst Activity/From');
                            INSERT INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue", "Required", "Guid")
                            VALUES (v_registry_id, 'From', 1, 0, v_now, 'Administrator', 0, 1, 4, '30', 0, v_parameter_guid);
                            INSERT INTO "VisualisationRegistryParameterRole" ("Guid", "VisualisationRegistryParameterGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryParameterRole', v_parameter_guid::text || '/Administrator'), v_parameter_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_parameter_guid := pg_temp.seed_guid('VisualisationRegistryParameter', 'Cases: Analyst Activity/To');
                            INSERT INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue", "Required", "Guid")
                            VALUES (v_registry_id, 'To', 1, 0, v_now, 'Administrator', 0, 1, 4, '0', 0, v_parameter_guid);
                            INSERT INTO "VisualisationRegistryParameterRole" ("Guid", "VisualisationRegistryParameterGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryParameterRole', v_parameter_guid::text || '/Administrator'), v_parameter_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_parameter_guid := pg_temp.seed_guid('VisualisationRegistryParameter', 'Cases: Analyst Activity/Case Id');
                            INSERT INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue", "Required", "Guid")
                            VALUES (v_registry_id, 'Case Id', 1, 0, v_now, 'Administrator', 0, 1, 2, '5', 0, v_parameter_guid);
                            INSERT INTO "VisualisationRegistryParameterRole" ("Guid", "VisualisationRegistryParameterGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryParameterRole', v_parameter_guid::text || '/Administrator'), v_parameter_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Case activity by type and day');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Case activity by type and day', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT to_char(date_trunc('day', e."CreatedDate"), 'YYYY-MM-DD') AS "Day", CASE e."CaseEventTypeId" WHEN 1 THEN 'Automatic unlock' WHEN 2 THEN 'Skim' WHEN 3 THEN 'Automatic lock' WHEN 4 THEN 'Full open' WHEN 5 THEN 'Closed' WHEN 6 THEN 'Manual lock' WHEN 7 THEN 'Diary'
                            WHEN 8 THEN 'Workflow change' WHEN 9 THEN 'Status change' WHEN 10 THEN 'Diary date change' WHEN 11 THEN 'Rating change' WHEN 12 THEN 'Suspend closed' WHEN 13 THEN 'Suspend open' WHEN 14 THEN 'Allocation'
                            WHEN 15 THEN 'Expired case processed' WHEN 16 THEN 'Peek' WHEN 17 THEN 'Automatic escalation' WHEN 18 THEN 'Lock broken' WHEN 19 THEN 'Diary cleared' WHEN 20 THEN 'Quality sample'
                            WHEN 21 THEN 'Checklist shown' WHEN 22 THEN 'Checklist hidden' WHEN 23 THEN 'Checklist item checked' WHEN 24 THEN 'Checklist item unchecked' WHEN 25 THEN 'Gate blocked' WHEN 26 THEN 'Gate blocked'
                            WHEN 27 THEN 'Gate overridden' WHEN 28 THEN 'SLA breached' WHEN 29 THEN 'Triage recommended' WHEN 30 THEN 'Triage accepted' WHEN 31 THEN 'Triage overridden' WHEN 32 THEN 'Legal hold placed'
                            WHEN 33 THEN 'Legal hold lifted' WHEN 34 THEN 'Assessment recorded' WHEN 35 THEN 'Assessment withdrawn' WHEN 36 THEN 'Case linked' WHEN 37 THEN 'Case unlinked' ELSE 'Other' END AS "Activity", count(*) AS "Events"
                        FROM "CaseEvent" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND e."CaseEventTypeId" IN (4, 5, 6, 9, 14, 17, 20) GROUP BY date_trunc('day', e."CreatedDate"), 2 ORDER BY date_trunc('day', e."CreatedDate"), 2$cmd$, 10, 0, 8, 3, v_datasource_guid, 3, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Day', 1, 1, 1, 1),
                                (v_datasource_id, 'Activity', 1, 2, 3, 1),
                                (v_datasource_id, 'Events', 2, 3, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Peeks against full opens');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Peeks against full opens', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT to_char(date_trunc('day', e."CreatedDate"), 'YYYY-MM-DD') AS "Day", count(*) FILTER (WHERE e."CaseEventTypeId" = 16) AS "Peeks", count(*) FILTER (WHERE e."CaseEventTypeId" = 4) AS "Full opens"
                        FROM "CaseEvent" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND e."CaseEventTypeId" IN (4, 16) GROUP BY date_trunc('day', e."CreatedDate") ORDER BY date_trunc('day', e."CreatedDate")$cmd$, 20, 0, 4, 3, v_datasource_guid, 1, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Day', 1, 1, 1, 1),
                                (v_datasource_id, 'Peeks', 2, 2, 2, 1),
                                (v_datasource_id, 'Full opens', 2, 3, 2, 2);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Actions by analyst');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Actions by analyst', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT e."CreatedUser" AS "Analyst", CASE e."CaseEventTypeId" WHEN 1 THEN 'Automatic unlock' WHEN 2 THEN 'Skim' WHEN 3 THEN 'Automatic lock' WHEN 4 THEN 'Full open' WHEN 5 THEN 'Closed' WHEN 6 THEN 'Manual lock' WHEN 7 THEN 'Diary'
                            WHEN 8 THEN 'Workflow change' WHEN 9 THEN 'Status change' WHEN 10 THEN 'Diary date change' WHEN 11 THEN 'Rating change' WHEN 12 THEN 'Suspend closed' WHEN 13 THEN 'Suspend open' WHEN 14 THEN 'Allocation'
                            WHEN 15 THEN 'Expired case processed' WHEN 16 THEN 'Peek' WHEN 17 THEN 'Automatic escalation' WHEN 18 THEN 'Lock broken' WHEN 19 THEN 'Diary cleared' WHEN 20 THEN 'Quality sample'
                            WHEN 21 THEN 'Checklist shown' WHEN 22 THEN 'Checklist hidden' WHEN 23 THEN 'Checklist item checked' WHEN 24 THEN 'Checklist item unchecked' WHEN 25 THEN 'Gate blocked' WHEN 26 THEN 'Gate blocked'
                            WHEN 27 THEN 'Gate overridden' WHEN 28 THEN 'SLA breached' WHEN 29 THEN 'Triage recommended' WHEN 30 THEN 'Triage accepted' WHEN 31 THEN 'Triage overridden' WHEN 32 THEN 'Legal hold placed'
                            WHEN 33 THEN 'Legal hold lifted' WHEN 34 THEN 'Assessment recorded' WHEN 35 THEN 'Assessment withdrawn' WHEN 36 THEN 'Case linked' WHEN 37 THEN 'Case unlinked' ELSE 'Other' END AS "Activity", count(*) AS "Events"
                        FROM "CaseEvent" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND e."CaseEventTypeId" IN (4, 5, 6, 9, 14, 16, 17, 20) AND e."CreatedUser" IS NOT NULL GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 30, 0, 6, 3, v_datasource_guid, 15, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Analyst', 1, 1, 24, 1),
                                (v_datasource_id, 'Activity', 1, 2, 25, 1),
                                (v_datasource_id, 'Events', 2, 3, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Closures by analyst by week');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Closures by analyst by week', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH cs AS (
                            SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" = 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
                                   c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
                                   wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
                                   (c."ClosedReasonId" IN (5, 6) OR st."OutcomeId" = 1) AS confirmed,
                                   (c."ClosedReasonId" IN (1, 2) OR st."OutcomeId" = 2) AS fp,
                                   st."Name" AS status_name
                            FROM "Case" c
                            LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
                            LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
                        )
                        SELECT to_char(date_trunc('week', cs."ClosedDate"), 'IYYY-"W"IW') AS "Week", cs."ClosedUser" AS "Analyst", count(*) AS "Closed"
                        FROM cs WHERE cs.closed AND cs."ClosedUser" IS NOT NULL AND cs."ClosedDate" >= date_trunc('week', (now() at time zone 'utc') - interval '11 weeks') GROUP BY date_trunc('week', cs."ClosedDate"), 2 ORDER BY date_trunc('week', cs."ClosedDate"), 2$cmd$, 40, 0, 6, 3, v_datasource_guid, 7, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Week', 1, 1, 1, 1),
                                (v_datasource_id, 'Analyst', 1, 2, 3, 1),
                                (v_datasource_id, 'Closed', 2, 3, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Notes by analyst and kind');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Notes by analyst and kind', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT n."CreatedUser" AS "Analyst", CASE n."KindId" WHEN 2 THEN 'Narrative' WHEN 4 THEN 'Document' ELSE 'Note' END AS "Kind", count(*) AS "Notes"
                        FROM "CaseNote" n CROSS JOIN w WHERE n."CreatedDate" >= w.f AND n."CreatedDate" < w.t AND n."CreatedUser" IS NOT NULL GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 50, 0, 6, 3, v_datasource_guid, 4, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Analyst', 1, 1, 1, 1),
                                (v_datasource_id, 'Kind', 1, 2, 3, 1),
                                (v_datasource_id, 'Notes', 2, 3, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Notes by action');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Notes by action', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT coalesce(a."Name", 'No action') AS "Action", count(*) AS "Notes"
                        FROM "CaseNote" n CROSS JOIN w LEFT JOIN "CaseWorkflowAction" a ON a."Id" = n."ActionId" WHERE n."CreatedDate" >= w.f AND n."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$, 60, 0, 6, 3, v_datasource_guid, 2, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Action', 1, 1, 1, 1),
                                (v_datasource_id, 'Notes', 2, 2, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Daily closures against the daily goal');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Daily closures against the daily goal', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
                        cs AS (
                            SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" = 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
                                   c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
                                   wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
                                   (c."ClosedReasonId" IN (5, 6) OR st."OutcomeId" = 1) AS confirmed,
                                   (c."ClosedReasonId" IN (1, 2) OR st."OutcomeId" = 2) AS fp,
                                   st."Name" AS status_name
                            FROM "Case" c
                            LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
                            LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
                        )
                        SELECT cs."ClosedUser" AS "Analyst", round((count(*) / greatest(1, extract(epoch FROM ((SELECT t FROM w) - (SELECT f FROM w))) / 86400.0))::numeric, 1) AS "Closed per day",
                               (SELECT max(wf."DailyGoal") FROM "CaseWorkflow" wf WHERE (wf."Deleted" = 0 OR wf."Deleted" IS NULL)) AS "Daily goal"
                        FROM cs CROSS JOIN w WHERE cs.closed AND cs."ClosedUser" IS NOT NULL AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY cs."ClosedUser" ORDER BY 2 DESC$cmd$, 70, 0, 6, 3, v_datasource_guid, 24, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Analyst', 1, 1, 1, 1),
                                (v_datasource_id, 'Closed per day', 3, 2, 2, 1),
                                (v_datasource_id, 'Daily goal', 2, 3, 23, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Current locks');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Current locks', 1, 0, v_now, 'Administrator', 0, 1, $cmd$SELECT c."Id" AS "Case", c."CaseKeyValue" AS "Key", c."LockedUser" AS "Held by", c."LockedDate" AS "Locked since",
                               round(extract(epoch FROM ((now() at time zone 'utc') - c."LockedDate")) / 3600)::integer AS "Hours held"
                        FROM "Case" c WHERE c."Locked" = 1 AND c."ClosedStatusId" <> 3 ORDER BY c."LockedDate" LIMIT 500$cmd$, 80, 1, 6, 3, v_datasource_guid, NULL, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Case', 2, 1, NULL, NULL),
                                (v_datasource_id, 'Key', 1, 2, NULL, NULL),
                                (v_datasource_id, 'Held by', 1, 3, NULL, NULL),
                                (v_datasource_id, 'Locked since', 4, 4, NULL, NULL),
                                (v_datasource_id, 'Hours held', 2, 5, NULL, NULL);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Allocations');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Allocations', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT e."CreatedDate" AS "When", e."CaseId" AS "Case", e."CaseKeyValue" AS "Key", e."Before" AS "From", e."After" AS "To", e."CreatedUser" AS "By"
                        FROM "CaseEvent" e CROSS JOIN w WHERE e."CaseEventTypeId" = 14 AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t ORDER BY e."CreatedDate" DESC LIMIT 500$cmd$, 90, 1, 6, 3, v_datasource_guid, NULL, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'When', 4, 1, NULL, NULL),
                                (v_datasource_id, 'Case', 2, 2, NULL, NULL),
                                (v_datasource_id, 'Key', 1, 3, NULL, NULL),
                                (v_datasource_id, 'From', 1, 4, NULL, NULL),
                                (v_datasource_id, 'To', 1, 5, NULL, NULL),
                                (v_datasource_id, 'By', 1, 6, NULL, NULL);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Cases: Analyst Activity/Activity log for one case');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Activity log for one case', 1, 0, v_now, 'Administrator', 0, 1, $cmd$SELECT e."CreatedDate" AS "When", CASE e."CaseEventTypeId" WHEN 1 THEN 'Automatic unlock' WHEN 2 THEN 'Skim' WHEN 3 THEN 'Automatic lock' WHEN 4 THEN 'Full open' WHEN 5 THEN 'Closed' WHEN 6 THEN 'Manual lock' WHEN 7 THEN 'Diary'
                            WHEN 8 THEN 'Workflow change' WHEN 9 THEN 'Status change' WHEN 10 THEN 'Diary date change' WHEN 11 THEN 'Rating change' WHEN 12 THEN 'Suspend closed' WHEN 13 THEN 'Suspend open' WHEN 14 THEN 'Allocation'
                            WHEN 15 THEN 'Expired case processed' WHEN 16 THEN 'Peek' WHEN 17 THEN 'Automatic escalation' WHEN 18 THEN 'Lock broken' WHEN 19 THEN 'Diary cleared' WHEN 20 THEN 'Quality sample'
                            WHEN 21 THEN 'Checklist shown' WHEN 22 THEN 'Checklist hidden' WHEN 23 THEN 'Checklist item checked' WHEN 24 THEN 'Checklist item unchecked' WHEN 25 THEN 'Gate blocked' WHEN 26 THEN 'Gate blocked'
                            WHEN 27 THEN 'Gate overridden' WHEN 28 THEN 'SLA breached' WHEN 29 THEN 'Triage recommended' WHEN 30 THEN 'Triage accepted' WHEN 31 THEN 'Triage overridden' WHEN 32 THEN 'Legal hold placed'
                            WHEN 33 THEN 'Legal hold lifted' WHEN 34 THEN 'Assessment recorded' WHEN 35 THEN 'Assessment withdrawn' WHEN 36 THEN 'Case linked' WHEN 37 THEN 'Case unlinked' ELSE 'Other' END AS "Activity", e."CreatedUser" AS "By", e."Before" AS "Before", e."After" AS "After"
                        FROM "CaseEvent" e WHERE e."CaseId" = @Case_Id ORDER BY e."CreatedDate" LIMIT 500$cmd$, 100, 1, 6, 3, v_datasource_guid, NULL, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'When', 4, 1, NULL, NULL),
                                (v_datasource_id, 'Activity', 1, 2, NULL, NULL),
                                (v_datasource_id, 'By', 1, 3, NULL, NULL),
                                (v_datasource_id, 'Before', 1, 4, NULL, NULL),
                                (v_datasource_id, 'After', 1, 5, NULL, NULL);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);
                        END
                        $seed$;
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(SeedCasesAnalystActivity)));
        }

        public override void Down()
        {
        }
    }
}
