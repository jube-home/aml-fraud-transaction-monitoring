CREATE OR REPLACE FUNCTION pg_temp.default_guid(p_tenant integer, p_generation integer, p_basis text)
RETURNS uuid
LANGUAGE sql
IMMUTABLE
AS $fn$
    SELECT md5('jube-default:' || p_tenant::text || ':' || p_generation::text || ':' || p_basis)::uuid
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_calendar_guard(p_tenant integer)
RETURNS void
LANGUAGE plpgsql
AS $fn$
BEGIN
    IF p_tenant IS NULL OR NOT EXISTS (SELECT 1 FROM "TenantRegistry" t WHERE t."Id" = p_tenant AND coalesce(t."Deleted", 0) = 0) THEN
        RAISE EXCEPTION 'The tenant does not exist.';
    END IF;
END
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_calendar_pristine(p_calendar integer, p_template integer)
RETURNS boolean
LANGUAGE plpgsql
AS $fn$
BEGIN
    IF EXISTS (SELECT d."DayOfWeekId", d."StartMinute", d."EndMinute" FROM "DefaultWorkingCalendarDay" d
               WHERE d."DefaultWorkingCalendarId" = p_template AND d."Deleted" = 0
               EXCEPT
               SELECT d."DayOfWeekId", d."StartMinute", d."EndMinute" FROM "WorkingCalendarDay" d
               WHERE d."WorkingCalendarId" = p_calendar AND d."Deleted" = 0) THEN
        RETURN false;
    END IF;

    IF EXISTS (SELECT d."DayOfWeekId", d."StartMinute", d."EndMinute" FROM "WorkingCalendarDay" d
               WHERE d."WorkingCalendarId" = p_calendar AND d."Deleted" = 0
               EXCEPT
               SELECT d."DayOfWeekId", d."StartMinute", d."EndMinute" FROM "DefaultWorkingCalendarDay" d
               WHERE d."DefaultWorkingCalendarId" = p_template AND d."Deleted" = 0) THEN
        RETURN false;
    END IF;

    RETURN (SELECT count(*) FROM "WorkingCalendarDay" d WHERE d."WorkingCalendarId" = p_calendar AND d."Deleted" = 0)
         = (SELECT count(*) FROM "DefaultWorkingCalendarDay" d WHERE d."DefaultWorkingCalendarId" = p_template AND d."Deleted" = 0);
END
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_calendar_insert_days(p_calendar integer, p_template integer)
RETURNS void
LANGUAGE plpgsql
AS $fn$
BEGIN
    INSERT INTO "WorkingCalendarDay" ("WorkingCalendarId", "DayOfWeekId", "StartMinute", "EndMinute", "Deleted")
    SELECT p_calendar, d."DayOfWeekId", d."StartMinute", d."EndMinute", 0
    FROM "DefaultWorkingCalendarDay" d
    WHERE d."DefaultWorkingCalendarId" = p_template AND d."Deleted" = 0
    ORDER BY d."DayOfWeekId", d."StartMinute", d."Id";
END
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_calendar_create(p_template integer, p_tenant integer, p_user text, p_generation integer, p_now timestamp)
RETURNS integer
LANGUAGE plpgsql
AS $fn$
DECLARE
    t record;
    v_id integer;
BEGIN
    SELECT x."Id", x."Guid", x."TimeZoneId" INTO t FROM "DefaultWorkingCalendar" x WHERE x."Id" = p_template;

    INSERT INTO "WorkingCalendar" ("Guid", "TenantRegistryId", "TimeZoneId", "CreatedUser", "CreatedDate", "Deleted", "DefaultTemplateGuid")
    VALUES (pg_temp.default_guid(p_tenant, p_generation, t."Guid"::text), p_tenant, t."TimeZoneId", p_user, p_now, 0, t."Guid")
    RETURNING "Id" INTO v_id;

    PERFORM pg_temp.default_calendar_insert_days(v_id, p_template);

    RETURN v_id;
END
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_working_calendar_provision(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
    v_now timestamp := now() at time zone 'utc';
    t record;
    c record;
    v_copied integer := 0;
    v_kept jsonb := '[]'::jsonb;
BEGIN
    PERFORM pg_temp.default_calendar_guard(p_tenant);

    FOR t IN SELECT x."Id", x."Guid", x."Key" FROM "DefaultWorkingCalendar" x WHERE x."Deleted" = 0 ORDER BY x."Id" LOOP
        SELECT w."Id" INTO c FROM "WorkingCalendar" w
        WHERE w."TenantRegistryId" = p_tenant AND w."Deleted" = 0
        ORDER BY w."Id" LIMIT 1;

        IF FOUND THEN
            UPDATE "WorkingCalendar" w SET "DefaultTemplateGuid" = t."Guid"
            WHERE w."Id" = c."Id" AND w."TenantRegistryId" = p_tenant AND w."DefaultTemplateGuid" IS NULL;

            v_kept := v_kept || to_jsonb(t."Key");
        ELSE
            PERFORM pg_temp.default_calendar_create(t."Id", p_tenant, p_user, p_generation, v_now);
            v_copied := v_copied + 1;
        END IF;
    END LOOP;

    RETURN jsonb_build_object('copied', v_copied, 'replaced', 0, 'renamed', '[]'::jsonb, 'kept', v_kept, 'skipped', '[]'::jsonb);
END
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_working_calendar_preview(p_tenant integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
    t record;
    c record;
    v_templates integer := 0;
    v_pristine integer := 0;
    v_edited integer := 0;
    v_missing integer := 0;
    v_edited_names jsonb := '[]'::jsonb;
BEGIN
    FOR t IN SELECT x."Id", x."Guid", x."Key" FROM "DefaultWorkingCalendar" x WHERE x."Deleted" = 0 LOOP
        v_templates := v_templates + 1;

        SELECT w."Id" INTO c FROM "WorkingCalendar" w
        WHERE w."TenantRegistryId" = p_tenant AND w."DefaultTemplateGuid" = t."Guid" AND w."Deleted" = 0
        ORDER BY w."Id" LIMIT 1;

        IF NOT FOUND THEN
            v_missing := v_missing + 1;
        ELSIF pg_temp.default_calendar_pristine(c."Id", t."Id") THEN
            v_pristine := v_pristine + 1;
        ELSE
            v_edited := v_edited + 1;
            v_edited_names := v_edited_names || to_jsonb(t."Key");
        END IF;
    END LOOP;

    RETURN jsonb_build_object('templates', v_templates, 'pristine', v_pristine, 'edited', v_edited,
        'missing', v_missing, 'editedNames', v_edited_names);
END
$fn$;

CREATE OR REPLACE FUNCTION pg_temp.default_working_calendar_reset(p_tenant integer, p_user text, p_names jsonb, p_generation integer)
RETURNS jsonb
LANGUAGE plpgsql
AS $fn$
DECLARE
    v_now timestamp := now() at time zone 'utc';
    t record;
    c record;
    v_copied integer := 0;
    v_replaced integer := 0;
    v_kept jsonb := '[]'::jsonb;
BEGIN
    PERFORM pg_temp.default_calendar_guard(p_tenant);

    FOR t IN SELECT x."Id", x."Guid", x."Key" FROM "DefaultWorkingCalendar" x WHERE x."Deleted" = 0 ORDER BY x."Id" LOOP
        SELECT w."Id" INTO c FROM "WorkingCalendar" w
        WHERE w."TenantRegistryId" = p_tenant AND w."Deleted" = 0
        ORDER BY w."Id" LIMIT 1;

        IF NOT FOUND THEN
            PERFORM pg_temp.default_calendar_create(t."Id", p_tenant, p_user, p_generation, v_now);
            v_copied := v_copied + 1;
        ELSIF EXISTS (SELECT 1 FROM "WorkingCalendar" w WHERE w."Id" = c."Id" AND w."DefaultTemplateGuid" IS NULL) THEN
            UPDATE "WorkingCalendar" w SET "DefaultTemplateGuid" = t."Guid"
            WHERE w."Id" = c."Id" AND w."TenantRegistryId" = p_tenant AND w."DefaultTemplateGuid" IS NULL;

            v_kept := v_kept || to_jsonb(t."Key");
        ELSIF NOT pg_temp.default_calendar_pristine(c."Id", t."Id") THEN
            UPDATE "WorkingCalendarDay" d
            SET "Deleted" = 1, "DeletedDate" = v_now, "DeletedUser" = p_user
            WHERE d."WorkingCalendarId" = c."Id" AND d."Deleted" = 0;

            PERFORM pg_temp.default_calendar_insert_days(c."Id", t."Id");

            UPDATE "WorkingCalendar" w SET "UpdatedUser" = p_user, "UpdatedDate" = v_now
            WHERE w."Id" = c."Id" AND w."TenantRegistryId" = p_tenant;

            v_replaced := v_replaced + 1;
        END IF;
    END LOOP;

    RETURN jsonb_build_object('copied', v_copied, 'replaced', v_replaced, 'renamed', '[]'::jsonb, 'kept', v_kept, 'skipped', '[]'::jsonb);
END
$fn$;
