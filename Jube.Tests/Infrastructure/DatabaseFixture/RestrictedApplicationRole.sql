-- Applies the grants of the real application role (Jube.Cluster/database.sh) to a test database, so the tests of the
-- Process, Preservation and import code can run their system under test as that role and fail, as production would,
-- on any statement the role may not run. Run as a superuser against the migrated test database, and again after any
-- migration (tables are owned by the superuser in a test database, so the default privileges of database.sh do not apply).
--
-- Roles are cluster wide: create them once with
--   CREATE USER jube_app WITH PASSWORD '...';
-- then point JubeTestApplicationConnectionString at the test database as jube_app. JubeTestConnectionString stays the
-- superuser, which seeds data and cleans up.
SELECT CASE
           WHEN to_regclass('public."VersionInfo"') IS NOT NULL THEN 'public'
           ELSE 'jube' END AS jube_schema \gset GRANT USAGE
ON SCHEMA public TO jube_app;
GRANT
USAGE
ON
SCHEMA
:"jube_schema" TO jube_app;
GRANT
SELECT,
INSERT
,
UPDATE
    ON ALL TABLES IN SCHEMA :"jube_schema" TO jube_app;
REVOKE INSERT, UPDATE ON "DefaultVisualisationRegistry", "DefaultVisualisationRegistryParameter", "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryDatasourceSeries", "DefaultProcessDefinition", "DefaultRoleRegistry", "DefaultRoleRegistryPermission", "DefaultWorkingCalendar", "DefaultWorkingCalendarDay" FROM jube_app;
GRANT
USAGE,
SELECT
ON ALL SEQUENCES IN SCHEMA :"jube_schema" TO jube_app;
