-- Untouched. Run after the migrations. Every row that existed before must still exist with every column it had holding the
-- value it had, unless provenance shows the row was still as seeded (so a seed was entitled to update it), or the column is a
-- schema conversion listed in seedproof.allowed with its reason. Pass :strict = 1 for the "already seeded" state, where
-- nothing at all may change. The query returns one line per violation; an empty result is a pass.
\if :{?strict}
\else
\set strict 0
\endif

CREATE TEMP TABLE seedproof_violation (table_name text, id integer, column_name text, before_value text, after_value text);

DO $assert$
DECLARE
    v_table text;
BEGIN
    FOR v_table IN SELECT DISTINCT b.table_name FROM seedproof.before b LOOP
        IF to_regclass(format('public.%I', v_table)) IS NULL THEN
            INSERT INTO seedproof_violation VALUES (v_table, NULL, NULL, 'table existed', 'table is gone');
            CONTINUE;
        END IF;

        EXECUTE format($q$
            INSERT INTO seedproof_violation (table_name, id, column_name, before_value, after_value)
            SELECT b.table_name, b.id, k.key, k.value::text, (to_jsonb(t) -> k.key)::text
            FROM seedproof.before b
            LEFT JOIN %1$I t ON t."Id" = b.id
            CROSS JOIN LATERAL jsonb_each(b.content) k
            WHERE b.table_name = %1$L
              AND (t."Id" IS NULL OR (to_jsonb(t) ? k.key AND to_jsonb(t) -> k.key IS DISTINCT FROM k.value))
        $q$, v_table);
    END LOOP;
END
$assert$;

SELECT v.table_name, v.id, v.column_name, left(v.before_value, 60) AS before_value, left(v.after_value, 60) AS after_value
FROM seedproof_violation v
LEFT JOIN seedproof.before b ON b.table_name = v.table_name AND b.id = v.id
WHERE NOT EXISTS (SELECT 1 FROM seedproof.allowed a WHERE a.table_name = v.table_name AND a.column_name = v.column_name)
  AND (:strict = 1
       OR NOT EXISTS (SELECT 1 FROM "SeedProvenance" p
                      WHERE p."TableName" = v.table_name AND p."RowGuid" = b.guid AND p."Deleted" = 0
                        AND p."SeedKey" IN ('jube-seed:Baseline', 'jube-seed:DemonstrationCopy')))
ORDER BY 1, 2, 3;

-- Strict only (the "already seeded" state): no table may have gained or lost a row on the second run. Tables the app writes
-- at every boot (VersionInfo, logs, job records) will show here; each is named in the record with its reason.
CREATE TEMP TABLE seedproof_count_now (table_name text, row_count bigint);

DO $counts$
DECLARE
    v_table text;
BEGIN
    FOR v_table IN SELECT c.table_name FROM seedproof.counts c WHERE to_regclass(format('public.%I', c.table_name)) IS NOT NULL LOOP
        EXECUTE format('INSERT INTO seedproof_count_now SELECT %L, count(*) FROM %I', v_table, v_table);
    END LOOP;
END
$counts$;

SELECT c.table_name, 'row count', NULL, c.row_count::text, n.row_count::text
FROM seedproof.counts c JOIN seedproof_count_now n ON n.table_name = c.table_name
WHERE :strict = 1 AND c.row_count <> n.row_count AND c.table_name <> 'VersionInfo'
  AND NOT EXISTS (SELECT 1 FROM seedproof.allowed_counts k WHERE k.table_name = c.table_name)
ORDER BY 1;
