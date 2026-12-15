-- Applied. Run after the migrations. Each query returns one line per failure; four empty results are a pass.
-- seedproof.expected holds one seed key per seed (expected-seeds.sql fills it).

-- 1. Every seed has a unit row with target 1 or 2, and no row anywhere says "not applied".
--    On a database in use (unit jube-seed:Install at target 3) a seed may instead end "not applied", with its reason.
WITH in_use AS (SELECT EXISTS (SELECT 1
                               FROM "SeedProvenance" p
                               WHERE p."SeedKey" = 'jube-seed:Install'
                                 AND p."TableName" = 'SeedUnit'
                                 AND p."Deleted" = 0
                                 AND p."TargetId" = 3) AS yes)
SELECT 'no unit row' AS failure, e.seed_key, NULL::text AS reason
FROM seedproof.expected e,
     in_use u
WHERE NOT EXISTS (SELECT 1
                  FROM "SeedProvenance" p
                  WHERE p."SeedKey" = e.seed_key
                    AND p."TableName" = 'SeedUnit'
                    AND p."Deleted" = 0
                    AND (p."TargetId" IN (1, 2) OR (u.yes AND p."TargetId" = 3)))
UNION ALL
SELECT 'not applied', p."SeedKey", p."Reason"
FROM "SeedProvenance" p,
     in_use u
WHERE p."TargetId" = 3
  AND p."Deleted" = 0
  AND NOT u.yes
ORDER BY 1, 2;

-- 2. The target model is live, is the one the target row names, and is what the engine loads: its current version is approved.
WITH target AS (SELECT coalesce((SELECT p."TargetId"
                                 FROM "SeedProvenance" p
                                 WHERE p."SeedKey" = 'jube-seed:Target'
                                   AND p."TableName" = 'SeedUnit'
                                   AND p."Deleted" = 0
                                 ORDER BY p."Id" DESC LIMIT 1), 0) AS target_id),
     model AS (SELECT m.*
               FROM "EntityAnalysisModel" m,
                    target t
               WHERE coalesce(m."Deleted", 0) = 0
                 AND m."Guid" = CASE t.target_id
                                    WHEN 2
                                        THEN md5('jube-seed:EntityAnalysisModel:Detailed Account Financial Transactions (Demonstration)')::uuid
                                    ELSE '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid END)
SELECT 'target model'                                                             AS failure,
       t.target_id,
       (SELECT count(*) FROM model)                                               AS live_models,
       (SELECT count(*)
        FROM model m
                 JOIN "EntityApproval" a ON a."EntityApprovalKindId" = 1 AND a."EntityId" = m."Id"
            AND a."EntityVersion" = coalesce(m."Version", 1) AND a."StateId" = 1) AS approved_models
FROM target t
WHERE NOT (t.target_id = 3 AND EXISTS (SELECT 1
                                       FROM "SeedProvenance" p
                                       WHERE p."SeedKey" = 'jube-seed:Install'
                                         AND p."TableName" = 'SeedUnit'
                                         AND p."Deleted" = 0
                                         AND p."TargetId" = 3))
  AND (t.target_id NOT IN (1, 2)
    OR (SELECT count(*) FROM model) <> 1
    OR (SELECT count(*)
        FROM model m
                 JOIN "EntityApproval" a ON a."EntityApprovalKindId" = 1 AND a."EntityId" = m."Id"
            AND a."EntityVersion" = coalesce(m."Version", 1) AND a."StateId" = 1) <> 1);

-- 3. Every seeded configuration row of an approvable kind is live and has its Approved approval at its current version,
--    apart from rows a seed leaves unapproved on purpose (seedproof.pending_by_design).
CREATE
TEMP TABLE seedproof_unapproved (table_name text, row_guid uuid, seed_key text);

DO
$assert$
DECLARE
v_kind integer;
    v_table
text;
    v_tables
text[] := ARRAY['EntityAnalysisModel', 'EntityAnalysisModelList', 'EntityAnalysisModelListValue',
        'EntityAnalysisModelDictionary', 'EntityAnalysisModelDictionaryKvp', 'EntityAnalysisModelRequestXpath',
        'EntityAnalysisModelInlineScript', 'EntityAnalysisModelInlineFunction', 'EntityAnalysisModelGatewayRule',
        'EntityAnalysisModelSanction', 'EntityAnalysisModelAbstractionRule', 'EntityAnalysisModelAbstractionCalculation',
        'EntityAnalysisModelTtlCounter', 'EntityAnalysisModelHttpAdaptation', 'ExhaustiveSearchInstance',
        'EntityAnalysisModelActivationRule', 'EntityAnalysisModelTag', 'AskJoobyAnalyticsInstance',
        'EntityAnalysisModelResponseElevationRange', 'EntityAnalysisModelGraphRecall', 'EntityAnalysisModelSvirfd',
        'EntityAnalysisModelOverride', 'EntityAnalysisModelActivationRuleOverride'];
BEGIN
FOR v_kind IN 1..array_length(v_tables, 1) LOOP
        v_table := v_tables[v_kind];

        IF
to_regclass(format('public.%I', v_table)) IS NULL THEN
            CONTINUE;
END IF;

EXECUTE format($q$ INSERT INTO seedproof_unapproved (table_name, row_guid, seed_key)
            SELECT p."TableName", p."RowGuid", p."SeedKey" FROM "SeedProvenance" p
            LEFT JOIN %1$I t ON t."Guid" = p."RowGuid" AND coalesce(t."Deleted", 0) = 0
            WHERE p."TableName" = %1$L AND p."Deleted" = 0
              AND (t."Id" IS NULL
                   OR NOT EXISTS (SELECT 1 FROM "EntityApproval" a
                                  WHERE a."EntityApprovalKindId" = %2$s AND a."EntityId" = t."Id"
                                    AND a."EntityVersion" = coalesce(t."Version", 1) AND a."StateId" = 1))
        $q$, v_table, v_kind);
END LOOP;
END
$assert$;

SELECT 'unapproved or gone' AS failure, u.*
FROM seedproof_unapproved u
WHERE NOT EXISTS (SELECT 1
                  FROM seedproof.pending_by_design d
                  WHERE d.table_name = u.table_name
                    AND d.row_guid = u.row_guid)
ORDER BY 2, 3;

-- 4. No seed left a random Guid behind: every provenance row written by a branch seed has a Guid that a second database
--    reproduces. Compare with another state database migrated by the same tree (run-proof.sh does it); here, the count.
SELECT 'summary' AS info,
       p."TargetId",
       count(*)     FILTER (WHERE p."TableName" = 'SeedUnit') AS units, count(*) FILTER (WHERE p."TableName" <> 'SeedUnit') AS rows
FROM "SeedProvenance" p
WHERE p."Deleted" = 0
GROUP BY 2
ORDER BY 2;

-- 5. Owned rows that no longer match what provenance recorded. On a database nobody has touched since the migration this
--    must be empty: a line here means some migration changed a seed-owned row without recording it (a later seed would then
--    treat the row as touched and skip it).
CREATE
TEMP TABLE seedproof_drift (table_name text, row_guid uuid, column_name text);

DO
$assert$
DECLARE
v_table text;
BEGIN
FOR v_table IN
SELECT DISTINCT p."TableName"
FROM "SeedProvenance" p
WHERE p."TableName" <> 'SeedUnit'
  AND p."Deleted" = 0 LOOP
        EXECUTE format($q$
            INSERT INTO seedproof_drift (table_name, row_guid, column_name)
            SELECT p."TableName", p."RowGuid", k.key
            FROM "SeedProvenance" p
            JOIN %1$I t ON t."Guid" = p."RowGuid" AND coalesce(t."Deleted", 0) = 0
            CROSS JOIN LATERAL jsonb_each(p."Content") k
            WHERE p."TableName" = %1$L AND p."Deleted" = 0 AND to_jsonb(t) ? k.key AND to_jsonb(t) -> k.key IS DISTINCT FROM k.value
        $q$, v_table);
END LOOP;
END
$assert$;

SELECT 'owned row drifted' AS failure, d.*
FROM seedproof_drift d
ORDER BY 2, 3, 4;

-- 6. The content the hard seeds exist to provide is present on the target model and its workflow.
WITH target AS (SELECT m."Id"   AS      model_id,
                       m."Guid" AS      model_guid,
                       m."CacheTtlIntervalValue",
                       (SELECT w."Id"
                        FROM "CaseWorkflow" w
                        WHERE w."EntityAnalysisModelId" = m."Id"
                          AND coalesce(w."Deleted", 0) = 0
                          AND lower(w."Name") LIKE 'detailed account financial transactions cases%'
                        ORDER BY w."Id" LIMIT 1) AS workflow_id
FROM "EntityAnalysisModel" m
WHERE coalesce (m."Deleted"
    , 0) = 0
  AND m."Guid" = CASE (SELECT p."TargetId" FROM "SeedProvenance" p WHERE p."SeedKey" = 'jube-seed:Target'
  AND p."TableName" = 'SeedUnit'
  AND p."Deleted" = 0 ORDER BY p."Id" DESC LIMIT 1)
    WHEN 2 THEN md5('jube-seed:EntityAnalysisModel:Detailed Account Financial Transactions (Demonstration)')::uuid
    ELSE '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid
END
),
checks(name, ok) AS (
    SELECT 'target model and workflow resolve', EXISTS (SELECT 1 FROM target t WHERE t.workflow_id IS NOT NULL)
    UNION ALL SELECT 'AccountLatitude is a latitude (6)', EXISTS (SELECT 1 FROM "EntityAnalysisModelRequestXpath" f, target t WHERE f."EntityAnalysisModelId" = t.model_id AND f."Name" = 'AccountLatitude' AND f."DataTypeId" = 6 AND coalesce(f."Deleted", 0) = 0)
    UNION ALL SELECT 'AccountLongitude is a longitude (7)', EXISTS (SELECT 1 FROM "EntityAnalysisModelRequestXpath" f, target t WHERE f."EntityAnalysisModelId" = t.model_id AND f."Name" = 'AccountLongitude' AND f."DataTypeId" = 7 AND coalesce(f."Deleted", 0) = 0)
    UNION ALL SELECT 'IP is an address (8)', EXISTS (SELECT 1 FROM "EntityAnalysisModelRequestXpath" f, target t WHERE f."EntityAnalysisModelId" = t.model_id AND f."Name" = 'IP' AND f."DataTypeId" = 8 AND coalesce(f."Deleted", 0) = 0)
    UNION ALL SELECT 'graph and executive fields are in the report table', (SELECT count(*) FROM "EntityAnalysisModelRequestXpath" f, target t WHERE f."EntityAnalysisModelId" = t.model_id AND f."Name" IN ('AccountId', 'ToAccountId', 'FingerprintHash', 'MAC', 'Email', 'CreditCardHash', 'AmountEUR', 'BillingCountry', 'ChannelId') AND f."ReportTable" = 1 AND coalesce(f."Deleted", 0) = 0) = 9
    UNION ALL SELECT 'model cache window is at least 7', EXISTS (SELECT 1 FROM target t WHERE t."CacheTtlIntervalValue" >= 7)
    UNION ALL SELECT 'workflow has the graph, the narrative, the service levels and the workflow dashboard', EXISTS (SELECT 1 FROM "CaseWorkflow" w, target t WHERE w."Id" = t.workflow_id AND w."EnableGraph" = 1 AND w."GraphRegistryGuid" IS NOT NULL AND w."EnableNarrative" = 1 AND (w."FirstViewTargetMinutes" IS NOT NULL OR EXISTS (SELECT 1 FROM "SeedProvenance" p WHERE p."SeedKey" = 'jube-seed:Install' AND p."TableName" = 'SeedUnit' AND p."Deleted" = 0 AND p."TargetId" = 3)) AND w."VisualisationRegistryGuid" = (SELECT d."Guid" FROM "VisualisationRegistry" d WHERE d."Name" = 'Case: Workflow Dashboard' AND coalesce(d."Deleted", 0) = 0 ORDER BY d."Id" LIMIT 1))
    UNION ALL SELECT 'Fraudulent and Reported carry an outcome, the review statuses a dwell limit', (SELECT count(*) FROM "CaseWorkflowStatus" s, target t WHERE s."CaseWorkflowId" = t.workflow_id AND coalesce(s."Deleted", 0) = 0 AND ((s."Name" IN ('Fraudulent', 'Reported') AND s."OutcomeId" = 1) OR (s."Name" IN ('First Line Review', 'Supervisor Review') AND s."MaxDwellMinutes" IS NOT NULL))) = 4
    UNION ALL SELECT 'cases were seeded on the target workflow', EXISTS (SELECT 1 FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid", target t WHERE w."Id" = t.workflow_id)
    UNION ALL SELECT 'the dashboards are in the resolved tenant', (SELECT count(*) FROM "VisualisationRegistry" v WHERE coalesce(v."Deleted", 0) = 0 AND v."TenantRegistryId" = (SELECT m."TenantRegistryId" FROM "EntityAnalysisModel" m JOIN target t ON t.model_id = m."Id")) >= 24)
SELECT 'content missing' AS failure, c.name
FROM checks c
WHERE NOT c.ok
  AND coalesce((SELECT p."TargetId"
                FROM "SeedProvenance" p
                WHERE p."SeedKey" = 'jube-seed:Target'
                  AND p."TableName" = 'SeedUnit'
                  AND p."Deleted" = 0
                ORDER BY p."Id" DESC LIMIT 1), 1) <> 3
  AND NOT (c.name IN ('cases were seeded on the target workflow', 'graph and executive fields are in the report table',
                      'Fraudulent and Reported carry an outcome, the review statuses a dwell limit')
    AND EXISTS (SELECT 1
                FROM "SeedProvenance" p
                WHERE p."SeedKey" = 'jube-seed:Install'
                  AND p."TableName" = 'SeedUnit'
                  AND p."Deleted" = 0
                  AND p."TargetId" = 3));
