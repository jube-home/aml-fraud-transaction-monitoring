-- Run on a state database after its fixture and before this tree's migrations. Keeps every row of the model, workflow,
-- visualisation, role, tenant, user and approval families as JSON, keyed by table and id.
DROP SCHEMA IF EXISTS seedproof CASCADE;
CREATE SCHEMA seedproof;
CREATE TABLE seedproof.before
(
    table_name text    NOT NULL,
    id         integer NOT NULL,
    guid       uuid,
    content    jsonb   NOT NULL,
    PRIMARY KEY (table_name, id)
);
CREATE TABLE seedproof.allowed
(
    table_name  text NOT NULL,
    column_name text NOT NULL,
    why         text NOT NULL,
    PRIMARY KEY (table_name, column_name)
);
CREATE TABLE seedproof.allowed_counts
(
    table_name text PRIMARY KEY,
    why        text NOT NULL
);
CREATE TABLE seedproof.pending_by_design
(
    table_name text NOT NULL,
    row_guid   uuid NOT NULL,
    why        text NOT NULL,
    PRIMARY KEY (table_name, row_guid)
);
CREATE TABLE seedproof.expected
(
    seed_key text PRIMARY KEY
);

DO
$snapshot$
DECLARE
v_table text;
BEGIN
FOR v_table IN
SELECT c.relname
FROM pg_class c
         JOIN pg_namespace n ON n.oid = c.relnamespace AND n.nspname = 'public'
WHERE c.relkind = 'r'
  AND c.relname ~ '^(EntityAnalysisModel|EntityAnalysisInlineScript|CaseWorkflow|VisualisationRegistry|RoleRegistry|TenantRegistry|UserRegistry|UserInTenant|EntityApproval|PermissionSpecification|ExhaustiveSearchInstance)'
          AND EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = c.oid AND a.attname = 'Id' AND NOT a.attisdropped)
    LOOP
        EXECUTE format('INSERT INTO seedproof.before (table_name, id, guid, content) SELECT %L, t."Id", '
            || '(to_jsonb(t) ->> ''Guid'')::uuid, to_jsonb(t) FROM %I t', v_table, v_table);
END LOOP;
END
$snapshot$;

CREATE TABLE seedproof.counts
(
    table_name text PRIMARY KEY,
    row_count  bigint NOT NULL
);

DO
$counts$
DECLARE
v_table text;
BEGIN
FOR v_table IN
SELECT c.relname
FROM pg_class c
         JOIN pg_namespace n ON n.oid = c.relnamespace AND n.nspname = 'public'
WHERE c.relkind = 'r' LOOP
        EXECUTE format('INSERT INTO seedproof.counts SELECT %L, count(*) FROM %I', v_table, v_table);
END LOOP;
END
$counts$;

SELECT count(*) AS rows_kept, count(DISTINCT table_name) AS tables_kept
FROM seedproof.before;
