CREATE
OR REPLACE FUNCTION pg_temp.default_guid(p_tenant integer, p_generation integer, p_basis text)
RETURNS uuid
LANGUAGE sql
IMMUTABLE
AS $fn$
SELECT md5('jube-default:' || p_tenant::text || ':' || p_generation::text || ':' || p_basis) ::uuid
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_guard(p_tenant integer)
RETURNS void
LANGUAGE plpgsql
AS $fn$
BEGIN
    IF
p_tenant IS NULL OR NOT EXISTS (SELECT 1 FROM "TenantRegistry" t WHERE t."Id" = p_tenant AND coalesce(t."Deleted", 0) = 0) THEN
        RAISE EXCEPTION 'The tenant does not exist.';
END IF;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_state(p_definition integer, p_hash text)
RETURNS text
LANGUAGE plpgsql
AS $fn$
DECLARE
v record;
    v_catalogue_suspended
boolean;
    v_installed
boolean;
BEGIN
SELECT x."StatusId", x."ContentHash", x."SubmittedUser", x."DecisionReason"
INTO v
FROM "ProcessDefinitionVersion" x
WHERE x."ProcessDefinitionId" = p_definition
  AND coalesce(x."Deleted", 0) = 0
ORDER BY x."VersionNumber" DESC LIMIT 1;

IF
NOT FOUND OR v."SubmittedUser" IS DISTINCT FROM 'Administrator' OR v."DecisionReason" IS NULL THEN
        RETURN 'edited';
END IF;

    v_catalogue_suspended
:= v."StatusId" = 7 AND (
        left(v."DecisionReason", length('The document no longer passes deployment guard version')) = 'The document no longer passes deployment guard version'
        OR v."DecisionReason" = 'The stored document no longer matches the hash recorded at upload.');

    v_installed
:= left(v."DecisionReason", length('Installed by Jube.')) = 'Installed by Jube.';

    IF
v_catalogue_suspended THEN
        RETURN 'outdated';
END IF;

    IF
NOT v_installed OR v."StatusId" <> 3 THEN
        RETURN 'edited';
END IF;

    IF
v."ContentHash" = p_hash THEN
        RETURN 'pristine';
END IF;

RETURN 'outdated';
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_insert_version(p_definition integer, p_number integer, p_template integer,
    p_description text, p_user text, p_now timestamp)
RETURNS integer
LANGUAGE plpgsql
AS $fn$
DECLARE
v_id integer;
BEGIN
INSERT INTO "ProcessDefinitionVersion" ("ProcessDefinitionId", "VersionNumber", "StatusId", "Content", "ContentHash",
                                        "GuardVersion",
                                        "HistoryTimeToLiveDays", "TopicsJson", "CalledKeysJson", "DecisionKeysJson",
                                        "RunAsUser", "RequiredPermissionsJson",
                                        "SubmittedUser", "SubmittedDate", "DecidedUser", "DecidedDate",
                                        "DecisionReason", "CreatedDate", "CreatedUser", "Deleted")
SELECT p_definition,
       p_number,
       3,
       t."Content",
       t."ContentHash",
       t."GuardVersion",
       t."HistoryTimeToLiveDays",
       t."TopicsJson",
       t."CalledKeysJson",
       t."DecisionKeysJson",
       t."RunAsUser",
       '[]',
       'Administrator',
       p_now,
       'Administrator',
       p_now,
       'Installed by Jube. ' || p_description,
       p_now,
       p_user,
       0
FROM "DefaultProcessDefinition" t
WHERE t."Id" = p_template RETURNING "Id"
INTO v_id;

RETURN v_id;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_apply(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
v_now timestamp := now() at time zone 'utc';
    t
record;
    d
record;
    v_name
text;
    v_description
text;
    v_state
text;
    v_latest
integer;
    v_inserted
integer;
    v_definition
integer;
    v_copied
integer := 0;
    v_replaced
integer := 0;
    v_kept
jsonb := '[]'::jsonb;
    v_skipped
jsonb := '[]'::jsonb;
BEGIN
    PERFORM
pg_temp.default_process_guard(p_tenant);

FOR t IN
SELECT x."Id",
       x."Guid",
       x."Key",
       x."KindId",
       x."ProcessTypeId",
       x."Name",
       x."Description",
       x."ContentHash"
FROM "DefaultProcessDefinition" x
WHERE x."Deleted" = 0
ORDER BY x."SortOrder", x."Id" LOOP
        v_name := left(coalesce(nullif(p_names #>> ARRAY[t."Key", 'Name'], ''), t."Name"), 100);
v_description
:= coalesce(nullif(p_names #>> ARRAY[t."Key", 'Description'], ''), t."Description");

SELECT x."Id", x."DefaultTemplateGuid", x."ProcessTypeId", x."Name"
INTO d
FROM "ProcessDefinition" x
WHERE x."TenantRegistryId" = p_tenant
  AND x."KindId" = t."KindId"
  AND x."DefinitionKey" = t."Key"
  AND coalesce(x."Deleted", 0) = 0
ORDER BY x."Id" LIMIT 1;

IF
NOT FOUND THEN
            INSERT INTO "ProcessDefinition" ("Guid", "TenantRegistryId", "DefinitionKey", "KindId", "Name", "CreatedDate", "CreatedUser",
                "Deleted", "ProcessTypeId", "DefaultTemplateGuid")
            VALUES (pg_temp.default_guid(p_tenant, p_generation, t."Guid"::text), p_tenant, t."Key", t."KindId", v_name, v_now, p_user,
                0, t."ProcessTypeId", t."Guid")
            RETURNING "Id" INTO v_definition;

            PERFORM
pg_temp.default_process_insert_version(v_definition, 1, t."Id", v_description, p_user, v_now);
            v_copied
:= v_copied + 1;

CONTINUE;
END IF;

        v_state
:= pg_temp.default_process_state(d."Id", t."ContentHash");

        IF
d."DefaultTemplateGuid" IS NULL AND v_state = 'edited' THEN
            v_skipped := v_skipped || to_jsonb(v_name);

CONTINUE;
END IF;

        IF
d."DefaultTemplateGuid" IS DISTINCT FROM t."Guid" AND v_state <> 'edited' THEN
UPDATE "ProcessDefinition"
SET "DefaultTemplateGuid" = t."Guid"
WHERE "Id" = d."Id"
  AND "TenantRegistryId" = p_tenant;
END IF;

        IF
d."ProcessTypeId" IS NULL AND t."ProcessTypeId" IS NOT NULL AND v_state <> 'edited' THEN
UPDATE "ProcessDefinition"
SET "ProcessTypeId" = t."ProcessTypeId"
WHERE "Id" = d."Id"
  AND "TenantRegistryId" = p_tenant
  AND "ProcessTypeId" IS NULL;
END IF;

        IF
v_state = 'edited' THEN
            v_kept := v_kept || to_jsonb(d."Name");
        ELSIF
v_state = 'outdated' THEN
SELECT max(x."VersionNumber")
INTO v_latest
FROM "ProcessDefinitionVersion" x
WHERE x."ProcessDefinitionId" = d."Id"
  AND coalesce(x."Deleted", 0) = 0;

v_inserted
:= pg_temp.default_process_insert_version(d."Id", v_latest + 1, t."Id", v_description, p_user, v_now);

UPDATE "ProcessDefinitionVersion"
SET "StatusId" = 6
WHERE "ProcessDefinitionId" = d."Id"
  AND "Id" <> v_inserted
  AND coalesce("Deleted", 0) = 0
  AND "StatusId" = 3;

v_replaced
:= v_replaced + 1;
END IF;
END LOOP;

RETURN jsonb_build_object('copied', v_copied, 'replaced', v_replaced, 'renamed', '[]'::jsonb, 'kept', v_kept, 'skipped',
                          v_skipped);
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_provision(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE sql
AS $fn$
SELECT pg_temp.default_process_apply(p_tenant, p_user, coalesce(p_names, '{}'::jsonb), p_generation)
           $fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_reset(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE sql
AS $fn$
SELECT pg_temp.default_process_apply(p_tenant, p_user, coalesce(p_names, '{}'::jsonb), p_generation)
           $fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_process_preview(p_tenant integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
t record;
    d
record;
    v_templates
integer := 0;
    v_pristine
integer := 0;
    v_edited
integer := 0;
    v_missing
integer := 0;
    v_edited_names
jsonb := '[]'::jsonb;
BEGIN
FOR t IN
SELECT x."Id", x."Key", x."KindId", x."ContentHash"
FROM "DefaultProcessDefinition" x
WHERE x."Deleted" = 0 LOOP
        v_templates := v_templates + 1;

SELECT x."Id", x."Name"
INTO d
FROM "ProcessDefinition" x
WHERE x."TenantRegistryId" = p_tenant
  AND x."KindId" = t."KindId"
  AND x."DefinitionKey" = t."Key"
  AND coalesce(x."Deleted", 0) = 0
ORDER BY x."Id" LIMIT 1;

IF
NOT FOUND THEN
            v_missing := v_missing + 1;
        ELSIF
pg_temp.default_process_state(d."Id", t."ContentHash") = 'edited' THEN
            v_edited := v_edited + 1;
            v_edited_names
:= v_edited_names || to_jsonb(d."Name");
ELSE
            v_pristine := v_pristine + 1;
END IF;
END LOOP;

RETURN jsonb_build_object('templates', v_templates, 'pristine', v_pristine, 'edited', v_edited,
                          'missing', v_missing, 'editedNames', v_edited_names);
END
$fn$;
