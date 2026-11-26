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

    [Migration(2026111792000016)]
    public class SeedPlatformReportingUsage : Migration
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
                            v_registry_guid uuid := pg_temp.seed_guid('VisualisationRegistry', 'Platform: Reporting Usage');
                            v_datasource_id integer;
                            v_datasource_guid uuid;
                            v_parameter_guid uuid;
                            v_now timestamp := now() at time zone 'utc';
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedPlatformReportingUsage') THEN
                                RETURN;
                            END IF;

                            v_tenant := pg_temp.seed_tenant();
                            v_role := pg_temp.seed_role_guid();

                            IF v_tenant IS NULL OR v_role IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedPlatformReportingUsage', 'v_tenant or v_role could not be resolved.');
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "VisualisationRegistry" WHERE "Name" = 'Platform: Reporting Usage' AND "TenantRegistryId" = v_tenant AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "VisualisationRegistry" ("Name", "CreatedUser", "Active", "Locked", "CreatedDate", "TenantRegistryId", "Columns", "ColumnWidth", "RowHeight", "Version", "Guid", "ContextKindId", "Deleted")
                            VALUES ('Platform: Reporting Usage', 'Administrator', 1, 0, v_now, v_tenant, 12, 120, 120, 1, v_registry_guid, 1, 0)
                            RETURNING "Id" INTO v_registry_id;

                            INSERT INTO "VisualisationRegistryRole" ("Guid", "VisualisationRegistryGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryRole', v_registry_guid::text || '/Administrator'), v_registry_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_parameter_guid := pg_temp.seed_guid('VisualisationRegistryParameter', 'Platform: Reporting Usage/From');
                            INSERT INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue", "Required", "Guid")
                            VALUES (v_registry_id, 'From', 1, 0, v_now, 'Administrator', 0, 1, 4, '30', 0, v_parameter_guid);
                            INSERT INTO "VisualisationRegistryParameterRole" ("Guid", "VisualisationRegistryParameterGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryParameterRole', v_parameter_guid::text || '/Administrator'), v_parameter_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_parameter_guid := pg_temp.seed_guid('VisualisationRegistryParameter', 'Platform: Reporting Usage/To');
                            INSERT INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue", "Required", "Guid")
                            VALUES (v_registry_id, 'To', 1, 0, v_now, 'Administrator', 0, 1, 4, '0', 0, v_parameter_guid);
                            INSERT INTO "VisualisationRegistryParameterRole" ("Guid", "VisualisationRegistryParameterGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryParameterRole', v_parameter_guid::text || '/Administrator'), v_parameter_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Platform: Reporting Usage/Reports run by day');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Reports run by day', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT to_char(date_trunc('day', l."CreatedDate"), 'YYYY-MM-DD') AS "Day", count(*) AS "Runs" FROM "VisualisationRegistryDatasourceExecutionLog" l CROSS JOIN w WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t GROUP BY date_trunc('day', l."CreatedDate") ORDER BY date_trunc('day', l."CreatedDate")$cmd$, 10, 0, 8, 3, v_datasource_guid, 1, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Day', 1, 1, 1, 1),
                                (v_datasource_id, 'Runs', 2, 2, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Platform: Reporting Usage/Reports run by user');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Reports run by user', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT coalesce(l."CreatedUser", 'Unknown') AS "User", count(*) AS "Runs" FROM "VisualisationRegistryDatasourceExecutionLog" l CROSS JOIN w WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC LIMIT 25$cmd$, 20, 0, 4, 3, v_datasource_guid, 2, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'User', 1, 1, 1, 1),
                                (v_datasource_id, 'Runs', 2, 2, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Platform: Reporting Usage/Failures by datasource');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Failures by datasource', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT d."Name" AS "Datasource", count(*) AS "Failures" FROM "VisualisationRegistryDatasourceExecutionLog" l CROSS JOIN w JOIN "VisualisationRegistryDatasource" d ON d."Id" = l."VisualisationRegistryDatasourceId"
                        WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t AND l."Error" IS NOT NULL AND l."Error" <> '' GROUP BY 1 ORDER BY 2 DESC LIMIT 25$cmd$, 30, 0, 6, 3, v_datasource_guid, 2, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Datasource', 1, 1, 1, 1),
                                (v_datasource_id, 'Failures', 2, 2, 2, 1);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Platform: Reporting Usage/Slowest datasources');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Slowest datasources', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT r."Name" AS "Report", d."Name" AS "Datasource", count(*) AS "Runs", round(avg(l."ResponseTime")::numeric, 0) AS "Mean milliseconds", max(l."ResponseTime") AS "Slowest milliseconds", round(avg(l."Records")::numeric, 0) AS "Mean rows"
                        FROM "VisualisationRegistryDatasourceExecutionLog" l CROSS JOIN w JOIN "VisualisationRegistryDatasource" d ON d."Id" = l."VisualisationRegistryDatasourceId" JOIN "VisualisationRegistry" r ON r."Id" = d."VisualisationRegistryId"
                        WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t GROUP BY r."Name", d."Name" ORDER BY 4 DESC LIMIT 50$cmd$, 40, 1, 6, 3, v_datasource_guid, NULL, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Report', 1, 1, NULL, NULL),
                                (v_datasource_id, 'Datasource', 1, 2, NULL, NULL),
                                (v_datasource_id, 'Runs', 2, 3, NULL, NULL),
                                (v_datasource_id, 'Mean milliseconds', 3, 4, NULL, NULL),
                                (v_datasource_id, 'Slowest milliseconds', 2, 5, NULL, NULL),
                                (v_datasource_id, 'Mean rows', 3, 6, NULL, NULL);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);

                            v_datasource_guid := pg_temp.seed_guid('VisualisationRegistryDatasource', 'Platform: Reporting Usage/Datasources never run in the window');
                            INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "Guid", "DisplayKindId", "TemplateText")
                            VALUES (v_registry_id, 'Datasources never run in the window', 1, 0, v_now, 'Administrator', 0, 1, $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT r."Name" AS "Report", d."Name" AS "Datasource", d."CreatedDate" AS "Created" FROM "VisualisationRegistryDatasource" d JOIN "VisualisationRegistry" r ON r."Id" = d."VisualisationRegistryId" CROSS JOIN w
                        WHERE (d."Deleted" = 0 OR d."Deleted" IS NULL) AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                          AND NOT EXISTS (SELECT 1 FROM "VisualisationRegistryDatasourceExecutionLog" l WHERE l."VisualisationRegistryDatasourceId" = d."Id" AND l."CreatedDate" >= w.f AND l."CreatedDate" < w.t) ORDER BY 1, 2 LIMIT 500$cmd$, 50, 1, 12, 3, v_datasource_guid, NULL, NULL)
                            RETURNING "Id" INTO v_datasource_id;
                            INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder")
                            VALUES
                                (v_datasource_id, 'Report', 1, 1, NULL, NULL),
                                (v_datasource_id, 'Datasource', 1, 2, NULL, NULL),
                                (v_datasource_id, 'Created', 4, 3, NULL, NULL);
                            INSERT INTO "VisualisationRegistryDatasourceRole" ("Guid", "VisualisationRegistryDatasourceGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            VALUES (pg_temp.seed_guid('VisualisationRegistryDatasourceRole', v_datasource_guid::text || '/Administrator'), v_datasource_guid, v_role, v_now, 'Administrator', 0, 1);
                        END
                        $seed$;
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(SeedPlatformReportingUsage)));
        }

        public override void Down()
        {
        }
    }
}
