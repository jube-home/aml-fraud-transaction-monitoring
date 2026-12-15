CREATE
OR REPLACE FUNCTION pg_temp.default_guid(p_tenant integer, p_generation integer, p_basis text)
RETURNS uuid
LANGUAGE sql
IMMUTABLE
AS $fn$
SELECT md5('jube-default:' || p_tenant::text || ':' || p_generation::text || ':' || p_basis) ::uuid
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_guard(p_tenant integer, p_role uuid)
RETURNS void
LANGUAGE plpgsql
AS $fn$
BEGIN
    IF
p_tenant IS NULL OR NOT EXISTS (SELECT 1 FROM "TenantRegistry" t WHERE t."Id" = p_tenant AND coalesce(t."Deleted", 0) = 0) THEN
        RAISE EXCEPTION 'The tenant does not exist.';
END IF;

    IF
p_role IS NULL OR NOT EXISTS (SELECT 1 FROM "RoleRegistry" r
                                     WHERE r."Guid" = p_role
                                       AND r."TenantRegistryId" = p_tenant
                                       AND coalesce(r."Deleted", 0) = 0) THEN
        RAISE EXCEPTION 'The role does not belong to the tenant.';
END IF;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_pristine(p_registry integer)
RETURNS boolean
LANGUAGE plpgsql
AS $fn$
DECLARE
r record;
BEGIN
SELECT x."Guid", x."CreatedDate", x."Version", x."UpdatedDate", x."Deleted"
INTO r
FROM "VisualisationRegistry" x
WHERE x."Id" = p_registry;

IF
NOT FOUND OR coalesce(r."Deleted", 0) <> 0 OR r."Version" IS DISTINCT FROM 1 OR r."UpdatedDate" IS NOT NULL THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT 1 FROM "VisualisationRegistryDatasource" d
               WHERE d."VisualisationRegistryId" = p_registry
                 AND (coalesce(d."Deleted", 0) <> 0 OR d."Version" IS DISTINCT FROM 1
                      OR d."UpdatedDate" IS NOT NULL OR d."CreatedDate" IS DISTINCT FROM r."CreatedDate")) THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT 1 FROM "VisualisationRegistryParameter" p
               WHERE p."VisualisationRegistryId" = p_registry
                 AND (coalesce(p."Deleted", 0) <> 0 OR p."Version" IS DISTINCT FROM 1
                      OR p."UpdatedDate" IS NOT NULL OR p."CreatedDate" IS DISTINCT FROM r."CreatedDate")) THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT 1 FROM "VisualisationRegistryDatasourceSeries" s
               JOIN "VisualisationRegistryDatasource" d ON d."Id" = s."VisualisationRegistryDatasourceId"
               WHERE d."VisualisationRegistryId" = p_registry AND s."Deleted" <> 0) THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT 1 FROM "VisualisationRegistryRole" g
               WHERE g."VisualisationRegistryGuid" = r."Guid"
                 AND (coalesce(g."Deleted", 0) <> 0 OR g."CreatedDate" IS DISTINCT FROM r."CreatedDate")) THEN
        RETURN false;
END IF;

RETURN true;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_copy_one(p_template integer, p_tenant integer, p_user text,
    p_role uuid, p_names jsonb, p_generation integer, p_now timestamp)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
t record;
    v_name
text;
    v_description
text;
    v_renamed
boolean := false;
    v_guid
uuid;
    v_id
integer;
BEGIN
SELECT x."Id",
       x."Guid",
       x."Key",
       x."Name",
       x."Description",
       x."ContextKindId",
       x."Columns",
       x."ColumnWidth",
       x."RowHeight"
INTO t
FROM "DefaultVisualisationRegistry" x
WHERE x."Id" = p_template;

v_name
:= coalesce(nullif(p_names #>> ARRAY[t."Key", 'Name'], ''), t."Name");
    v_description
:= coalesce(nullif(p_names #>> ARRAY[t."Key", 'Description'], ''), t."Description");

    IF
EXISTS (SELECT 1 FROM "VisualisationRegistry" r
               WHERE r."TenantRegistryId" = p_tenant
                 AND coalesce(r."Deleted", 0) = 0
                 AND lower(r."Name") = lower(v_name)) THEN
        v_name := v_name || ' (default)';
        v_renamed
:= true;
END IF;

    v_guid
:= pg_temp.default_guid(p_tenant, p_generation, t."Guid"::text);

INSERT INTO "VisualisationRegistry" ("Name", "Description", "CreatedUser", "Active", "Locked", "CreatedDate",
                                     "TenantRegistryId",
                                     "Columns", "ColumnWidth", "RowHeight", "Version", "Guid", "ContextKindId",
                                     "Deleted", "DefaultTemplateGuid")
VALUES (v_name, v_description, p_user, 1, 0, p_now, p_tenant,
        t."Columns", t."ColumnWidth", t."RowHeight", 1, v_guid, t."ContextKindId", 0, t."Guid") RETURNING "Id"
INTO v_id;

INSERT INTO "VisualisationRegistryRole" ("Guid", "VisualisationRegistryGuid", "RoleRegistryGuid", "CreatedDate",
                                         "CreatedUser", "Deleted", "Version")
VALUES (pg_temp.default_guid(p_tenant, p_generation,
                             'VisualisationRegistryRole:' || v_guid::text || '/' || p_role::text),
        v_guid, p_role, p_now, p_user, 0, 1);

INSERT INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Description", "Active", "Locked",
                                              "CreatedDate",
                                              "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue",
                                              "Required", "Guid")
SELECT v_id,
       p."Name",
       coalesce(nullif(p_names #>> ARRAY[p."Key", 'Description'], ''), p."Description"),
       1,
       0,
       p_now,
       p_user,
       0,
       1,
       p."DataTypeId",
       p."DefaultValue",
       p."Required",
       pg_temp.default_guid(p_tenant, p_generation, p."Guid"::text)
FROM "DefaultVisualisationRegistryParameter" p
WHERE p."DefaultVisualisationRegistryId" = t."Id"
  AND p."Deleted" = 0
ORDER BY p."Id";

INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Description", "Active", "Locked",
                                               "CreatedDate",
                                               "CreatedUser", "Deleted", "Version", "Command", "Priority",
                                               "IncludeGrid", "ColumnSpan", "RowSpan", "ColumnStart", "RowStart",
                                               "DisplayKindId", "TemplateText", "Guid")
SELECT v_id,
       coalesce(nullif(p_names #>> ARRAY[d."Key", 'Name'], ''), d."Name"),
       coalesce(nullif(p_names #>> ARRAY[d."Key", 'Description'], ''), d."Description"),
       1,
       0,
       p_now,
       p_user,
       0,
       1,
       d."Command",
       d."Priority",
       d."IncludeGrid",
       d."ColumnSpan",
       d."RowSpan",
       d."ColumnStart",
       d."RowStart",
       d."DisplayKindId",
       d."TemplateText",
       pg_temp.default_guid(p_tenant, p_generation, d."Guid"::text)
FROM "DefaultVisualisationRegistryDatasource" d
WHERE d."DefaultVisualisationRegistryId" = t."Id"
  AND d."Deleted" = 0
ORDER BY d."Id";

INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId",
                                                     "Ordinal", "RoleId", "RoleOrder", "GridHidden", "Deleted")
SELECT x."Id",
       s."Name",
       s."DataTypeId",
       s."Ordinal",
       s."RoleId",
       s."RoleOrder",
       s."GridHidden",
       0
FROM "DefaultVisualisationRegistryDatasourceSeries" s
         JOIN "DefaultVisualisationRegistryDatasource" d ON d."Id" = s."DefaultVisualisationRegistryDatasourceId"
         JOIN "VisualisationRegistryDatasource" x ON x."VisualisationRegistryId" = v_id
    AND x."Guid" = pg_temp.default_guid(p_tenant, p_generation, d."Guid"::text)
WHERE d."DefaultVisualisationRegistryId" = t."Id"
  AND d."Deleted" = 0
  AND s."Deleted" = 0
ORDER BY d."Id", s."Ordinal", s."Id";

RETURN jsonb_build_object('guid', v_guid, 'name', v_name, 'renamed', v_renamed);
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_provision(p_tenant integer, p_user text, p_role uuid,
    p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
v_now timestamp := now() at time zone 'utc';
    t
record;
    v_copy
jsonb;
    v_copied
integer := 0;
    v_renamed
jsonb := '[]'::jsonb;
BEGIN
    PERFORM
pg_temp.default_visualisation_guard(p_tenant, p_role);

FOR t IN
SELECT x."Id"
FROM "DefaultVisualisationRegistry" x
WHERE x."Deleted" = 0
ORDER BY x."SortOrder", x."Id" LOOP
        v_copy := pg_temp.default_visualisation_copy_one(t."Id", p_tenant, p_user, p_role, coalesce(p_names, '{}'::jsonb), p_generation, v_now);
v_copied
:= v_copied + 1;

        IF
(v_copy ->> 'renamed')::boolean THEN
            v_renamed := v_renamed || to_jsonb(v_copy ->> 'name');
END IF;
END LOOP;

RETURN jsonb_build_object('copied', v_copied, 'replaced', 0, 'renamed', v_renamed, 'kept', '[]'::jsonb);
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_preview(p_tenant integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
t record;
    c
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
    v_found
boolean;
    v_any_edited
boolean;
BEGIN
FOR t IN
SELECT x."Id", x."Guid"
FROM "DefaultVisualisationRegistry" x
WHERE x."Deleted" = 0 LOOP
        v_templates := v_templates + 1;
v_found
:= false;
        v_any_edited
:= false;

FOR c IN
SELECT r."Id", r."Name"
FROM "VisualisationRegistry" r
WHERE r."TenantRegistryId" = p_tenant
  AND r."DefaultTemplateGuid" = t."Guid"
  AND coalesce(r."Deleted", 0) = 0 LOOP
            v_found := true;

IF
NOT pg_temp.default_visualisation_pristine(c."Id") THEN
                v_any_edited := true;
                v_edited_names
:= v_edited_names || to_jsonb(c."Name");
END IF;
END LOOP;

        IF
NOT v_found THEN
            v_missing := v_missing + 1;
        ELSIF
v_any_edited THEN
            v_edited := v_edited + 1;
ELSE
            v_pristine := v_pristine + 1;
END IF;
END LOOP;

RETURN jsonb_build_object('templates', v_templates, 'pristine', v_pristine, 'edited', v_edited,
                          'missing', v_missing, 'editedNames', v_edited_names);
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_retire(p_tenant integer, p_registry integer, p_user text, p_now timestamp)
RETURNS void
LANGUAGE plpgsql
AS $fn$
DECLARE
v_guid uuid;
BEGIN
SELECT x."Guid"
INTO v_guid
FROM "VisualisationRegistry" x
WHERE x."Id" = p_registry
  AND x."TenantRegistryId" = p_tenant;

IF
v_guid IS NULL THEN
        RETURN;
END IF;

UPDATE "VisualisationRegistryDatasourceSeries" s
SET "Deleted"     = 1,
    "DeletedDate" = p_now,
    "DeletedUser" = p_user FROM "VisualisationRegistryDatasource" d
WHERE d."Id" = s."VisualisationRegistryDatasourceId" AND d."VisualisationRegistryId" = p_registry AND s."Deleted" = 0;

UPDATE "VisualisationRegistryRole" g
SET "Deleted"     = 1,
    "DeletedDate" = p_now,
    "DeletedUser" = p_user
WHERE g."VisualisationRegistryGuid" = v_guid
  AND coalesce(g."Deleted", 0) = 0;

UPDATE "VisualisationRegistryDatasource" d
SET "Deleted"     = 1,
    "DeletedDate" = p_now,
    "DeletedUser" = p_user
WHERE d."VisualisationRegistryId" = p_registry
  AND coalesce(d."Deleted", 0) = 0;

UPDATE "VisualisationRegistryParameter" p
SET "Deleted"     = 1,
    "DeletedDate" = p_now,
    "DeletedUser" = p_user
WHERE p."VisualisationRegistryId" = p_registry
  AND coalesce(p."Deleted", 0) = 0;

UPDATE "VisualisationRegistry" r
SET "Deleted"     = 1,
    "DeletedDate" = p_now,
    "DeletedUser" = p_user
WHERE r."Id" = p_registry
  AND r."TenantRegistryId" = p_tenant;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_carry_grants(p_tenant integer, p_generation integer, p_user text,
    p_now timestamp, p_template integer, p_old_registry uuid, p_new_registry uuid)
RETURNS void
LANGUAGE plpgsql
AS $fn$
BEGIN
INSERT INTO "VisualisationRegistryRole" ("Guid", "VisualisationRegistryGuid", "RoleRegistryGuid", "CreatedDate",
                                         "CreatedUser", "Deleted", "Version")
SELECT pg_temp.default_guid(p_tenant, p_generation,
                            'VisualisationRegistryRole:' || p_new_registry::text || '/' || g."RoleRegistryGuid"::text),
       p_new_registry,
       g."RoleRegistryGuid",
       p_now,
       p_user,
       0,
       1
FROM (SELECT DISTINCT o."RoleRegistryGuid"
      FROM "VisualisationRegistryRole" o
      WHERE o."VisualisationRegistryGuid" = p_old_registry
        AND (coalesce(o."Deleted", 0) = 0 OR o."DeletedDate" = p_now)) g
WHERE NOT EXISTS (SELECT 1
                  FROM "VisualisationRegistryRole" n
                  WHERE n."VisualisationRegistryGuid" = p_new_registry
                    AND n."RoleRegistryGuid" = g."RoleRegistryGuid"
                    AND coalesce(n."Deleted", 0) = 0);
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_visualisation_reset(p_tenant integer, p_user text, p_role uuid,
    p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
v_now timestamp := now() at time zone 'utc';
    t
record;
    c
record;
    v_copy
jsonb;
    v_found
boolean;
    v_retired_guid
uuid;
    v_replaced
integer := 0;
    v_copied
integer := 0;
    v_kept
jsonb := '[]'::jsonb;
    v_renamed
jsonb := '[]'::jsonb;
    v_kept_name
text;
    v_kept_base
text;
    v_suffix
integer;
BEGIN
    PERFORM
pg_temp.default_visualisation_guard(p_tenant, p_role);

FOR t IN
SELECT x."Id", x."Guid"
FROM "DefaultVisualisationRegistry" x
WHERE x."Deleted" = 0
ORDER BY x."SortOrder", x."Id" LOOP
        v_found := false;
v_retired_guid
:= NULL;

FOR c IN
SELECT r."Id", r."Guid", r."Name"
FROM "VisualisationRegistry" r
WHERE r."TenantRegistryId" = p_tenant
  AND r."DefaultTemplateGuid" = t."Guid"
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LOOP
            v_found := true;

IF
pg_temp.default_visualisation_pristine(c."Id") THEN
                PERFORM pg_temp.default_visualisation_retire(p_tenant, c."Id", p_user, v_now);
                v_retired_guid
:= c."Guid";
                v_replaced
:= v_replaced + 1;
ELSE
                v_kept_base := c."Name" || ' (kept ' || to_char(v_now, 'YYYY-MM-DD HH24:MI') || ')';
                v_kept_name
:= v_kept_base;
                v_suffix
:= 1;

                WHILE
EXISTS (SELECT 1 FROM "VisualisationRegistry" r
                              WHERE r."TenantRegistryId" = p_tenant
                                AND coalesce(r."Deleted", 0) = 0
                                AND lower(r."Name") = lower(v_kept_name)) LOOP
                    v_suffix := v_suffix + 1;
                    v_kept_name
:= v_kept_base || ' ' || v_suffix::text;
END LOOP;

INSERT INTO "VisualisationRegistryVersion" ("VisualisationRegistryId", "Name", "Description", "Active", "Locked",
                                            "ContextKindId",
                                            "Columns", "ColumnWidth", "RowHeight", "CreatedUser", "CreatedDate",
                                            "UpdatedUser", "UpdatedDate", "Deleted",
                                            "DeletedUser", "DeletedDate", "Version", "DefaultTemplateGuid")
SELECT r."Id",
       r."Name",
       r."Description",
       r."Active",
       r."Locked",
       r."ContextKindId",
       r."Columns",
       r."ColumnWidth",
       r."RowHeight",
       r."CreatedUser",
       r."CreatedDate",
       r."UpdatedUser",
       r."UpdatedDate",
       r."Deleted",
       r."DeletedUser",
       r."DeletedDate",
       r."Version",
       r."DefaultTemplateGuid"
FROM "VisualisationRegistry" r
WHERE r."Id" = c."Id"
  AND r."TenantRegistryId" = p_tenant;

UPDATE "VisualisationRegistry" r
SET "Name"                = v_kept_name,
    "DefaultTemplateGuid" = NULL,
    "UpdatedDate"         = v_now,
    "UpdatedUser"         = p_user,
    "Version"             = coalesce(r."Version", 0) + 1
WHERE r."Id" = c."Id"
  AND r."TenantRegistryId" = p_tenant;

v_kept
:= v_kept || to_jsonb(v_kept_name);
END IF;
END LOOP;

        v_copy
:= pg_temp.default_visualisation_copy_one(t."Id", p_tenant, p_user, p_role, coalesce(p_names, '{}'::jsonb), p_generation, v_now);

        IF
(v_copy ->> 'renamed')::boolean THEN
            v_renamed := v_renamed || to_jsonb(v_copy ->> 'name');
END IF;

        IF
NOT v_found THEN
            v_copied := v_copied + 1;
END IF;

        IF
v_retired_guid IS NOT NULL THEN
            PERFORM pg_temp.default_visualisation_carry_grants(p_tenant, p_generation, p_user, v_now, t."Id",
                v_retired_guid, (v_copy ->> 'guid')::uuid);

UPDATE "CaseWorkflow" w
SET "VisualisationRegistryGuid" = (v_copy ->> 'guid')::uuid, "UpdatedDate" = v_now, "UpdatedUser" = p_user
WHERE w."TenantRegistryId" = p_tenant
  AND w."VisualisationRegistryGuid" = v_retired_guid
  AND coalesce (w."Deleted"
    , 0) = 0;
END IF;
END LOOP;

RETURN jsonb_build_object('copied', v_copied, 'replaced', v_replaced, 'renamed', v_renamed, 'kept', v_kept);
END
$fn$;
