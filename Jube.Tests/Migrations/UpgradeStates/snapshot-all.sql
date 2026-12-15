-- Run on a state database after its fixture and after SeedStates/snapshot.sql, before this tree's migrations. Keeps every row of
-- every base table of the public schema: by id where the table has an Id column, as a multiset of row hashes where it has not.
-- Records the catalogue (tables, columns, types), the highest id per table, and which rows belong to a client rather than to the
-- example content a fresh version 1 install ships, so the assertions can tell "the migration changed a client's row" apart.
CREATE TABLE seedproof.before_all
(
    table_name text   NOT NULL,
    id         bigint NOT NULL,
    guid       uuid,
    tenant_id  integer,
    content    jsonb  NOT NULL,
    PRIMARY KEY (table_name, id)
);
CREATE TABLE seedproof.before_bag
(
    table_name text   NOT NULL,
    row_md5    text   NOT NULL,
    n          bigint NOT NULL,
    PRIMARY KEY (table_name, row_md5)
);
CREATE TABLE seedproof.tables
(
    table_name text PRIMARY KEY,
    has_id     boolean NOT NULL
);
CREATE TABLE seedproof.columns
(
    table_name  text NOT NULL,
    column_name text NOT NULL,
    data_type   text NOT NULL,
    PRIMARY KEY (table_name, column_name)
);
CREATE TABLE seedproof.max_id
(
    table_name text PRIMARY KEY,
    max_id     bigint NOT NULL
);
CREATE TABLE seedproof.owner
(
    table_name text   NOT NULL,
    id         bigint NOT NULL,
    owner      text   NOT NULL,
    PRIMARY KEY (table_name, id)
);
CREATE TABLE seedproof.client_tenant
(
    id integer PRIMARY KEY
);
CREATE TABLE seedproof.client_model
(
    id   integer PRIMARY KEY,
    guid uuid
);
CREATE TABLE seedproof.client_workflow
(
    id   integer PRIMARY KEY,
    guid uuid
);
CREATE TABLE seedproof.client_case
(
    id integer PRIMARY KEY
);
CREATE TABLE seedproof.client_role
(
    id   integer PRIMARY KEY,
    guid uuid
);
CREATE TABLE seedproof.client_user
(
    name text PRIMARY KEY
);
CREATE TABLE seedproof.client_entry
(
    guid uuid PRIMARY KEY
);
CREATE TABLE seedproof.renames
(
    old_name text PRIMARY KEY,
    new_name text NOT NULL
);
CREATE TABLE seedproof.upgrade_allowed
(
    table_name  text NOT NULL,
    column_name text NOT NULL,
    predicate   text NOT NULL,
    w           text NOT NULL,
    why         text NOT NULL,
    PRIMARY KEY (table_name, column_name, w)
);
CREATE TABLE seedproof.upgrade_type_allowed
(
    table_name  text NOT NULL,
    column_name text NOT NULL,
    why         text NOT NULL,
    PRIMARY KEY (table_name, column_name)
);
CREATE TABLE seedproof.additions
(
    entry         text PRIMARY KEY,
    table_pattern text    NOT NULL,
    class         char(1) NOT NULL CHECK (class IN ('A', 'B')),
    predicate     text    NOT NULL,
    why           text    NOT NULL
);

INSERT INTO seedproof.tables (table_name, has_id)
SELECT c.relname,
       EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = c.oid AND a.attname = 'Id' AND NOT a.attisdropped)
FROM pg_class c
         JOIN pg_namespace n ON n.oid = c.relnamespace AND n.nspname = 'public'
WHERE c.relkind IN ('r', 'p');

INSERT INTO seedproof.columns (table_name, column_name, data_type)
SELECT c.table_name, c.column_name, c.data_type
FROM information_schema.columns c
         JOIN seedproof.tables t ON t.table_name = c.table_name
WHERE c.table_schema = 'public';

DO
$snapshot$
DECLARE
v_table text;
    v_has_id
boolean;
    v_has_tenant
boolean;
BEGIN
FOR v_table, v_has_id IN
SELECT t.table_name, t.has_id
FROM seedproof.tables t LOOP
        IF v_has_id THEN
            v_has_tenant := EXISTS (SELECT 1 FROM seedproof.columns c WHERE c.table_name = v_table AND c.column_name = 'TenantRegistryId');

EXECUTE format('INSERT INTO seedproof.before_all (table_name, id, guid, tenant_id, content) SELECT %L, t."Id", '
                   ||
               'CASE WHEN (to_jsonb(t) ->> ''Guid'') ~ ''^[0-9a-fA-F-]{36}$'' THEN (to_jsonb(t) ->> ''Guid'')::uuid END, '
                   || '%s, to_jsonb(t) FROM %I t',
               v_table, CASE WHEN v_has_tenant THEN 't."TenantRegistryId"' ELSE 'NULL' END, v_table);

EXECUTE format('INSERT INTO seedproof.max_id SELECT %L, coalesce(max(t."Id"), 0) FROM %I t', v_table, v_table);
ELSE
            EXECUTE format('INSERT INTO seedproof.before_bag (table_name, row_md5, n) SELECT %L, md5(to_jsonb(t)::text), count(*) '
                || 'FROM %I t GROUP BY 2', v_table, v_table);
END IF;
END LOOP;
END
$snapshot$;

INSERT INTO seedproof.renames (old_name, new_name)
SELECT t.table_name, regexp_replace(t.table_name, '^AdvancedAnalytics', 'AskJoobyAnalytics')
FROM seedproof.tables t
WHERE t.table_name ~ '^AdvancedAnalytics(Instance|TrainedModel)'
UNION ALL
SELECT t.table_name, regexp_replace(t.table_name, '^Redis', 'Resp')
FROM seedproof.tables t
WHERE t.table_name ~ '^Redis'
UNION ALL
SELECT 'ExportPeek', 'PreservationDiff' WHERE EXISTS (SELECT 1 FROM seedproof.tables t WHERE t.table_name = 'ExportPeek');

WITH example_tenant AS (SELECT coalesce(
                                       (SELECT m."TenantRegistryId"
                                        FROM "EntityAnalysisModel" m
                                                 JOIN "TenantRegistry" t ON t."Id" = m."TenantRegistryId"
                                        WHERE m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'
                                          AND coalesce(m."Deleted", 0) = 0
                                          AND coalesce(t."Deleted", 0) = 0
                                        ORDER BY m."Id" LIMIT 1),
        (SELECT t."Id" FROM "TenantRegistry" t WHERE t."Landlord" = 1 AND coalesce(t."Deleted", 0) = 0 ORDER BY t."Id" LIMIT 1),
        (SELECT min(t."Id") FROM "TenantRegistry" t WHERE coalesce(t."Deleted", 0) = 0)) AS id)
INSERT
INTO seedproof.client_tenant (id)
SELECT t."Id"
FROM "TenantRegistry" t,
     example_tenant e
WHERE t."Id" IS DISTINCT
FROM e.id;

INSERT INTO seedproof.client_model (id, guid)
SELECT m."Id", m."Guid"
FROM "EntityAnalysisModel" m
WHERE m."Guid" IS DISTINCT
FROM '90c425fd-101a-420b-91d1-cb7a24a969cc';

INSERT INTO seedproof.client_workflow (id, guid)
SELECT w."Id", w."Guid"
FROM "CaseWorkflow" w
WHERE w."EntityAnalysisModelId" IN (SELECT id FROM seedproof.client_model)
   OR lower(w."Name") IS DISTINCT
FROM lower ('Detailed Account Financial Transactions Cases');

INSERT INTO seedproof.client_case (id)
SELECT c."Id"
FROM "Case" c
WHERE c."CaseWorkflowGuid" IN (SELECT guid FROM seedproof.client_workflow);

INSERT INTO seedproof.client_role (id, guid)
SELECT r."Id", r."Guid"
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" IN (SELECT id FROM seedproof.client_tenant)
   OR r."Name" IS DISTINCT
FROM 'Administrator';

INSERT INTO seedproof.client_user (name)
SELECT DISTINCT u."Name"
FROM "UserRegistry" u
WHERE u."Name" IS NOT NULL
  AND (u."RoleRegistryGuid" IN (SELECT guid FROM seedproof.client_role) OR u."Name" IS DISTINCT FROM 'Administrator');

INSERT INTO seedproof.client_entry (guid)
SELECT DISTINCT a."EntityAnalysisModelInstanceEntryGuid"
FROM "Archive" a
WHERE a."EntityAnalysisModelId" IN (SELECT id FROM seedproof.client_model)
  AND a."EntityAnalysisModelInstanceEntryGuid" IS NOT NULL;

CREATE FUNCTION seedproof.references_client(r jsonb) RETURNS text
    LANGUAGE sql STABLE AS $f$
SELECT concat_ws(', ',
                 CASE WHEN (r ->> 'TenantRegistryId') ~ '^\d+$' AND (r ->> 'TenantRegistryId')::integer IN (SELECT id FROM seedproof.client_tenant)
             THEN 'client tenant ' || (r ->> 'TenantRegistryId') END,
                 CASE WHEN (r ->> 'EntityAnalysisModelId') ~ '^\d+$' AND (r ->> 'EntityAnalysisModelId')::integer IN (SELECT id FROM seedproof.client_model)
             THEN 'client model ' || (r ->> 'EntityAnalysisModelId') END,
                 CASE WHEN (r ->> 'EntityAnalysisModelGuid') ~ '^[0-9a-fA-F-]{36}$'
                     AND (r ->> 'EntityAnalysisModelGuid')::uuid IN (SELECT guid FROM seedproof.client_model WHERE guid IS NOT NULL)
             THEN 'client model ' || (r ->> 'EntityAnalysisModelGuid') END,
                 CASE WHEN (r ->> 'CaseWorkflowId') ~ '^\d+$' AND (r ->> 'CaseWorkflowId')::integer IN (SELECT id FROM seedproof.client_workflow)
             THEN 'client workflow ' || (r ->> 'CaseWorkflowId') END,
                 CASE WHEN (r ->> 'CaseWorkflowGuid') ~ '^[0-9a-fA-F-]{36}$'
                     AND (r ->> 'CaseWorkflowGuid')::uuid IN (SELECT guid FROM seedproof.client_workflow WHERE guid IS NOT NULL)
             THEN 'client workflow ' || (r ->> 'CaseWorkflowGuid') END,
                 CASE WHEN (r ->> 'CaseId') ~ '^\d+$' AND (r ->> 'CaseId')::integer IN (SELECT id FROM seedproof.client_case)
             THEN 'client case ' || (r ->> 'CaseId') END,
                 CASE WHEN (r ->> 'RoleRegistryId') ~ '^\d+$' AND (r ->> 'RoleRegistryId')::integer IN (SELECT id FROM seedproof.client_role)
             THEN 'client role ' || (r ->> 'RoleRegistryId') END,
                 CASE WHEN (r ->> 'RoleRegistryGuid') ~ '^[0-9a-fA-F-]{36}$'
                     AND (r ->> 'RoleRegistryGuid')::uuid IN (SELECT guid FROM seedproof.client_role WHERE guid IS NOT NULL)
             THEN 'client role ' || (r ->> 'RoleRegistryGuid') END,
                 CASE WHEN (r ->> 'EntityAnalysisModelInstanceEntryGuid') ~ '^[0-9a-fA-F-]{36}$'
                     AND (r ->> 'EntityAnalysisModelInstanceEntryGuid')::uuid IN (SELECT guid FROM seedproof.client_entry)
             THEN 'client archive entry ' || (r ->> 'EntityAnalysisModelInstanceEntryGuid') END)
           $f$;

INSERT INTO seedproof.owner (table_name, id, owner)
SELECT b.table_name,
       b.id,
       CASE
           WHEN seedproof.references_client(b.content) <> ''
               OR (b.table_name = 'EntityAnalysisModel' AND b.id IN (SELECT id FROM seedproof.client_model))
               OR (b.table_name = 'CaseWorkflow' AND b.id IN (SELECT id FROM seedproof.client_workflow))
               OR (b.table_name = 'Case' AND b.id IN (SELECT id FROM seedproof.client_case))
               OR (b.table_name = 'RoleRegistry' AND b.id IN (SELECT id FROM seedproof.client_role))
               OR (b.table_name = 'TenantRegistry' AND b.id IN (SELECT id FROM seedproof.client_tenant))
               OR (b.table_name = 'UserRegistry' AND b.content ->> 'Name' IN (SELECT name FROM seedproof.client_user))
               THEN 'client'
           ELSE 'example' END
FROM seedproof.before_all b;

SELECT count(*) AS rows_kept, count(DISTINCT table_name) AS tables_kept
FROM seedproof.before_all;
