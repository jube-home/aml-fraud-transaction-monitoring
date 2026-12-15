-- SeedAnchors.Sql: the prelude every seed migration and boot-time seeder executes first, in its own transaction.
-- Idempotent (CREATE OR REPLACE in pg_temp). The last statement calls pg_temp.seed_begin().
-- TargetId: 1 their example model, 2 the demonstration copy, 3 not applied.

CREATE
OR REPLACE FUNCTION pg_temp.seed_guid(p_table text, p_key text) RETURNS uuid LANGUAGE sql IMMUTABLE AS $f$
SELECT md5('jube-seed:' || p_table || ':' || p_key) ::uuid
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_example_guid() RETURNS uuid LANGUAGE sql IMMUTABLE AS $f$
SELECT '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_example_name() RETURNS text LANGUAGE sql IMMUTABLE AS $f$
SELECT 'Detailed Account Financial Transactions'::text
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_example_workflow_name() RETURNS text LANGUAGE sql IMMUTABLE AS $f$
SELECT 'Detailed Account Financial Transactions Cases'::text
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_copy_guid() RETURNS uuid LANGUAGE sql IMMUTABLE AS $f$
SELECT pg_temp.seed_guid('EntityAnalysisModel', pg_temp.seed_example_name() || ' (Demonstration)')
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_tenant() RETURNS integer LANGUAGE plpgsql STABLE AS $f$
DECLARE
v_tenant integer;
BEGIN
SELECT m."TenantRegistryId"
INTO v_tenant
FROM "EntityAnalysisModel" m
         JOIN "TenantRegistry" t ON t."Id" = m."TenantRegistryId" AND coalesce(t."Deleted", 0) = 0
WHERE m."Guid" = pg_temp.seed_example_guid()
  AND coalesce(m."Deleted", 0) = 0
ORDER BY m."Id" LIMIT 1;

IF
v_tenant IS NULL THEN
SELECT t."Id"
INTO v_tenant
FROM "TenantRegistry" t
WHERE t."Landlord" = 1
  AND coalesce(t."Deleted", 0) = 0
ORDER BY t."Id" LIMIT 1;
END IF;

    IF
v_tenant IS NULL THEN
SELECT t."Id"
INTO v_tenant
FROM "TenantRegistry" t
WHERE coalesce(t."Deleted", 0) = 0
ORDER BY t."Id" LIMIT 1;
END IF;

RETURN v_tenant;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_target() RETURNS integer LANGUAGE plpgsql STABLE AS $f$
DECLARE
v_target integer;
BEGIN
SELECT p."TargetId"
INTO v_target
FROM "SeedProvenance" p
WHERE p."SeedKey" = 'jube-seed:Target'
  AND p."TableName" = 'SeedUnit'
  AND p."Deleted" = 0
ORDER BY p."Id" DESC LIMIT 1;

RETURN coalesce(v_target, 1);
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_model_guid() RETURNS uuid LANGUAGE sql STABLE AS $f$
SELECT CASE pg_temp.seed_target() WHEN 2 THEN pg_temp.seed_copy_guid() ELSE pg_temp.seed_example_guid() END
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_model_name() RETURNS text LANGUAGE sql STABLE AS $f$
SELECT pg_temp.seed_example_name() || CASE pg_temp.seed_target() WHEN 2 THEN ' (Demonstration)' ELSE '' END
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_workflow_name() RETURNS text LANGUAGE sql STABLE AS $f$
SELECT pg_temp.seed_example_workflow_name() || CASE pg_temp.seed_target() WHEN 2 THEN ' (Demonstration)' ELSE '' END
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_model_key(p_table text, p_key text) RETURNS uuid LANGUAGE sql STABLE AS $f$
SELECT pg_temp.seed_guid(p_table, pg_temp.seed_model_name() || '/' || p_key)
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_model_id() RETURNS integer LANGUAGE sql STABLE AS $f$
SELECT m."Id"
FROM "EntityAnalysisModel" m
WHERE m."Guid" = pg_temp.seed_model_guid()
  AND coalesce(m."Deleted", 0) = 0
ORDER BY m."Id" LIMIT 1
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_workflow_id() RETURNS integer LANGUAGE sql STABLE AS $f$
SELECT w."Id"
FROM "CaseWorkflow" w
WHERE w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND lower(w."Name") = lower(pg_temp.seed_workflow_name())
  AND coalesce(w."Deleted", 0) = 0
ORDER BY w."Id" LIMIT 1
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_workflow_guid() RETURNS uuid LANGUAGE sql STABLE AS $f$
SELECT w."Guid"
FROM "CaseWorkflow" w
WHERE w."Id" = pg_temp.seed_workflow_id()
    $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_status_guid(p_name text) RETURNS uuid LANGUAGE sql STABLE AS $f$
SELECT s."Guid"
FROM "CaseWorkflowStatus" s
WHERE s."CaseWorkflowId" = pg_temp.seed_workflow_id()
  AND s."Name" = p_name
  AND coalesce(s."Deleted", 0) = 0
ORDER BY s."Id" LIMIT 1
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_role_id() RETURNS integer LANGUAGE sql STABLE AS $f$
SELECT r."Id"
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" = pg_temp.seed_tenant()
  AND r."Name" = 'Administrator'
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LIMIT 1
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_role_guid() RETURNS uuid LANGUAGE sql STABLE AS $f$
SELECT r."Guid"
FROM "RoleRegistry" r
WHERE r."Id" = pg_temp.seed_role_id()
    $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_natural(p_table text, p_guid uuid) RETURNS text LANGUAGE plpgsql STABLE AS $f$
DECLARE
v_key text;
BEGIN
EXECUTE format(
        'SELECT w."Name" || ''/'' || t."Name" FROM %I t JOIN "CaseWorkflow" w ON w."Id" = t."CaseWorkflowId" WHERE t."Guid" = $1 ORDER BY t."Id" LIMIT 1',
        p_table) INTO v_key USING p_guid;

RETURN coalesce(v_key, p_guid::text);
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_kind_table(p_kind integer) RETURNS text LANGUAGE sql IMMUTABLE AS $f$
SELECT (ARRAY['EntityAnalysisModel', 'EntityAnalysisModelList', 'EntityAnalysisModelListValue',
        'EntityAnalysisModelDictionary',
        'EntityAnalysisModelDictionaryKvp', 'EntityAnalysisModelRequestXpath', 'EntityAnalysisModelInlineScript',
        'EntityAnalysisModelInlineFunction', 'EntityAnalysisModelGatewayRule', 'EntityAnalysisModelSanction',
        'EntityAnalysisModelAbstractionRule', 'EntityAnalysisModelAbstractionCalculation',
        'EntityAnalysisModelTtlCounter',
        'EntityAnalysisModelHttpAdaptation', 'ExhaustiveSearchInstance', 'EntityAnalysisModelActivationRule',
        'EntityAnalysisModelTag',
        'AskJoobyAnalyticsInstance', 'EntityAnalysisModelResponseElevationRange', 'EntityAnalysisModelGraphRecall',
        'EntityAnalysisModelSvirfd', 'EntityAnalysisModelOverride', 'EntityAnalysisModelActivationRuleOverride',
        'EntityAnalysisModelHoldDecision',
        'EntityAnalysisModelReleaseHook'])[p_kind]
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_table_kind(p_table text) RETURNS integer LANGUAGE sql IMMUTABLE AS $f$
SELECT k
FROM generate_series(1, 25) k
WHERE pg_temp.seed_kind_table(k) = p_table
    $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_approval(p_tenant integer, p_kind integer, p_entity integer) RETURNS void LANGUAGE plpgsql AS $f$
DECLARE
v_guid uuid;
BEGIN
    IF
EXISTS (SELECT 1 FROM "EntityApproval" a
               WHERE a."EntityApprovalKindId" = p_kind AND a."EntityId" = p_entity AND a."EntityVersion" = 1) THEN
        RETURN;
END IF;

EXECUTE format('SELECT t."Guid" FROM %I t WHERE t."Id" = $1',
               pg_temp.seed_kind_table(p_kind)) INTO v_guid USING p_entity;

INSERT INTO "EntityApproval" ("TenantRegistryId", "EntityApprovalKindId", "EntityId", "EntityVersion", "StateId",
                              "CreatedDate",
                              "CreatedUser", "Guid")
VALUES (p_tenant, p_kind, p_entity, 1, 1, now() at time zone 'utc', 'Administrator',
        pg_temp.seed_guid('EntityApproval',
                          pg_temp.seed_kind_table(p_kind) || '/' || coalesce(v_guid::text, p_entity::text) || '/1'));
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_strip(p_row jsonb) RETURNS jsonb LANGUAGE sql IMMUTABLE AS $f$
SELECT p_row - ARRAY['Id',
       'Guid',
       'TenantRegistryId',
       'InheritedId',
       'ImportId',
       'Version',
       'Deleted',
       'DeletedDate',
       'DeletedUser',
       'CreatedDate',
       'CreatedUser',
       'UpdatedDate',
       'UpdatedUser',
       'ActivationCounter',
       'ActivationCounterDate',
       'EvaluationCounter',
       'ForcedActivationCounter',
       'Compiled',
       'CompileError']
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_content(p_table text, p_id integer) RETURNS jsonb LANGUAGE plpgsql STABLE AS $f$
DECLARE
v_row jsonb;
BEGIN
EXECUTE format('SELECT to_jsonb(t) FROM %I t WHERE t."Id" = $1', p_table) INTO v_row USING p_id;
RETURN pg_temp.seed_strip(v_row);
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_matches(p_recorded jsonb, p_current jsonb) RETURNS boolean LANGUAGE sql IMMUTABLE AS $f$
SELECT p_recorded IS NOT NULL AND p_current IS NOT NULL
           AND NOT EXISTS (SELECT 1
                           FROM jsonb_each(p_recorded) r
                           WHERE p_current ? r.key AND p_current - > r.key IS DISTINCT FROM r.value)
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_is_as_seeded(p_table text, p_guid uuid) RETURNS boolean LANGUAGE plpgsql STABLE AS $f$
DECLARE
v_recorded jsonb;
    v_current
jsonb;
BEGIN
SELECT p."Content"
INTO v_recorded
FROM "SeedProvenance" p
WHERE p."TableName" = p_table
  AND p."RowGuid" = p_guid
  AND p."Deleted" = 0
ORDER BY p."Id" DESC LIMIT 1;

IF
v_recorded IS NULL THEN
        RETURN false;
END IF;

EXECUTE format(
        'SELECT to_jsonb(t) FROM %I t WHERE t."Guid" = $1 AND coalesce(t."Deleted", 0) = 0 ORDER BY t."Id" LIMIT 1',
        p_table)
    INTO v_current USING p_guid;

RETURN pg_temp.seed_matches(v_recorded, pg_temp.seed_strip(v_current));
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_record(p_seed_key text, p_table text, p_id integer) RETURNS void LANGUAGE plpgsql AS $f$
DECLARE
v_guid uuid;
    v_content
jsonb := pg_temp.seed_content(p_table, p_id);
    v_target
integer := pg_temp.seed_target();
BEGIN
EXECUTE format('SELECT t."Guid" FROM %I t WHERE t."Id" = $1', p_table) INTO v_guid USING p_id;

IF
v_guid IS NULL THEN
        RETURN;
END IF;

UPDATE "SeedProvenance"
SET "Content"     = v_content,
    "ContentHash" = md5(v_content::text),
    "UpdatedDate" = now() at time zone 'utc',
    "UpdatedUser" = 'Administrator'
WHERE "TableName" = p_table
  AND "RowGuid" = v_guid
  AND "Deleted" = 0;

IF
NOT FOUND THEN
        INSERT INTO "SeedProvenance" ("TenantRegistryId", "SeedKey", "TableName", "RowGuid", "ContentHash", "Content", "TargetId",
            "CreatedDate", "CreatedUser", "Deleted")
        VALUES (pg_temp.seed_tenant(), p_seed_key, p_table, v_guid, md5(v_content::text), v_content, v_target,
            now() at time zone 'utc', 'Administrator', 0);
END IF;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_unit(p_seed_key text, p_target integer, p_reason text) RETURNS void LANGUAGE plpgsql AS $f$
BEGIN
UPDATE "SeedProvenance"
SET "TargetId"    = p_target,
    "Reason"      = p_reason,
    "UpdatedDate" = now() at time zone 'utc',
    "UpdatedUser" = 'Administrator'
WHERE "SeedKey" = p_seed_key
  AND "TableName" = 'SeedUnit'
  AND "Deleted" = 0
  AND ("TargetId" IS DISTINCT FROM p_target OR "Reason" IS DISTINCT FROM p_reason);

INSERT INTO "SeedProvenance" ("TenantRegistryId", "SeedKey", "TableName", "RowGuid", "TargetId", "Reason",
                              "CreatedDate",
                              "CreatedUser", "Deleted")
SELECT pg_temp.seed_tenant(),
       p_seed_key,
       'SeedUnit',
       md5(p_seed_key)::uuid, p_target,
       p_reason,
       now() at time zone 'utc',
       'Administrator',
       0 WHERE NOT EXISTS (SELECT 1 FROM "SeedProvenance" p
                      WHERE p."SeedKey" = p_seed_key AND p."TableName" = 'SeedUnit' AND p."Deleted" = 0);
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_not_applied(p_seed_key text, p_reason text) RETURNS void LANGUAGE plpgsql AS $f$
BEGIN
    IF
to_regclass('pg_temp.seed_not_applied_run') IS NULL THEN
        CREATE
TEMP TABLE seed_not_applied_run (seed_key text PRIMARY KEY);
END IF;

INSERT INTO seed_not_applied_run (seed_key)
VALUES (p_seed_key) ON CONFLICT DO NOTHING;

IF
NOT FOUND THEN
        RETURN;
END IF;

    RAISE
NOTICE 'Seed % was not applied: %', p_seed_key, p_reason;
    PERFORM
pg_temp.seed_unit(p_seed_key, 3, p_reason);

    IF
to_regclass('pg_temp.seed_mark') IS NOT NULL THEN
        INSERT INTO seed_mark (table_name, max_id) VALUES ('#not-applied:' || p_seed_key, 0) ON CONFLICT DO NOTHING;
END IF;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_skip(p_seed_key text) RETURNS boolean LANGUAGE plpgsql AS $f$
BEGIN
    IF
pg_temp.seed_tenant() IS NULL THEN
        PERFORM pg_temp.seed_not_applied(p_seed_key, 'No live tenant.');
RETURN true;
END IF;

    IF
pg_temp.seed_target() = 3 OR pg_temp.seed_model_id() IS NULL THEN
        PERFORM pg_temp.seed_not_applied(p_seed_key, 'The example model could not be resolved or recreated.');
RETURN true;
END IF;

RETURN false;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_in_use_reason() RETURNS text LANGUAGE sql STABLE AS $f$
SELECT coalesce(
               (SELECT 'The database holds archived transactions.' WHERE EXISTS (SELECT 1 FROM "Archive")),
        (SELECT 'The database holds cases.' WHERE EXISTS (SELECT 1 FROM "Case")),
        (SELECT 'The database holds a model other than the example model.' WHERE EXISTS (
            SELECT 1 FROM "EntityAnalysisModel" m
            WHERE m."Guid" IS DISTINCT FROM pg_temp.seed_example_guid() AND m."Guid" IS DISTINCT FROM pg_temp.seed_copy_guid())),
        (SELECT 'The database holds a second tenant.' WHERE (SELECT count(*) FROM "TenantRegistry") > 1),
        (SELECT 'The database holds a user other than Administrator.' WHERE EXISTS (
            SELECT 1 FROM "UserRegistry" u WHERE u."Name" IS DISTINCT FROM 'Administrator')))
           $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_in_use() RETURNS boolean LANGUAGE plpgsql AS $f$
DECLARE
v_target integer;
    v_reason
text;
BEGIN
SELECT p."TargetId"
INTO v_target
FROM "SeedProvenance" p
WHERE p."SeedKey" = 'jube-seed:Install'
  AND p."TableName" = 'SeedUnit'
  AND p."Deleted" = 0
ORDER BY p."Id" DESC LIMIT 1;

IF
v_target IS NOT NULL THEN
        RETURN v_target = 3;
END IF;

    IF
pg_temp.seed_tenant() IS NULL THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT 1 FROM "SeedProvenance" p WHERE p."SeedKey" = 'jube-seed:Target' AND p."TableName" = 'SeedUnit' AND p."Deleted" = 0) THEN
        PERFORM pg_temp.seed_unit('jube-seed:Install', 1, 'The demonstration was seeded before the database was assessed for use.');
RETURN false;
END IF;

    v_reason
:= pg_temp.seed_in_use_reason();

    IF
v_reason IS NULL THEN
        PERFORM pg_temp.seed_unit('jube-seed:Install', 1, NULL);
RETURN false;
END IF;

    PERFORM
pg_temp.seed_unit('jube-seed:Install', 3, v_reason || ' Nothing of the demonstration that is work rather than configuration is seeded.');
RETURN true;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_skip_work(p_seed_key text) RETURNS boolean LANGUAGE plpgsql AS $f$
BEGIN
    IF
pg_temp.seed_skip(p_seed_key) THEN
        RETURN true;
END IF;

    IF
pg_temp.seed_in_use() THEN
        PERFORM pg_temp.seed_not_applied(p_seed_key, 'The database is in use, so demonstration work (transactions, cases, users, conversations, queue history, further models) is not seeded.');
RETURN true;
END IF;

RETURN false;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_tables() RETURNS SETOF text LANGUAGE sql STABLE AS $f$
SELECT c.relname::text
FROM pg_class c
         JOIN pg_namespace n ON n.oid = c.relnamespace AND n.nspname = current_schema()
WHERE c.relkind = 'r'
  AND c.relname ~ '^(EntityAnalysisModel|EntityAnalysisInlineScript|CaseWorkflow|VisualisationRegistry|RoleRegistry|GraphRegistry|ExhaustiveSearchInstance)'
      AND c.relname !~ '(Version|History|Log|Snapshot|Schedule|Entry|EntryValue)$'
      AND c.relname NOT IN ('EntityAnalysisModelInstance', 'EntityAnalysisModelBacktestInstance', 'EntityAnalysisModelProcessingCounter')
      AND (SELECT count(*) FROM pg_attribute a
           WHERE a.attrelid = c.oid AND a.attname IN ('Id', 'Guid', 'Deleted') AND NOT a.attisdropped) = 3
ORDER BY 1
    $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_begin() RETURNS void LANGUAGE plpgsql AS $f$
DECLARE
v_table text;
    v_max
integer;
BEGIN
    CREATE
TEMP TABLE IF NOT EXISTS seed_mark (table_name text PRIMARY KEY, max_id integer NOT NULL) ON COMMIT DROP;
DELETE
FROM seed_mark;

FOR v_table IN
SELECT pg_temp.seed_tables() LOOP EXECUTE format('SELECT coalesce(max(t."Id"), 0) FROM %I t', v_table)
INTO v_max;
INSERT INTO seed_mark (table_name, max_id)
VALUES (v_table, v_max);
END LOOP;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_done(p_seed_key text) RETURNS void LANGUAGE plpgsql AS $f$
DECLARE
v_table text;
    v_max
integer;
    v_id
integer;
    v_guid
uuid;
    v_unowned
integer := 0;
    v_xid
text := (txid_current() % 4294967296)::text;
BEGIN
    IF
to_regclass('pg_temp.seed_mark') IS NULL THEN
        RAISE EXCEPTION 'pg_temp.seed_done(%) was called without the prelude in the same transaction.', p_seed_key;
END IF;

FOR v_table IN
SELECT pg_temp.seed_tables() LOOP
SELECT m.max_id
INTO v_max
FROM seed_mark m
WHERE m.table_name = v_table;

FOR v_id, v_guid IN EXECUTE format(
            'SELECT t."Id", t."Guid" FROM %I t WHERE t.xmin::text = $1 OR t."Id" > $2 ORDER BY t."Id"', v_table)
            USING v_xid, coalesce(v_max, 0)
        LOOP
            IF v_id > coalesce(v_max, 0)
               OR EXISTS (SELECT 1 FROM "SeedProvenance" p
                          WHERE p."TableName" = v_table AND p."RowGuid" = v_guid AND p."Deleted" = 0) THEN
                PERFORM pg_temp.seed_record(p_seed_key, v_table, v_id);
ELSE
                v_unowned := v_unowned + 1;
                RAISE
WARNING 'Seed % altered %.% (%), a row no seed owns.', p_seed_key, v_table, v_id, v_guid;
END IF;
END LOOP;
END LOOP;

    IF
v_unowned > 0 THEN
        PERFORM pg_temp.seed_unit(p_seed_key || ':altered-unowned', 3, v_unowned || ' row(s) no seed owns were altered.');
END IF;

    IF
NOT EXISTS (SELECT 1 FROM seed_mark m WHERE m.table_name = '#not-applied:' || p_seed_key) THEN
        PERFORM pg_temp.seed_unit(p_seed_key, pg_temp.seed_target(), NULL);
END IF;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_refresh(p_table text, p_columns text[]) RETURNS void LANGUAGE plpgsql AS $f$
DECLARE
v_xid text := (txid_current() % 4294967296)::text;
BEGIN
EXECUTE format($q$ WITH n AS (
            SELECT p."Id" AS id,
                   p."Content" || coalesce((SELECT jsonb_object_agg(k.key, k.value) FROM jsonb_each(to_jsonb(t)) k
                                            WHERE k.key = ANY ($1)), '{}'::jsonb) AS content
            FROM "SeedProvenance" p
            JOIN %I t ON t."Guid" = p."RowGuid"
            WHERE p."TableName" = $2 AND p."Deleted" = 0 AND t.xmin::text = $3)
        UPDATE "SeedProvenance" s SET "Content" = n.content, "ContentHash" = md5(n.content::text),
               "UpdatedDate" = now() at time zone 'utc', "UpdatedUser" = 'Administrator' FROM n WHERE s."Id" = n.id
    $q$, p_table) USING p_columns, p_table, v_xid;
END
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_supervisor() RETURNS text LANGUAGE sql STABLE AS $f$
SELECT ur."Name"
FROM "UserRegistry" ur
         JOIN "RoleRegistry" rr ON rr."Guid" = ur."RoleRegistryGuid"
         JOIN "TenantRegistry" tr ON tr."Id" = rr."TenantRegistryId"
         JOIN "UserInTenant" uit ON uit."User" = ur."Name"
WHERE ur."Name" = 'Supervisor'
  AND ur."Active" = 1
  AND coalesce(ur."PasswordLocked", 0) = 0
  AND coalesce(ur."Deleted", 0) = 0
  AND rr."Active" = 1
  AND coalesce(rr."Deleted", 0) = 0
  AND rr."TenantRegistryId" = pg_temp.seed_tenant()
  AND tr."Active" = 1
  AND coalesce(tr."Deleted", 0) = 0
  AND uit."TenantRegistryId" = pg_temp.seed_tenant()
  AND (tr."Landlord" = 1 OR EXISTS (SELECT 1
                                    FROM "RoleRegistryPermission" p
                                    WHERE p."RoleRegistryId" = rr."Id"
                                      AND p."PermissionSpecificationId" = 2
                                      AND p."Active" = 1
                                      AND coalesce(p."Deleted", 0) = 0))
ORDER BY ur."Id" LIMIT 1
$f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_override_rule() RETURNS text LANGUAGE sql STABLE AS $f$
SELECT r."Name"
FROM "EntityAnalysisModelActivationRule" r
WHERE r."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND r."EnableOverride" = 1
  AND coalesce(r."Active", 0) = 1
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LIMIT 1
$f$;

SELECT pg_temp.seed_begin();

CREATE
OR REPLACE FUNCTION pg_temp.seed_turns_conversation(p_title text, p_roots integer[]) RETURNS integer LANGUAGE plpgsql AS $f$
DECLARE
v_conversation integer;
    v_root
record;
BEGIN
INSERT INTO "AskJoobyConversation" ("TenantRegistryId", "Guid", "Title", "CreatedDate", "CreatedUser", "UpdatedDate",
                                    "UpdatedUser", "Deleted", "Version")
SELECT min(r."TenantRegistryId"),
       pg_temp.seed_guid('AskJoobyConversation', p_title),
       p_title,
       min(r."CreatedDate"),
       min(r."CreatedUser"),
       max(r."CreatedDate" + coalesce(r."DurationMs", 0) * interval '1 millisecond'),
       min(r."CreatedUser"),
       0,
       1
FROM "AskJoobyRun" r
WHERE r."Id" = ANY (p_roots) RETURNING "Id"
INTO v_conversation;

WITH RECURSIVE tree AS (SELECT r."Id"
                        FROM "AskJoobyRun" r
                        WHERE r."Id" = ANY (p_roots)
                        UNION ALL
                        SELECT c."Id"
                        FROM "AskJoobyRun" c
                                 JOIN tree t ON c."ParentAskJoobyRunId" = t."Id")
UPDATE "AskJoobyRun" r
SET "AskJoobyConversationId" = v_conversation FROM tree t
WHERE r."Id" = t."Id";

UPDATE "AskJoobyRouting" g
SET "AskJoobyConversationId" = v_conversation FROM "AskJoobyRun" r
WHERE r."Id" = ANY (p_roots) AND g."Id" = r."AskJoobyRoutingId";

FOR v_root IN
SELECT r."Id", r."Task", r."Result", r."CreatedDate", r."DurationMs"
FROM "AskJoobyRun" r
WHERE r."Id" = ANY (p_roots)
ORDER BY r."CreatedDate", r."Id" LOOP
INSERT
INTO "AskJoobyMessage" ("AskJoobyConversationId", "RoleId", "Content", "CreatedDate", "EntryTypeId")
VALUES (v_conversation, 1, v_root."Task", v_root."CreatedDate", 1);

IF
v_root."Result" IS NOT NULL THEN
            INSERT INTO "AskJoobyMessage" ("AskJoobyConversationId","RoleId","Content","CreatedDate","EntryTypeId","AskJoobyRunId")
            VALUES (v_conversation, 2, v_root."Result",
                    v_root."CreatedDate" + coalesce(v_root."DurationMs", 0) * interval '1 millisecond', 1, v_root."Id");
END IF;
END LOOP;

RETURN v_conversation;
END
$f$;
