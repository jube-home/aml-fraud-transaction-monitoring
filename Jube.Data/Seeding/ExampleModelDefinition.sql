-- ExampleModelDefinition.Sql: executed after SeedAnchors.Sql, only by the SeedDemonstration migration (and by any later
-- migration that must re-ensure the anchors). pg_temp.seed_definition() is created by C# from the embedded JSON document:
--   CREATE OR REPLACE FUNCTION pg_temp.seed_definition() RETURNS jsonb LANGUAGE sql IMMUTABLE AS
--   $jubeseedfunction$ SELECT $jubeseeddefinition$<ExampleModelDefinition.json>$jubeseeddefinition$::jsonb $jubeseedfunction$;

CREATE OR REPLACE FUNCTION pg_temp.seed_reference(p_reference jsonb, p_tenant integer, p_model_id integer, p_model_guid uuid,
    p_workflow_id integer) RETURNS text LANGUAGE plpgsql STABLE AS $f$
DECLARE
    v_value text;
BEGIN
    CASE p_reference ->> 't'
        WHEN 'EntityAnalysisModel' THEN
            v_value := p_model_guid::text;
        WHEN 'CaseWorkflow' THEN
            SELECT w."Guid"::text INTO v_value FROM "CaseWorkflow" w WHERE w."Id" = p_workflow_id;
        WHEN 'CaseWorkflowStatus' THEN
            SELECT s."Guid"::text INTO v_value FROM "CaseWorkflowStatus" s
            WHERE s."CaseWorkflowId" = p_workflow_id AND s."Name" = p_reference ->> 'k' AND coalesce(s."Deleted", 0) = 0
            ORDER BY s."Id" LIMIT 1;
        WHEN 'EntityAnalysisModelTtlCounter' THEN
            SELECT c."Guid"::text INTO v_value FROM "EntityAnalysisModelTtlCounter" c
            WHERE c."EntityAnalysisModelId" = p_model_id AND c."Name" = p_reference ->> 'k' AND coalesce(c."Deleted", 0) = 0
            ORDER BY c."Id" LIMIT 1;
        WHEN 'VisualisationRegistry' THEN
            SELECT v."Guid"::text INTO v_value FROM "VisualisationRegistry" v
            WHERE v."TenantRegistryId" = p_tenant AND v."Name" = p_reference ->> 'k' AND coalesce(v."Deleted", 0) = 0
            ORDER BY v."Id" LIMIT 1;
        WHEN 'EntityAnalysisInlineScript' THEN
            SELECT s."Id"::text INTO v_value FROM "EntityAnalysisInlineScript" s
            WHERE s."Name" = p_reference ->> 'k' ORDER BY s."Id" LIMIT 1;
        ELSE
            v_value := NULL;
    END CASE;

    RETURN v_value;
END
$f$;

CREATE OR REPLACE FUNCTION pg_temp.seed_find(p_entry jsonb, p_model_id integer, p_model_guid uuid, p_workflow_id integer)
RETURNS integer LANGUAGE plpgsql STABLE AS $f$
DECLARE
    v_table text := p_entry ->> 't';
    v_key text := p_entry ->> 'k';
    v_id integer;
BEGIN
    CASE p_entry ->> 'p'
        WHEN 'tenant' THEN
            v_id := p_model_id;
        WHEN 'model-id' THEN
            IF v_table = 'CaseWorkflow' THEN
                v_id := p_workflow_id;
            ELSIF v_table = 'EntityAnalysisModelInlineScript' THEN
                SELECT t."Id" INTO v_id FROM "EntityAnalysisModelInlineScript" t
                JOIN "EntityAnalysisInlineScript" s ON s."Id" = t."EntityAnalysisInlineScriptId"
                WHERE t."EntityAnalysisModelId" = p_model_id AND s."Name" = v_key AND coalesce(t."Deleted", 0) = 0
                ORDER BY t."Id" LIMIT 1;
            ELSE
                EXECUTE format('SELECT t."Id" FROM %I t WHERE t."EntityAnalysisModelId" = $1 AND t."Name" = $2 '
                    || 'AND coalesce(t."Deleted", 0) = 0 ORDER BY t."Id" LIMIT 1', v_table) INTO v_id USING p_model_id, v_key;
            END IF;
        WHEN 'model-guid' THEN
            EXECUTE format('SELECT t."Id" FROM %I t WHERE t."EntityAnalysisModelGuid" = $1 AND t."Name" = $2 '
                || 'AND coalesce(t."Deleted", 0) = 0 ORDER BY t."Id" LIMIT 1', v_table) INTO v_id USING p_model_guid, v_key;
        WHEN 'workflow' THEN
            EXECUTE format('SELECT t."Id" FROM %I t WHERE t."CaseWorkflowId" = $1 AND t."Name" = $2 '
                || 'AND coalesce(t."Deleted", 0) = 0 ORDER BY t."Id" LIMIT 1', v_table) INTO v_id USING p_workflow_id, v_key;
        WHEN 'list' THEN
            SELECT t."Id" INTO v_id FROM "EntityAnalysisModelListValue" t
            JOIN "EntityAnalysisModelList" l ON l."Id" = t."EntityAnalysisModelListId" AND coalesce(l."Deleted", 0) = 0
            WHERE l."EntityAnalysisModelGuid" = p_model_guid AND l."Name" = p_entry ->> 'pk' AND t."ListValue" = v_key
              AND coalesce(t."Deleted", 0) = 0
            ORDER BY t."Id" LIMIT 1;
        WHEN 'dictionary' THEN
            SELECT t."Id" INTO v_id FROM "EntityAnalysisModelDictionaryKvp" t
            JOIN "EntityAnalysisModelDictionary" l ON l."Id" = t."EntityAnalysisModelDictionaryId" AND coalesce(l."Deleted", 0) = 0
            WHERE l."EntityAnalysisModelGuid" = p_model_guid AND l."Name" = p_entry ->> 'pk' AND t."KvpKey" = v_key
              AND coalesce(t."Deleted", 0) = 0
            ORDER BY t."Id" LIMIT 1;
        ELSE
            v_id := NULL;
    END CASE;

    RETURN v_id;
END
$f$;

CREATE OR REPLACE FUNCTION pg_temp.seed_insert(p_table text, p_row jsonb) RETURNS integer LANGUAGE plpgsql AS $f$
DECLARE
    v_columns text;
    v_id integer;
BEGIN
    SELECT string_agg(quote_ident(k.key), ', ' ORDER BY k.key) INTO v_columns
    FROM jsonb_object_keys(p_row) k(key)
    WHERE EXISTS (SELECT 1 FROM pg_attribute a
                  WHERE a.attrelid = to_regclass(format('%I', p_table)) AND a.attname = k.key AND NOT a.attisdropped);

    EXECUTE format('INSERT INTO %1$I (%2$s) SELECT %2$s FROM jsonb_populate_record(NULL::%1$I, $1) RETURNING "Id"', p_table, v_columns)
        INTO v_id USING p_row;

    RETURN v_id;
END
$f$;

CREATE OR REPLACE FUNCTION pg_temp.seed_linked(p_table text, p_guid uuid, p_role uuid) RETURNS boolean LANGUAGE plpgsql AS $f$
DECLARE
    v_found boolean;
BEGIN
    EXECUTE format('SELECT EXISTS (SELECT 1 FROM %I l WHERE l.%I = $1 AND l."RoleRegistryGuid" = $2 AND coalesce(l."Deleted", 0) = 0)',
        p_table || 'Role', p_table || 'Guid') INTO v_found USING p_guid, p_role;

    RETURN v_found;
END
$f$;

-- p_scope 'all': every row of the definition that is not live under the model is created.
-- p_scope 'anchors': only a missing workflow (with its children) and missing statuses are created.
CREATE OR REPLACE FUNCTION pg_temp.seed_ensure_example(p_tenant integer, p_guid uuid, p_name text, p_workflow_name text,
    p_scope text, p_seed_key text) RETURNS integer LANGUAGE plpgsql AS $f$
DECLARE
    v_entry jsonb;
    v_table text;
    v_key text;
    v_row jsonb;
    v_reference record;
    v_model_id integer;
    v_workflow_id integer;
    v_workflow_created boolean := false;
    v_parent integer;
    v_id integer;
    v_guid uuid;
    v_role uuid := pg_temp.seed_role_guid();
    v_now timestamp := now() at time zone 'utc';
BEGIN
    SELECT m."Id" INTO v_model_id FROM "EntityAnalysisModel" m
    WHERE m."Guid" = p_guid AND coalesce(m."Deleted", 0) = 0 ORDER BY m."Id" LIMIT 1;

    IF v_model_id IS NOT NULL THEN
        SELECT w."Id" INTO v_workflow_id FROM "CaseWorkflow" w
        WHERE w."EntityAnalysisModelId" = v_model_id AND lower(w."Name") = lower(p_workflow_name) AND coalesce(w."Deleted", 0) = 0
        ORDER BY w."Id" LIMIT 1;
    END IF;

    FOR v_entry IN SELECT e.value FROM jsonb_array_elements(pg_temp.seed_definition()) WITH ORDINALITY e(value, ordinal) ORDER BY e.ordinal LOOP
        v_table := v_entry ->> 't';
        v_key := v_entry ->> 'k';

        IF p_scope = 'anchors' AND NOT (v_table IN ('CaseWorkflow', 'CaseWorkflowStatus')
                                        OR (v_entry ->> 'p' = 'workflow' AND v_workflow_created)) THEN
            CONTINUE;
        END IF;

        IF v_table <> 'EntityAnalysisModel' AND v_model_id IS NULL THEN
            CONTINUE;
        END IF;

        IF pg_temp.seed_find(v_entry, v_model_id, p_guid, v_workflow_id) IS NOT NULL THEN
            CONTINUE;
        END IF;

        v_guid := CASE v_table WHEN 'EntityAnalysisModel' THEN p_guid
                  ELSE pg_temp.seed_guid(v_table, p_name || '/' || coalesce(v_entry ->> 'pk' || '/', '') || v_key) END;

        v_row := (v_entry -> 'c') || jsonb_build_object('Guid', v_guid, 'CreatedDate', v_now, 'CreatedUser', 'Administrator',
            'Version', 1, 'Deleted', 0);

        CASE v_entry ->> 'p'
            WHEN 'tenant' THEN
                v_row := v_row || jsonb_build_object('TenantRegistryId', p_tenant, 'Name', p_name);
            WHEN 'model-id' THEN
                v_row := v_row || jsonb_build_object('EntityAnalysisModelId', v_model_id);
                IF v_table = 'CaseWorkflow' THEN
                    v_row := v_row || jsonb_build_object('Name', p_workflow_name);
                END IF;
            WHEN 'model-guid' THEN
                v_row := v_row || jsonb_build_object('EntityAnalysisModelGuid', p_guid);
            WHEN 'workflow' THEN
                IF v_workflow_id IS NULL THEN
                    CONTINUE;
                END IF;
                v_row := v_row || jsonb_build_object('CaseWorkflowId', v_workflow_id);
            WHEN 'list' THEN
                SELECT l."Id" INTO v_parent FROM "EntityAnalysisModelList" l
                WHERE l."EntityAnalysisModelGuid" = p_guid AND l."Name" = v_entry ->> 'pk' AND coalesce(l."Deleted", 0) = 0
                ORDER BY l."Id" LIMIT 1;
                v_row := v_row || jsonb_build_object('EntityAnalysisModelListId', v_parent);
            WHEN 'dictionary' THEN
                SELECT l."Id" INTO v_parent FROM "EntityAnalysisModelDictionary" l
                WHERE l."EntityAnalysisModelGuid" = p_guid AND l."Name" = v_entry ->> 'pk' AND coalesce(l."Deleted", 0) = 0
                ORDER BY l."Id" LIMIT 1;
                v_row := v_row || jsonb_build_object('EntityAnalysisModelDictionaryId', v_parent);
            ELSE
                CONTINUE;
        END CASE;

        FOR v_reference IN SELECT r.key, r.value FROM jsonb_each(v_entry -> 'r') r LOOP
            v_row := v_row || jsonb_build_object(v_reference.key,
                pg_temp.seed_reference(v_reference.value, p_tenant, v_model_id, p_guid, v_workflow_id));
        END LOOP;

        v_id := pg_temp.seed_insert(v_table, v_row);

        IF v_table = 'EntityAnalysisModel' THEN
            v_model_id := v_id;
        ELSIF v_table = 'CaseWorkflow' THEN
            v_workflow_id := v_id;
            v_workflow_created := true;
        END IF;

        IF pg_temp.seed_table_kind(v_table) IS NOT NULL THEN
            PERFORM pg_temp.seed_approval(p_tenant, pg_temp.seed_table_kind(v_table), v_id);
        END IF;

        IF v_role IS NOT NULL AND to_regclass(format('%I', v_table || 'Role')) IS NOT NULL
           AND NOT pg_temp.seed_linked(v_table, v_guid, v_role) THEN
            PERFORM pg_temp.seed_insert(v_table || 'Role', jsonb_build_object(
                'Guid', pg_temp.seed_guid(v_table || 'Role', v_guid::text || '/Administrator'), v_table || 'Guid', v_guid,
                'RoleRegistryGuid', v_role, 'CreatedDate', v_now, 'CreatedUser', 'Administrator', 'Version', 1, 'Deleted', 0));
        END IF;

        PERFORM pg_temp.seed_record(p_seed_key, v_table, v_id);
    END LOOP;

    RETURN v_model_id;
END
$f$;

-- The one-time step: resolve or recreate the example model and its anchors, bring the baseline's rows into provenance,
-- decide the target for this database's seeds and, where the target is the demonstration copy, create it.
CREATE OR REPLACE FUNCTION pg_temp.seed_bring_in() RETURNS void LANGUAGE plpgsql AS $f$
DECLARE
    v_tenant integer := pg_temp.seed_tenant();
    v_entry jsonb;
    v_model_id integer;
    v_model_entry jsonb;
    v_workflow_id integer;
    v_id integer;
    v_touched integer := 0;
    v_first text;
    v_in_use boolean := pg_temp.seed_in_use();
BEGIN
    IF EXISTS (SELECT 1 FROM "SeedProvenance" p WHERE p."SeedKey" = 'jube-seed:Target' AND p."TableName" = 'SeedUnit' AND p."Deleted" = 0) THEN
        RETURN;
    END IF;

    IF v_tenant IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Target', 'No live tenant.');
        RETURN;
    END IF;

    SELECT m."Id" INTO v_model_id FROM "EntityAnalysisModel" m
    WHERE m."Guid" = pg_temp.seed_example_guid() AND coalesce(m."Deleted", 0) = 0 ORDER BY m."Id" LIMIT 1;

    IF v_in_use AND (v_model_id IS NULL OR pg_temp.seed_role_id() IS NULL) THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Target',
            'The database is in use and the example model or its Administrator role is gone, so nothing is recreated.');
        RETURN;
    END IF;

    IF pg_temp.seed_role_id() IS NULL THEN
        INSERT INTO "RoleRegistry" ("Name", "CreatedDate", "CreatedUser", "Active", "Locked", "Deleted", "Version", "TenantRegistryId", "Guid")
        VALUES ('Administrator', now() at time zone 'utc', 'Administrator', 1, 0, 0, 1, v_tenant,
            pg_temp.seed_guid('RoleRegistry', 'Administrator'));
    END IF;

    SELECT e.value INTO v_model_entry FROM jsonb_array_elements(pg_temp.seed_definition()) e
    WHERE e.value ->> 't' = 'EntityAnalysisModel' LIMIT 1;

    IF v_model_id IS NULL THEN
        v_model_id := pg_temp.seed_ensure_example(v_tenant, pg_temp.seed_example_guid(), pg_temp.seed_example_name(),
            pg_temp.seed_example_workflow_name(), 'all', 'jube-seed:Baseline');
    ELSIF pg_temp.seed_matches(v_model_entry -> 'c', pg_temp.seed_content('EntityAnalysisModel', v_model_id)) THEN
        PERFORM pg_temp.seed_ensure_example(v_tenant, pg_temp.seed_example_guid(), pg_temp.seed_example_name(),
            pg_temp.seed_example_workflow_name(), 'anchors', 'jube-seed:Baseline');
    END IF;

    SELECT w."Id" INTO v_workflow_id FROM "CaseWorkflow" w
    WHERE w."EntityAnalysisModelId" = v_model_id AND lower(w."Name") = lower(pg_temp.seed_example_workflow_name())
      AND coalesce(w."Deleted", 0) = 0
    ORDER BY w."Id" LIMIT 1;

    FOR v_entry IN SELECT e.value FROM jsonb_array_elements(pg_temp.seed_definition()) e LOOP
        v_id := pg_temp.seed_find(v_entry, v_model_id, pg_temp.seed_example_guid(), v_workflow_id);

        IF v_id IS NOT NULL AND pg_temp.seed_matches(
               (v_entry -> 'c') - CASE WHEN v_entry ->> 't' = 'CaseWorkflow' THEN ARRAY['Name', 'EnableVisualisation']::text[] ELSE ARRAY[]::text[] END,
               pg_temp.seed_content(v_entry ->> 't', v_id)) THEN
            PERFORM pg_temp.seed_record('jube-seed:Baseline', v_entry ->> 't', v_id);
        ELSIF v_entry ->> 't' IN ('EntityAnalysisModel', 'EntityAnalysisModelRequestXpath', 'EntityAnalysisModelActivationRule',
                                  'CaseWorkflow', 'CaseWorkflowStatus') THEN
            v_touched := v_touched + 1;
            v_first := coalesce(v_first, (v_entry ->> 't') || ' ' || (v_entry ->> 'k'));
        END IF;
    END LOOP;

    IF v_touched = 0 THEN
        PERFORM pg_temp.seed_unit('jube-seed:Target', 1, NULL);
        RETURN;
    END IF;

    IF v_in_use THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Target',
            v_touched || ' row(s) of the example model the seeds change have been changed or removed by a person, the first being '
            || v_first || ', and the database is in use, so no demonstration copy is made.');
        RETURN;
    END IF;

    PERFORM pg_temp.seed_unit('jube-seed:Target', 2,
        v_touched || ' row(s) of the example model the seeds change have been changed or removed by a person, the first being '
        || v_first || '; seeds go to the demonstration copy.');

    PERFORM pg_temp.seed_ensure_example(v_tenant, pg_temp.seed_copy_guid(), pg_temp.seed_example_name() || ' (Demonstration)',
        pg_temp.seed_example_workflow_name() || ' (Demonstration)', 'all', 'jube-seed:DemonstrationCopy');
END
$f$;
