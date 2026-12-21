\set ON_ERROR_STOP on

BEGIN;

DO $$
DECLARE
    application_owner oid;
    offenders text;
BEGIN
    IF to_regclass('public."VersionInfo"') IS NULL THEN
        RAISE EXCEPTION 'public."VersionInfo" was not found, so this database does not hold Jube in the public schema. Nothing was changed.';
    END IF;

    IF EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspname = 'jube') THEN
        RAISE EXCEPTION 'The schema jube already exists. Nothing was changed.';
    END IF;

    SELECT c.relowner
    INTO application_owner
    FROM pg_catalog.pg_class c
    WHERE c.oid = 'public."VersionInfo"'::regclass;

    SELECT string_agg(found.description, E'\n' ORDER BY found.description)
    INTO offenders
    FROM (SELECT 'view or foreign table ' || c.relname AS description
          FROM pg_catalog.pg_class c
          WHERE c.relnamespace = 'public'::regnamespace
            AND c.relkind IN ('v', 'm', 'f')
            AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_depend d
                            WHERE d.classid = 'pg_catalog.pg_class'::regclass AND d.objid = c.oid AND d.deptype = 'e')
          UNION ALL
          SELECT 'function or procedure ' || p.oid::regprocedure::text
          FROM pg_catalog.pg_proc p
          WHERE p.pronamespace = 'public'::regnamespace
            AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_depend d
                            WHERE d.classid = 'pg_catalog.pg_proc'::regclass AND d.objid = p.oid AND d.deptype = 'e')
          UNION ALL
          SELECT 'operator ' || o.oid::regoperator::text
          FROM pg_catalog.pg_operator o
          WHERE o.oprnamespace = 'public'::regnamespace
            AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_depend d
                            WHERE d.classid = 'pg_catalog.pg_operator'::regclass AND d.objid = o.oid AND d.deptype = 'e')
          UNION ALL
          SELECT 'type or domain ' || t.typname
          FROM pg_catalog.pg_type t
          WHERE t.typnamespace = 'public'::regnamespace
            AND (t.typtype IN ('d', 'e', 'r')
              OR (t.typtype = 'b' AND t.typcategory <> 'A')
              OR (t.typtype = 'c' AND EXISTS (SELECT 1 FROM pg_catalog.pg_class c
                                              WHERE c.oid = t.typrelid AND c.relkind = 'c')))
            AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_depend d
                            WHERE d.classid = 'pg_catalog.pg_type'::regclass AND d.objid = t.oid AND d.deptype = 'e')
          UNION ALL
          SELECT 'table or sequence ' || c.relname || ' owned by ' || pg_catalog.pg_get_userbyid(c.relowner)
          FROM pg_catalog.pg_class c
          WHERE c.relnamespace = 'public'::regnamespace
            AND c.relkind IN ('r', 'p', 'S')
            AND c.relowner <> application_owner
            AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_depend d
                            WHERE d.classid = 'pg_catalog.pg_class'::regclass AND d.objid = c.oid AND d.deptype = 'e')) found;

    IF offenders IS NOT NULL THEN
        RAISE EXCEPTION E'The public schema holds objects that Jube does not create, or tables with another owner than "VersionInfo". Move them or correct their owner, then run the script again. Nothing was changed.\n%', offenders;
    END IF;
END
$$;

ALTER SCHEMA public RENAME TO jube;

CREATE SCHEMA public;
ALTER SCHEMA public OWNER TO pg_database_owner;
GRANT USAGE ON SCHEMA public TO PUBLIC;
COMMENT ON SCHEMA public IS 'standard public schema';

DO $$
DECLARE
    extension record;
    role_name text;
BEGIN
    FOR extension IN
        SELECT e.extname, e.extrelocatable
        FROM pg_catalog.pg_extension e
        WHERE e.extnamespace = 'jube'::regnamespace
    LOOP
        IF NOT extension.extrelocatable THEN
            RAISE EXCEPTION 'The extension % cannot be moved to the public schema. Nothing was changed.', extension.extname;
        END IF;

        EXECUTE format('ALTER EXTENSION %I SET SCHEMA public', extension.extname);
    END LOOP;

    REVOKE ALL ON SCHEMA jube FROM PUBLIC;

    FOREACH role_name IN ARRAY ARRAY['jube_app', 'jube_reporting', 'jube_migration', 'jube_purge']
    LOOP
        IF EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname = role_name) THEN
            EXECUTE format('ALTER ROLE %I SET search_path = jube, public', role_name);
        END IF;
    END LOOP;
END
$$;

DO $$
DECLARE
    stored record;
    found bigint;
BEGIN
    FOR stored IN
        SELECT c.table_name, c.column_name
        FROM information_schema.columns c
        WHERE c.table_schema = 'jube'
          AND (c.table_name, c.column_name) IN (
            ('VisualisationRegistryDatasource', 'Command'),
            ('CaseWorkflowFilter', 'FilterSql'),
            ('CaseWorkflowFormValidator', 'Sql'),
            ('CaseWorkflowForm', 'Sql'),
            ('CaseWorkflowDisplay', 'Sql'),
            ('CaseWorkflowAction', 'Sql'),
            ('CaseWorkflowStatus', 'Sql'),
            ('CaseWorkflowMacro', 'Sql'),
            ('CaseWorkflowChecklistItem', 'ShowSql'),
            ('CaseWorkflowChecklistItem', 'ValidateSql'),
            ('ExhaustiveSearchInstance', 'FilterSql'))
        ORDER BY c.table_name, c.column_name
    LOOP
        EXECUTE format('SELECT count(*) FROM jube.%I WHERE %I ~* %L', stored.table_name, stored.column_name,
                       '(\mpublic|"public")\s*\.')
        INTO found;

        RAISE NOTICE 'Stored SQL naming public. in "%"."%": % row(s)', stored.table_name, stored.column_name, found;
    END LOOP;
END
$$;

COMMIT;

\echo The application is now in the schema jube. Add Search Path=jube,public to every Jube connection string before starting a node. A node started without it refuses to start.
