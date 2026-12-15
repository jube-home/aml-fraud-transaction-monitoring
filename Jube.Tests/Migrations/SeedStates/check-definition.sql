-- Proves the restated definition equals the baseline. Run on a throwaway copy of `golden` (never on golden itself: sequences
-- advance even though the transaction is rolled back). Feed it: this file's header, then seed-anchors.sql, then the
-- pg_temp.seed_definition() function built from example-model-definition.json, then seed-example-model.sql, then the tail below
-- (run-proof.sh assembles them). An empty result is a pass.
-- HEADER
CREATE
TEMP TABLE "SeedProvenance" ("Id" serial, "TenantRegistryId" integer, "SeedKey" text, "TableName" text, "RowGuid" uuid,
    "ContentHash" text, "Content" jsonb, "TargetId" smallint, "Reason" text, "CreatedDate" timestamp, "CreatedUser" text,
    "UpdatedDate" timestamp, "UpdatedUser" text, "Deleted" smallint DEFAULT 0);
BEGIN;
-- TAIL
SELECT pg_temp.seed_ensure_example(pg_temp.seed_tenant(), pg_temp.seed_copy_guid(),
                                   'Detailed Account Financial Transactions (Demonstration)',
                                   'Detailed Account Financial Transactions Cases (Demonstration)', 'all',
                                   'jube-seed:DemonstrationCopy') AS copy_model_id \gset WITH copy AS (SELECT m."Id" AS model_id, (SELECT w."Id" FROM "CaseWorkflow" w WHERE w."EntityAnalysisModelId" = m."Id") AS workflow_id
              FROM "EntityAnalysisModel" m WHERE m."Id" = :copy_model_id),
entries AS (SELECT e.value AS entry FROM jsonb_array_elements(pg_temp.seed_definition()) e),
found AS (SELECT e.entry, pg_temp.seed_find(e.entry, c.model_id, pg_temp.seed_copy_guid(), c.workflow_id) AS id FROM entries e, copy c)
SELECT f.entry ->> 't' AS table_name, f.entry ->> 'k' AS natural_key, 'missing or different in the copy' AS failure
FROM found f
WHERE f.id IS NULL
   OR NOT pg_temp.seed_matches((f.entry -
    > 'c') - ARRAY['Name']
    , pg_temp.seed_content(f.entry ->> 't'
    , f.id))
UNION ALL
SELECT p."TableName", p."RowGuid"::text, 'reference left empty'
FROM "SeedProvenance" p
         JOIN "EntityAnalysisModelActivationRule" r
              ON p."TableName" = 'EntityAnalysisModelActivationRule' AND r."Guid" = p."RowGuid"
         JOIN "EntityAnalysisModelActivationRule" o
              ON o."Name" = r."Name" AND o."EntityAnalysisModelId" <> r."EntityAnalysisModelId"
WHERE (EXISTS (SELECT 1 FROM "CaseWorkflowStatus" os WHERE os."Guid" = o."CaseWorkflowStatusGuid") AND
       r."CaseWorkflowStatusGuid" IS NULL)
   OR (EXISTS (SELECT 1
               FROM "EntityAnalysisModelTtlCounter" oc
               WHERE oc."Guid" = o."EntityAnalysisModelTtlCounterGuid") AND
       r."EntityAnalysisModelTtlCounterGuid" IS NULL);

SELECT (SELECT count(*) FROM "SeedProvenance" WHERE "TableName" <> 'SeedUnit') AS rows_created,
       (SELECT jsonb_array_length(pg_temp.seed_definition()))                  AS rows_defined,
       (SELECT count(*)
        FROM "EntityApproval" a
                 JOIN "EntityAnalysisModelRequestXpath" x ON a."EntityApprovalKindId" = 6 AND a."EntityId" = x."Id"
        WHERE x."EntityAnalysisModelId" = :copy_model_id)                      AS field_approvals;
ROLLBACK;
