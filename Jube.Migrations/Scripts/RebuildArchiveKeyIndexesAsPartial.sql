-- RebuildArchiveKeyIndexesAsPartial.sql
--
-- The application database role has no DELETE grant, so a removed ArchiveKey row is marked Deleted = 1 and stays in the
-- table. Every read filters on Deleted = 0, so the covering indexes of ArchiveKey should hold live rows only. This
-- script rebuilds them as partial indexes (WHERE "Deleted" = 0) without blocking reads or writes: each replacement is
-- built with CREATE INDEX CONCURRENTLY under a temporary name, validated, and only then is the old index dropped with
-- DROP INDEX CONCURRENTLY and the replacement renamed to the old name. Nothing is dropped until every replacement is valid.
--
-- Indexes rebuilt (the unique IX_ArchiveKey_Entry_Request and the primary key are left alone on purpose: the upsert that
-- revives a deleted key conflicts on the unique index, so it must keep covering deleted rows):
--   IX_ArchiveKey_Key_KeyValueString, IX_ArchiveKey_Key_KeyValueInteger, IX_ArchiveKey_Key_KeyValueFloat,
--   IX_ArchiveKey_Key_KeyValueBoolean, IX_ArchiveKey_Key_KeyValueDate, IX_ArchiveKey_EntryGuid
-- IX_ArchiveKey_EntryGuid is created if it does not exist: the migration skips it above one million rows so that a large
-- table is never indexed inside the application's migration, and this script is the out-of-band way to build it.
--
-- A migration performs the same replacement in one transaction when ArchiveKey holds fewer than one million rows, so this
-- script is for larger tables. Run it as the migration role (the owner of ArchiveKey), after the application migrations
-- (it needs the Deleted column), at a quiet time, with plenty of maintenance_work_mem:
--
--     psql "$MIGRATION_CONNECTION" -v ON_ERROR_STOP=1 -f RebuildArchiveKeyIndexesAsPartial.sql
--
-- The script is idempotent in effect: when every index is already partial it stops at the first step and says so, and a
-- run interrupted part way is simply run again (an invalid or half built replacement is renamed, dropped and rebuilt).
-- Every top-level statement is separated by a "-- @jube:step" line so that a runner other than psql can send them one at
-- a time: the CONCURRENTLY statements cannot run in a transaction.

-- @jube:step preconditions
DO
$s$
    DECLARE
        v_partial int;
    BEGIN
        IF to_regclass('public."ArchiveKey"') IS NULL THEN
            RAISE EXCEPTION 'ArchiveKey is missing: run the application migrations first.';
        END IF;

        IF NOT EXISTS (SELECT 1
                       FROM information_schema.columns
                       WHERE table_schema = 'public'
                         AND table_name = 'ArchiveKey'
                         AND column_name = 'Deleted') THEN
            RAISE EXCEPTION 'ArchiveKey has no Deleted column: run the application migrations first.';
        END IF;

        SELECT count(*)
        INTO v_partial
        FROM pg_indexes
        WHERE schemaname = 'public'
          AND tablename = 'ArchiveKey'
          AND indexname IN ('IX_ArchiveKey_Key_KeyValueString', 'IX_ArchiveKey_Key_KeyValueInteger',
                            'IX_ArchiveKey_Key_KeyValueFloat', 'IX_ArchiveKey_Key_KeyValueBoolean',
                            'IX_ArchiveKey_Key_KeyValueDate', 'IX_ArchiveKey_EntryGuid')
          AND indexdef LIKE '%WHERE ("Deleted" = 0)';

        IF v_partial = 6 THEN
            RAISE EXCEPTION 'Every ArchiveKey covering index is already partial: nothing to do.';
        END IF;
    END
$s$;

-- @jube:step lock_timeout
SET lock_timeout = '5s';

-- @jube:step park_invalid_replacements
DO
$s$
    DECLARE
        r record;
    BEGIN
        FOR r IN SELECT c.relname
                 FROM pg_index i
                          JOIN pg_class c ON c.oid = i.indexrelid
                 WHERE c.relnamespace = 'public'::regnamespace
                   AND c.relname LIKE 'IX\_ArchiveKey\_%\_Partial'
                   AND NOT i.indisvalid
            LOOP
                EXECUTE format('ALTER INDEX public.%I RENAME TO %I', r.relname, left(r.relname, 50) || '_Invalid');
            END LOOP;
    END
$s$;

-- @jube:step drop_invalid_1
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueString_Partial_Invalid";

-- @jube:step drop_invalid_2
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueInteger_Partial_Invalid";

-- @jube:step drop_invalid_3
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueFloat_Partial_Invalid";

-- @jube:step drop_invalid_4
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueBoolean_Partial_Invalid";

-- @jube:step drop_invalid_5
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueDate_Partial_Invalid";

-- @jube:step drop_invalid_6
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_EntryGuid_Partial_Invalid";

-- @jube:step build_IX_ArchiveKey_Key_KeyValueString
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_Key_KeyValueString_Partial"
    ON public."ArchiveKey" ("Key", "KeyValueString") INCLUDE ("EntityAnalysisModelInstanceEntryGuid")
    WHERE "Deleted" = 0;

-- @jube:step build_IX_ArchiveKey_Key_KeyValueInteger
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_Key_KeyValueInteger_Partial"
    ON public."ArchiveKey" ("Key", "KeyValueInteger") INCLUDE ("EntityAnalysisModelInstanceEntryGuid")
    WHERE "Deleted" = 0;

-- @jube:step build_IX_ArchiveKey_Key_KeyValueFloat
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_Key_KeyValueFloat_Partial"
    ON public."ArchiveKey" ("Key", "KeyValueFloat") INCLUDE ("EntityAnalysisModelInstanceEntryGuid")
    WHERE "Deleted" = 0;

-- @jube:step build_IX_ArchiveKey_Key_KeyValueBoolean
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_Key_KeyValueBoolean_Partial"
    ON public."ArchiveKey" ("Key", "KeyValueBoolean") INCLUDE ("EntityAnalysisModelInstanceEntryGuid")
    WHERE "Deleted" = 0;

-- @jube:step build_IX_ArchiveKey_Key_KeyValueDate
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_Key_KeyValueDate_Partial"
    ON public."ArchiveKey" ("Key", "KeyValueDate") INCLUDE ("EntityAnalysisModelInstanceEntryGuid")
    WHERE "Deleted" = 0;

-- @jube:step build_IX_ArchiveKey_EntryGuid
CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_EntryGuid_Partial"
    ON public."ArchiveKey" ("EntityAnalysisModelInstanceEntryGuid") INCLUDE ("Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version")
    WHERE "Deleted" = 0;

-- @jube:step validate_replacements
DO
$s$
    DECLARE
        v_missing text;
    BEGIN
        SELECT string_agg(e.name, ', ')
        INTO v_missing
        FROM (VALUES ('IX_ArchiveKey_Key_KeyValueString_Partial'),
                     ('IX_ArchiveKey_Key_KeyValueInteger_Partial'),
                     ('IX_ArchiveKey_Key_KeyValueFloat_Partial'),
                     ('IX_ArchiveKey_Key_KeyValueBoolean_Partial'),
                     ('IX_ArchiveKey_Key_KeyValueDate_Partial'),
                     ('IX_ArchiveKey_EntryGuid_Partial')) AS e(name)
        WHERE NOT EXISTS (SELECT 1
                          FROM pg_index i
                                   JOIN pg_class c ON c.oid = i.indexrelid
                          WHERE c.relname = e.name
                            AND c.relnamespace = 'public'::regnamespace
                            AND i.indisvalid
                            AND i.indisready);

        IF v_missing IS NOT NULL THEN
            RAISE EXCEPTION 'These replacement indexes are missing or invalid and no index has been dropped: %. Run the script again.', v_missing;
        END IF;
    END
$s$;

-- @jube:step drop_old_IX_ArchiveKey_Key_KeyValueString
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueString";

-- @jube:step rename_IX_ArchiveKey_Key_KeyValueString
ALTER INDEX public."IX_ArchiveKey_Key_KeyValueString_Partial" RENAME TO "IX_ArchiveKey_Key_KeyValueString";

-- @jube:step drop_old_IX_ArchiveKey_Key_KeyValueInteger
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueInteger";

-- @jube:step rename_IX_ArchiveKey_Key_KeyValueInteger
ALTER INDEX public."IX_ArchiveKey_Key_KeyValueInteger_Partial" RENAME TO "IX_ArchiveKey_Key_KeyValueInteger";

-- @jube:step drop_old_IX_ArchiveKey_Key_KeyValueFloat
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueFloat";

-- @jube:step rename_IX_ArchiveKey_Key_KeyValueFloat
ALTER INDEX public."IX_ArchiveKey_Key_KeyValueFloat_Partial" RENAME TO "IX_ArchiveKey_Key_KeyValueFloat";

-- @jube:step drop_old_IX_ArchiveKey_Key_KeyValueBoolean
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueBoolean";

-- @jube:step rename_IX_ArchiveKey_Key_KeyValueBoolean
ALTER INDEX public."IX_ArchiveKey_Key_KeyValueBoolean_Partial" RENAME TO "IX_ArchiveKey_Key_KeyValueBoolean";

-- @jube:step drop_old_IX_ArchiveKey_Key_KeyValueDate
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_Key_KeyValueDate";

-- @jube:step rename_IX_ArchiveKey_Key_KeyValueDate
ALTER INDEX public."IX_ArchiveKey_Key_KeyValueDate_Partial" RENAME TO "IX_ArchiveKey_Key_KeyValueDate";

-- @jube:step drop_old_IX_ArchiveKey_EntryGuid
DROP INDEX CONCURRENTLY IF EXISTS public."IX_ArchiveKey_EntryGuid";

-- @jube:step rename_IX_ArchiveKey_EntryGuid
ALTER INDEX public."IX_ArchiveKey_EntryGuid_Partial" RENAME TO "IX_ArchiveKey_EntryGuid";

-- @jube:step analyze
ANALYZE public."ArchiveKey";

-- @jube:step summary
SELECT i.indexname, i.indexdef, c.relpages AS pages, x.indisvalid AS valid
FROM pg_indexes i
         JOIN pg_class c ON c.relname = i.indexname AND c.relnamespace = 'public'::regnamespace
         JOIN pg_index x ON x.indexrelid = c.oid
WHERE i.schemaname = 'public'
  AND i.tablename = 'ArchiveKey'
ORDER BY 1;
