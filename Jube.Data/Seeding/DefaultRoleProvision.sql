CREATE
OR REPLACE FUNCTION pg_temp.default_guid(p_tenant integer, p_generation integer, p_basis text)
RETURNS uuid
LANGUAGE sql
IMMUTABLE
AS $fn$
SELECT md5('jube-default:' || p_tenant::text || ':' || p_generation::text || ':' || p_basis) ::uuid
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_guard(p_tenant integer)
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
OR REPLACE FUNCTION pg_temp.default_role_permissions(p_template integer)
RETURNS TABLE ("PermissionSpecificationId" integer)
LANGUAGE sql
STABLE
AS $fn$
SELECT s."Id"
FROM "PermissionSpecification" s
WHERE (SELECT x."EveryPermission" FROM "DefaultRoleRegistry" x WHERE x."Id" = p_template) = 1
  AND s."Id" NOT IN (27, 41, 42, 43)
  AND s."Name" NOT LIKE 'Deleted - %'
UNION
SELECT p."PermissionSpecificationId"
FROM "DefaultRoleRegistryPermission" p
WHERE p."DefaultRoleRegistryId" = p_template
  AND p."Deleted" = 0
    $fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_effective(p_role integer)
RETURNS TABLE ("PermissionSpecificationId" integer)
LANGUAGE sql
STABLE
AS $fn$
SELECT DISTINCT p."PermissionSpecificationId"
FROM "RoleRegistryPermission" p
WHERE p."RoleRegistryId" = p_role
  AND coalesce(p."Deleted", 0) = 0
  AND coalesce(p."Active", 1) = 1
    $fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_pristine(p_role integer, p_template integer)
RETURNS boolean
LANGUAGE plpgsql
AS $fn$
BEGIN
    IF
NOT EXISTS (SELECT 1 FROM "RoleRegistry" r JOIN "DefaultRoleRegistry" t ON t."Id" = p_template
                   WHERE r."Id" = p_role AND r."Name" = t."Name") THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT "PermissionSpecificationId" FROM pg_temp.default_role_permissions(p_template)
               EXCEPT SELECT "PermissionSpecificationId" FROM pg_temp.default_role_effective(p_role)) THEN
        RETURN false;
END IF;

    IF
EXISTS (SELECT "PermissionSpecificationId" FROM pg_temp.default_role_effective(p_role)
               EXCEPT SELECT "PermissionSpecificationId" FROM pg_temp.default_role_permissions(p_template)) THEN
        RETURN false;
END IF;

RETURN true;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_insert_permissions(p_tenant integer, p_generation integer, p_user text,
    p_now timestamp, p_role integer, p_role_guid uuid, p_template integer)
RETURNS void
LANGUAGE plpgsql
AS $fn$
BEGIN
INSERT INTO "RoleRegistryPermission" ("Guid", "PermissionSpecificationId", "RoleRegistryId", "Active", "Locked",
                                      "CreatedDate", "CreatedUser",
                                      "Deleted", "Version")
SELECT pg_temp.default_guid(p_tenant, p_generation, 'RoleRegistryPermission:' ||
                                                    p_role_guid::text || '/' || x."PermissionSpecificationId"::text),
       x."PermissionSpecificationId",
       p_role,
       1,
       0,
       p_now,
       p_user,
       0,
       1
FROM pg_temp.default_role_permissions(p_template) x
ORDER BY x."PermissionSpecificationId";
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_create(p_template integer, p_tenant integer, p_user text, p_names jsonb,
    p_generation integer, p_now timestamp)
RETURNS integer
LANGUAGE plpgsql
AS $fn$
DECLARE
t record;
    v_guid
uuid;
    v_id
integer;
BEGIN
SELECT x."Id", x."Guid", x."Key", x."Name", x."Description"
INTO t
FROM "DefaultRoleRegistry" x
WHERE x."Id" = p_template;

v_guid
:= pg_temp.default_guid(p_tenant, p_generation, t."Guid"::text);

INSERT INTO "RoleRegistry" ("Guid", "Name", "Description", "Active", "Locked", "Deleted", "Version", "TenantRegistryId",
                            "CreatedDate",
                            "CreatedUser", "DefaultTemplateGuid")
VALUES (v_guid, t."Name", coalesce(nullif(p_names #>> ARRAY[t."Key", 'Description'], ''), t."Description"), 1, 0, 0, 1,
        p_tenant,
        p_now, p_user, t."Guid") RETURNING "Id"
INTO v_id;

PERFORM
pg_temp.default_role_insert_permissions(p_tenant, p_generation, p_user, p_now, v_id, v_guid, p_template);

RETURN v_id;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_provision(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
v_now timestamp := now() at time zone 'utc';
    t
record;
    c
record;
    v_first
boolean;
    v_copied
integer := 0;
    v_kept
jsonb := '[]'::jsonb;
    v_skipped
jsonb := '[]'::jsonb;
BEGIN
    PERFORM
pg_temp.default_role_guard(p_tenant);

FOR t IN
SELECT x."Id", x."Guid", x."Name"
FROM "DefaultRoleRegistry" x
WHERE x."Deleted" = 0
ORDER BY x."SortOrder", x."Id" LOOP
        v_first := true;

FOR c IN
SELECT r."Id", r."Name"
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" = p_tenant
  AND coalesce(r."Deleted", 0) = 0
  AND lower(r."Name") = lower(t."Name")
ORDER BY r."Id" LOOP
            IF v_first THEN
UPDATE "RoleRegistry" r
SET "DefaultTemplateGuid" = t."Guid"
WHERE r."Id" = c."Id"
  AND r."TenantRegistryId" = p_tenant
  AND r."DefaultTemplateGuid" IS NULL;

v_kept
:= v_kept || to_jsonb(c."Name");
                v_first
:= false;
ELSE
                v_skipped := v_skipped || to_jsonb(c."Name");
END IF;
END LOOP;

        IF
v_first THEN
            PERFORM pg_temp.default_role_create(t."Id", p_tenant, p_user, coalesce(p_names, '{}'::jsonb), p_generation, v_now);
            v_copied
:= v_copied + 1;
END IF;
END LOOP;

RETURN jsonb_build_object('copied', v_copied, 'replaced', 0, 'renamed', '[]'::jsonb, 'kept', v_kept, 'skipped',
                          v_skipped);
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_preview(p_tenant integer)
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
FROM "DefaultRoleRegistry" x
WHERE x."Deleted" = 0 LOOP
        v_templates := v_templates + 1;
v_found
:= false;
        v_any_edited
:= false;

FOR c IN
SELECT r."Id", r."Name"
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" = p_tenant
  AND r."DefaultTemplateGuid" = t."Guid"
  AND coalesce(r."Deleted", 0) = 0 LOOP
            v_found := true;

IF
NOT pg_temp.default_role_pristine(c."Id", t."Id") THEN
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
OR REPLACE FUNCTION pg_temp.default_role_restore_permissions(p_tenant integer, p_generation integer, p_user text, p_now timestamp,
    p_role integer, p_template integer)
RETURNS boolean
LANGUAGE plpgsql
AS $fn$
DECLARE
v_role_guid uuid;
    v_changed
boolean := false;
    q
record;
BEGIN
SELECT r."Guid"
INTO v_role_guid
FROM "RoleRegistry" r
WHERE r."Id" = p_role
  AND r."TenantRegistryId" = p_tenant;

FOR q IN
SELECT p."Id", p."PermissionSpecificationId"
FROM "RoleRegistryPermission" p
WHERE p."RoleRegistryId" = p_role
  AND coalesce(p."Deleted", 0) = 0
  AND coalesce(p."Active", 1) = 1
  AND p."PermissionSpecificationId" NOT IN
      (SELECT "PermissionSpecificationId" FROM pg_temp.default_role_permissions(p_template))
ORDER BY p."Id" LOOP
INSERT
INTO "RoleRegistryPermissionVersion" ("RoleRegistryPermissionId", "Guid", "RoleRegistryId", "PermissionSpecificationId",
                                      "Active", "Locked",
                                      "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted",
                                      "DeletedUser", "DeletedDate", "InheritedId", "Version")
SELECT p."Id",
       p."Guid",
       p."RoleRegistryId",
       p."PermissionSpecificationId",
       p."Active",
       p."Locked",
       p."CreatedDate",
       p."CreatedUser",
       p."UpdatedDate",
       p."UpdatedUser",
       p."Deleted",
       p."DeletedUser",
       p."DeletedDate",
       p."InheritedId",
       p."Version"
FROM "RoleRegistryPermission" p
WHERE p."Id" = q."Id";

UPDATE "RoleRegistryPermission" p
SET "Deleted"     = 1,
    "DeletedDate" = p_now,
    "DeletedUser" = p_user,
    "UpdatedDate" = p_now,
    "UpdatedUser" = p_user,
    "Version"     = coalesce(p."Version", 0) + 1
WHERE p."Id" = q."Id"
  AND p."RoleRegistryId" = p_role;

v_changed
:= true;
END LOOP;

FOR q IN
SELECT p."Id"
FROM "RoleRegistryPermission" p
WHERE p."RoleRegistryId" = p_role
  AND coalesce(p."Deleted", 0) = 0
  AND coalesce(p."Active", 1) <> 1
  AND p."PermissionSpecificationId" IN
      (SELECT "PermissionSpecificationId" FROM pg_temp.default_role_permissions(p_template))
ORDER BY p."Id" LOOP
INSERT
INTO "RoleRegistryPermissionVersion" ("RoleRegistryPermissionId", "Guid", "RoleRegistryId", "PermissionSpecificationId",
                                      "Active", "Locked",
                                      "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted",
                                      "DeletedUser", "DeletedDate", "InheritedId", "Version")
SELECT p."Id",
       p."Guid",
       p."RoleRegistryId",
       p."PermissionSpecificationId",
       p."Active",
       p."Locked",
       p."CreatedDate",
       p."CreatedUser",
       p."UpdatedDate",
       p."UpdatedUser",
       p."Deleted",
       p."DeletedUser",
       p."DeletedDate",
       p."InheritedId",
       p."Version"
FROM "RoleRegistryPermission" p
WHERE p."Id" = q."Id";

UPDATE "RoleRegistryPermission" p
SET "Active"      = 1,
    "UpdatedDate" = p_now,
    "UpdatedUser" = p_user,
    "Version"     = coalesce(p."Version", 0) + 1
WHERE p."Id" = q."Id"
  AND p."RoleRegistryId" = p_role;

v_changed
:= true;
END LOOP;

INSERT INTO "RoleRegistryPermission" ("Guid", "PermissionSpecificationId", "RoleRegistryId", "Active", "Locked",
                                      "CreatedDate", "CreatedUser",
                                      "Deleted", "Version")
SELECT pg_temp.default_guid(p_tenant, p_generation, 'RoleRegistryPermission:' ||
                                                    v_role_guid::text || '/' || x."PermissionSpecificationId"::text || '/' || p_now::text),
       x."PermissionSpecificationId",
       p_role,
       1,
       0,
       p_now,
       p_user,
       0,
       1
FROM pg_temp.default_role_permissions(p_template) x
WHERE x."PermissionSpecificationId" NOT IN
      (SELECT "PermissionSpecificationId" FROM pg_temp.default_role_effective(p_role))
ORDER BY x."PermissionSpecificationId";

IF
FOUND THEN
        v_changed := true;
END IF;

RETURN v_changed;
END
$fn$;

CREATE
OR REPLACE FUNCTION pg_temp.default_role_reset(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
v_now timestamp := now() at time zone 'utc';
    t
record;
    c
record;
    a
record;
    v_found
boolean;
    v_changed
boolean;
    v_replaced
integer := 0;
    v_copied
integer := 0;
    v_kept
jsonb := '[]'::jsonb;
    v_skipped
jsonb := '[]'::jsonb;
BEGIN
    PERFORM
pg_temp.default_role_guard(p_tenant);

FOR t IN
SELECT x."Id", x."Guid", x."Name"
FROM "DefaultRoleRegistry" x
WHERE x."Deleted" = 0
ORDER BY x."SortOrder", x."Id" LOOP
        v_found := false;

FOR c IN
SELECT r."Id", r."Name", r."Locked"
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" = p_tenant
  AND r."DefaultTemplateGuid" = t."Guid"
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LOOP
            v_found := true;

IF
coalesce(c."Locked", 0) = 1 THEN
                v_skipped := v_skipped || to_jsonb(c."Name");
CONTINUE;
END IF;

            v_changed
:= pg_temp.default_role_restore_permissions(p_tenant, p_generation, p_user, v_now, c."Id", t."Id");

            IF
c."Name" <> t."Name" THEN
                IF EXISTS (SELECT 1 FROM "RoleRegistry" r
                           WHERE r."TenantRegistryId" = p_tenant AND coalesce(r."Deleted", 0) = 0 AND r."Id" <> c."Id"
                             AND lower(r."Name") = lower(t."Name")) THEN
                    v_skipped := v_skipped || to_jsonb(c."Name");
ELSE
                    INSERT INTO "RoleRegistryVersion" ("RoleRegistryId", "Name", "Description", "Active", "Locked", "Deleted", "CreatedDate", "CreatedUser",
                        "UpdatedDate", "UpdatedUser", "Version", "TenantRegistryId", "DefaultTemplateGuid")
SELECT r."Id",
       r."Name",
       r."Description",
       r."Active",
       r."Locked",
       r."Deleted",
       r."CreatedDate",
       r."CreatedUser",
       r."UpdatedDate",
       r."UpdatedUser",
       r."Version",
       r."TenantRegistryId",
       r."DefaultTemplateGuid"
FROM "RoleRegistry" r
WHERE r."Id" = c."Id"
  AND r."TenantRegistryId" = p_tenant;

UPDATE "RoleRegistry" r
SET "Name"        = t."Name",
    "UpdatedDate" = v_now,
    "UpdatedUser" = p_user,
    "Version"     = coalesce(r."Version", 0) + 1
WHERE r."Id" = c."Id"
  AND r."TenantRegistryId" = p_tenant;

v_changed
:= true;
END IF;
END IF;

            IF
v_changed THEN
                v_replaced := v_replaced + 1;
END IF;
END LOOP;

        IF
NOT v_found THEN
SELECT r."Id", r."Name"
INTO a
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" = p_tenant
  AND coalesce(r."Deleted", 0) = 0
  AND r."DefaultTemplateGuid" IS NULL
  AND lower(r."Name") = lower(t."Name")
ORDER BY r."Id" LIMIT 1;

IF
FOUND THEN
UPDATE "RoleRegistry" r
SET "DefaultTemplateGuid" = t."Guid"
WHERE r."Id" = a."Id"
  AND r."TenantRegistryId" = p_tenant
  AND r."DefaultTemplateGuid" IS NULL;

v_kept
:= v_kept || to_jsonb(a."Name");
ELSE
                PERFORM pg_temp.default_role_create(t."Id", p_tenant, p_user, coalesce(p_names, '{}'::jsonb), p_generation, v_now);
                v_copied
:= v_copied + 1;
END IF;
END IF;
END LOOP;

RETURN jsonb_build_object('copied', v_copied, 'replaced', v_replaced, 'renamed', '[]'::jsonb, 'kept', v_kept, 'skipped',
                          v_skipped);
END
$fn$;
