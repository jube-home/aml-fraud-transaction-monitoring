SELECT CASE WHEN to_regclass('public."VersionInfo"') IS NOT NULL THEN 'public' ELSE 'jube' END AS jube_schema \gset
SELECT CASE WHEN :'jube_schema' = 'public' THEN 'public' ELSE 'jube, public' END AS jube_search_path,
       :'jube_schema' = 'jube' AS jube_schema_is_own \gset
\echo Jube schema is :jube_schema
CREATE SCHEMA IF NOT EXISTS :"jube_schema";
\if :jube_schema_is_own
REVOKE ALL ON SCHEMA :"jube_schema" FROM PUBLIC;
\endif
SET search_path = :jube_search_path;
CREATE USER service WITH PASSWORD '';
CREATE USER reporting WITH PASSWORD '';
ALTER USER service SET search_path = :jube_search_path;
ALTER USER reporting SET search_path = :jube_search_path;
GRANT USAGE ON SCHEMA :"jube_schema" TO service;
GRANT SELECT, INSERT, UPDATE ON ALL TABLES IN SCHEMA :"jube_schema" TO service;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA :"jube_schema" TO service;
ALTER DEFAULT PRIVILEGES IN SCHEMA :"jube_schema" GRANT SELECT, INSERT, UPDATE ON TABLES TO service;
ALTER DEFAULT PRIVILEGES IN SCHEMA :"jube_schema" GRANT USAGE, SELECT ON SEQUENCES TO service;
GRANT USAGE ON SCHEMA :"jube_schema" TO reporting;
GRANT SELECT ON ALL TABLES IN SCHEMA :"jube_schema" TO reporting;
ALTER DEFAULT PRIVILEGES IN SCHEMA :"jube_schema" GRANT SELECT ON TABLES TO reporting;
