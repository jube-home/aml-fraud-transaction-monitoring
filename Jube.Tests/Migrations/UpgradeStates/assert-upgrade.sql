-- Run after the migrations on a state database prepared by snapshot-all.sql, upgrade-allowed.sql and upgrade-additions.sql.
-- Returns one line per violation, the first column naming the assertion: lost, changed, unaccounted, ambiguous, class-a-client,
-- schema. An empty result is a pass. Rows a provenance record shows were still as shipped (owner example only) may change.
CREATE TEMP TABLE upgrade_violation (assertion text, table_name text, id text, column_name text, before_value text, after_value text);
CREATE TEMP TABLE upgrade_added (table_name text, id text, content jsonb);
CREATE TEMP TABLE upgrade_matched (table_name text, id text, entry text, class char(1));
CREATE TEMP TABLE upgrade_changed (table_name text, id bigint, column_name text, before_value jsonb, after_value jsonb, before_row jsonb,
    after_row jsonb);

CREATE FUNCTION pg_temp.now_name(p_table text) RETURNS text LANGUAGE sql STABLE AS $f$
    SELECT coalesce((SELECT r.new_name FROM seedproof.renames r WHERE r.old_name = p_table), p_table)
$f$;

CREATE FUNCTION pg_temp.now_column(p_table text, p_column text) RETURNS text LANGUAGE sql IMMUTABLE AS $f$
    SELECT CASE WHEN p_table ~ '^Redis' THEN replace(x.c, 'Redis', 'Resp') ELSE x.c END
    FROM (SELECT regexp_replace(p_column, 'AdvancedAnalytics(Instance|TrainedModel)', 'AskJoobyAnalytics\1', 'g') AS c) x
$f$;

CREATE FUNCTION pg_temp.allowed(p_predicate text, p_before jsonb, p_after jsonb) RETURNS boolean LANGUAGE plpgsql STABLE AS $f$
DECLARE
    v_result boolean;
BEGIN
    EXECUTE format('SELECT (%s) FROM (SELECT $1 AS b, $2 AS a) x', p_predicate) INTO v_result USING p_before, p_after;
    RETURN coalesce(v_result, false);
END
$f$;

CREATE FUNCTION pg_temp.project(p_row jsonb, p_table text) RETURNS jsonb LANGUAGE sql STABLE AS $f$
    SELECT coalesce(jsonb_object_agg(c.column_name, p_row -> pg_temp.now_column(p_table, c.column_name)), '{}'::jsonb)
    FROM seedproof.columns c WHERE c.table_name = p_table AND p_row ? pg_temp.now_column(p_table, c.column_name)
$f$;

DO $assert$
DECLARE
    v_table text;
    v_now text;
    v_has_id boolean;
BEGIN
    FOR v_table, v_has_id IN SELECT t.table_name, t.has_id FROM seedproof.tables t LOOP
        v_now := pg_temp.now_name(v_table);

        IF to_regclass(format('public.%I', v_now)) IS NULL THEN
            INSERT INTO upgrade_violation VALUES ('schema', v_table, NULL, NULL, 'table existed', 'table is gone');
            CONTINUE;
        END IF;

        IF v_has_id THEN
            EXECUTE format($q$
                INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
                SELECT 'lost', %1$L, b.id::text, NULL, left(b.content::text, 120), NULL
                FROM seedproof.before_all b
                WHERE b.table_name = %1$L AND NOT EXISTS (SELECT 1 FROM %2$I t WHERE t."Id" = b.id)
            $q$, v_table, v_now);

            EXECUTE format($q$
                INSERT INTO upgrade_changed (table_name, id, column_name, before_value, after_value, before_row, after_row)
                SELECT %1$L, b.id, k.key, k.value, to_jsonb(t) -> pg_temp.now_column(%1$L, k.key), b.content, to_jsonb(t)
                FROM seedproof.before_all b
                JOIN %2$I t ON t."Id" = b.id
                CROSS JOIN LATERAL jsonb_each(b.content) k
                WHERE b.table_name = %1$L
                  AND to_jsonb(t) -> pg_temp.now_column(%1$L, k.key) IS DISTINCT FROM k.value
            $q$, v_table, v_now);

            EXECUTE format($q$
                INSERT INTO upgrade_added (table_name, id, content)
                SELECT %1$L, t."Id"::text, to_jsonb(t)
                FROM %2$I t
                WHERE NOT EXISTS (SELECT 1 FROM seedproof.before_all b WHERE b.table_name = %1$L AND b.id = t."Id")
            $q$, v_table, v_now);
        ELSE
            EXECUTE format($q$
                INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
                SELECT 'lost', %1$L, b.row_md5, NULL, b.n::text || ' row(s)', coalesce(n.n, 0)::text || ' row(s)'
                FROM seedproof.before_bag b
                LEFT JOIN (SELECT md5(pg_temp.project(to_jsonb(t), %1$L)::text) AS row_md5, count(*) AS n FROM %2$I t GROUP BY 1) n
                    ON n.row_md5 = b.row_md5
                WHERE b.table_name = %1$L AND coalesce(n.n, 0) < b.n
            $q$, v_table, v_now);

            EXECUTE format($q$
                INSERT INTO upgrade_added (table_name, id, content)
                SELECT %1$L, 'md5:' || x.row_md5 || '#' || g, x.content
                FROM (SELECT md5(pg_temp.project(to_jsonb(t), %1$L)::text) AS row_md5, to_jsonb(t) AS content,
                             row_number() OVER (PARTITION BY md5(pg_temp.project(to_jsonb(t), %1$L)::text)) AS g
                      FROM %2$I t) x
                LEFT JOIN seedproof.before_bag b ON b.table_name = %1$L AND b.row_md5 = x.row_md5
                WHERE x.g > coalesce(b.n, 0)
            $q$, v_table, v_now);
        END IF;
    END LOOP;

    FOR v_table IN
        SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace AND n.nspname = 'public'
        WHERE c.relkind IN ('r', 'p')
          AND c.relname NOT IN (SELECT t.table_name FROM seedproof.tables t)
          AND c.relname NOT IN (SELECT r.new_name FROM seedproof.renames r)
          AND EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = c.oid AND NOT a.attisdropped
                      AND a.attname IN ('TenantRegistryId', 'EntityAnalysisModelId', 'EntityAnalysisModelGuid', 'CaseWorkflowId',
                                        'CaseWorkflowGuid', 'CaseId'))
    LOOP
        EXECUTE format($q$
            INSERT INTO upgrade_added (table_name, id, content)
            SELECT %1$L, coalesce(to_jsonb(t) ->> 'Id', md5(to_jsonb(t)::text)), to_jsonb(t) FROM %1$I t
        $q$, v_table);
    END LOOP;
END
$assert$;

DO $match$
DECLARE
    v_entry record;
BEGIN
    FOR v_entry IN SELECT * FROM seedproof.additions LOOP
        EXECUTE format($q$
            INSERT INTO upgrade_matched (table_name, id, entry, class)
            SELECT a.table_name, a.id, %L, %L
            FROM upgrade_added a, LATERAL (SELECT a.content AS r) x
            WHERE a.table_name ~ %L AND (%s)
        $q$, v_entry.entry, v_entry.class, v_entry.table_pattern, v_entry.predicate);
    END LOOP;
END
$match$;

INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
SELECT 'changed', c.table_name, c.id::text,
       c.column_name || coalesce(' of ' || coalesce(c.before_row ->> 'SeedKey', c.before_row ->> 'Name'), ''),
       left(c.before_value::text, 80), left(c.after_value::text, 80)
FROM upgrade_changed c
JOIN seedproof.owner o ON o.table_name = c.table_name AND o.id = c.id
WHERE NOT EXISTS (
        SELECT 1 FROM seedproof.upgrade_allowed w
        WHERE w.table_name = c.table_name AND w.column_name IN (c.column_name, '*')
          AND pg_temp.allowed(w.predicate, c.before_row, c.after_row))
  AND NOT (o.owner = 'example'
           AND EXISTS (SELECT 1 FROM "SeedProvenance" p
                       WHERE p."TableName" = c.table_name AND p."RowGuid"::text = c.before_row ->> 'Guid' AND p."Deleted" = 0
                         AND p."SeedKey" IN ('jube-seed:Baseline', 'jube-seed:DemonstrationCopy')))
  AND NOT (o.owner = 'example' AND c.table_name IN (SELECT a.table_name FROM seedproof.allowed a WHERE a.column_name = c.column_name));

DELETE FROM upgrade_matched f
WHERE f.entry LIKE '%(fallback)'
  AND EXISTS (SELECT 1 FROM upgrade_matched m WHERE m.table_name = f.table_name AND m.id = f.id
                AND (m.entry NOT LIKE '%(fallback)' OR m.entry < f.entry));

INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
SELECT 'unaccounted', a.table_name, a.id, NULL, left(a.content::text, 160), NULL
FROM upgrade_added a
WHERE NOT EXISTS (SELECT 1 FROM upgrade_matched m WHERE m.table_name = a.table_name AND m.id = a.id);

INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
SELECT 'ambiguous', m.table_name, m.id, NULL, string_agg(m.entry, ', ' ORDER BY m.entry), NULL
FROM upgrade_matched m GROUP BY m.table_name, m.id HAVING count(*) > 1;

INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
SELECT 'class-a-client', a.table_name, a.id, m.entry, seedproof.references_client(a.content), left(a.content::text, 120)
FROM upgrade_added a JOIN upgrade_matched m ON m.table_name = a.table_name AND m.id = a.id AND m.class = 'A'
WHERE seedproof.references_client(a.content) <> '';

INSERT INTO upgrade_violation (assertion, table_name, id, column_name, before_value, after_value)
SELECT 'schema', c.table_name, NULL, c.column_name, c.data_type, coalesce(n.data_type, 'column is gone')
FROM seedproof.columns c
LEFT JOIN information_schema.columns n ON n.table_schema = 'public' AND n.table_name = pg_temp.now_name(c.table_name)
    AND n.column_name = pg_temp.now_column(c.table_name, c.column_name)
WHERE to_regclass(format('public.%I', pg_temp.now_name(c.table_name))) IS NOT NULL
  AND (n.column_name IS NULL OR n.data_type <> c.data_type)
  AND NOT EXISTS (SELECT 1 FROM seedproof.upgrade_type_allowed t WHERE t.table_name = c.table_name AND t.column_name = c.column_name);

SELECT v.assertion, v.table_name, v.id, v.column_name, v.before_value, v.after_value
FROM upgrade_violation v
ORDER BY 1, 2, 3, 4;
