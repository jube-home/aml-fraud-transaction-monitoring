DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_workflow
uuid;
    v_first
uuid;
    v_super
uuid;
    v_not
uuid;
    v_now
timestamp := now() at time zone 'utc';
    v_people
text[] := ARRAY['Amara Okafor', 'Tomasz Kowalski', 'Priya Raman', 'Jonas Berg', 'Mei Lin', 'Carlos Mendes', 'Lena Fischer', 'Daniel Brooks'];
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationCaseOutcomes') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();
    v_workflow
:= pg_temp.seed_workflow_guid();
    v_first
:= pg_temp.seed_status_guid('First Line Review');
    v_super
:= pg_temp.seed_status_guid('Supervisor Review');
    v_not
:= pg_temp.seed_status_guid('Not Fraudulent');

    IF
v_workflow IS NULL OR v_not IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationCaseOutcomes', 'The example workflow or its Not Fraudulent status could not be resolved.');
        RETURN;
END IF;

    CREATE
TEMP TABLE outcome_move ON COMMIT DROP
AS
SELECT c."Id"                     AS id,
       c."CaseWorkflowStatusGuid" AS previous,
       c."ClosedDate"             AS closed,
       c."ClosedUser"             AS closer,
       c."CaseKey"                AS case_key,
       c."CaseKeyValue"           AS case_key_value
FROM "Case" c
WHERE c."CaseWorkflowGuid" = v_workflow
  AND c."ClosedStatusId" = 3
  AND c."ClosedReasonId" IN (1, 2, 7)
  AND c."ClosedDate" IS NOT NULL
  AND c."CaseWorkflowStatusGuid" IN (v_first, v_super)
  AND c."ClosedUser" = ANY (v_people)
  AND EXISTS (SELECT 1
              FROM "Archive" a
              WHERE a."EntityAnalysisModelInstanceEntryGuid" = c."EntityAnalysisModelInstanceEntryGuid"
                AND a."EntityAnalysisModelId" = v_model
                AND a."EntryKeyValue" LIKE 'EXE-%')
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND NOT (e."CreatedUser" = ANY (v_people || ARRAY['Automation', 'Ask Jooby'])))
  AND NOT EXISTS (SELECT 1 FROM "Case" o WHERE o."CaseWorkflowStatusGuid" = v_not);

UPDATE "Case" c
SET "CaseWorkflowStatusGuid" = v_not FROM outcome_move m
WHERE c."Id" = m.id;

UPDATE "CaseStatusTransition" t
SET "ExitReasonId" = 1,
    "ExitedDate"   = m.closed - interval '2 minutes', "DurationSeconds" = greatest(0, extract (epoch FROM (m.closed - interval '2 minutes' - t."EnteredDate")):: integer)
FROM outcome_move m
WHERE t."CaseId" = m.id AND t."CaseWorkflowStatusGuid" = m.previous AND t."ExitedDate" = m.closed;

INSERT INTO "CaseStatusTransition" ("CaseId", "CaseWorkflowGuid", "CaseWorkflowStatusGuid",
                                    "PreviousCaseWorkflowStatusGuid", "EnterReasonId",
                                    "EnteredDate", "EnteredUser", "ExitReasonId", "ExitedDate", "ExitedUser",
                                    "DurationSeconds")
SELECT m.id,
       v_workflow,
       v_not,
       m.previous,
       2,
       m.closed - interval '2 minutes', m.closer, 2, m.closed, m.closer, 120
FROM outcome_move m;

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "After", "CreatedUser", "CreatedDate", "CaseKey", "CaseKeyValue",
                         "CaseId")
SELECT 9, m.previous::text, v_not::text, m.closer, m.closed - interval '2 minutes', m.case_key, m.case_key_value, m.id
FROM outcome_move m;

INSERT INTO "EntityRiskRating" ("TenantRegistryId", "KeyName", "KeyValue", "Version", "TierId", "Score", "SourceId",
                                "Reason", "ReviewByDate",
                                "CreatedUser", "CreatedDate")
SELECT v_tenant,
       'AccountId',
       h.account,
       1,
       h.tier,
       h.score,
       1,
       h.reason,
       v_now + interval '180 days', 'Administrator', v_now - interval '400 days'
FROM (
    (SELECT c."CaseKeyValue" AS account, 3 AS tier, 82 AS score, 'Onboarding assessment: cash intensive business with cross border payments.' AS reason
    FROM "Case" c JOIN "CaseWorkflowStatus" s ON s."Guid" = c."CaseWorkflowStatusGuid"
    WHERE c."CaseWorkflowGuid" = v_workflow AND c."CaseKey" = 'AccountId' AND c."ClosedStatusId" = 3 AND s."OutcomeId" = 1
    AND c."CaseKeyValue" LIKE 'ACC-%' AND c."CaseKeyValue" NOT IN ('ACC-441', 'ACC-778', 'ACC-915', 'ACC-102')
    GROUP BY c."CaseKeyValue" ORDER BY count (*) DESC, c."CaseKeyValue" LIMIT 5)
    UNION ALL
    (SELECT c."CaseKeyValue", 1, 18, 'Onboarding assessment: salaried customer with a settled pattern of payments.'
    FROM "Case" c JOIN "CaseWorkflowStatus" s ON s."Guid" = c."CaseWorkflowStatusGuid"
    WHERE c."CaseWorkflowGuid" = v_workflow AND c."CaseKey" = 'AccountId' AND c."ClosedStatusId" = 3 AND s."OutcomeId" IN (1, 2)
    AND c."CaseKeyValue" LIKE 'ACC-%' AND c."CaseKeyValue" NOT IN ('ACC-441', 'ACC-778', 'ACC-915', 'ACC-102')
    GROUP BY c."CaseKeyValue" HAVING count (*) FILTER (WHERE s."OutcomeId" = 1) = 0 ORDER BY count (*) DESC, c."CaseKeyValue" LIMIT 5)
    ) AS h
WHERE NOT EXISTS (SELECT 1 FROM "EntityRiskRating" r WHERE r."TenantRegistryId" = v_tenant
  AND r."KeyName" = 'AccountId'
  AND r."KeyValue" = h.account);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationCaseOutcomes');
