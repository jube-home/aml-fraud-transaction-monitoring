DO
$seed$
DECLARE
v_model integer;
    v_rule
record;
    v_now
timestamp := date_trunc('minute', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationReprocessingRecords') THEN
        RETURN;
END IF;

    v_model
:= pg_temp.seed_model_id();

SELECT r.*
INTO v_rule
FROM "EntityAnalysisModelReprocessingRule" r
WHERE r."EntityAnalysisModelId" = v_model
  AND r."Name" = 'ReprocessHighValueWithCurrentRules'
  AND r."CreatedUser" = 'Tomasz Kowalski'
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LIMIT 1;

IF
v_rule."Id" IS NOT NULL THEN
UPDATE "EntityAnalysisModelReprocessingRuleInstance" i
SET "WindowFromDate" = i."ReferenceDate" - interval '90 days', "WindowToDate" = i."ReferenceDate", "SnapshotDate" = i."StartedDate", "RuleScriptTypeId" = v_rule."RuleScriptTypeId", "RuleScript" = v_rule."CoderRuleScript", "ReprocessingSample" = v_rule."ReprocessingSample", "RewrittenCount" = CASE WHEN i."StatusId" = 4 THEN i."MatchedCount"
END
,
            "UnchangedCount" = CASE WHEN i."StatusId" = 4 THEN i."ProcessedCount" - i."MatchedCount"
END
,
            "NoGatewayMatchCount" = CASE WHEN i."StatusId" = 4 THEN 0
END
,
            "PartialHistoryCount" = CASE WHEN i."StatusId" = 4 THEN 0
END
,
            "FailureCategoryId" = CASE WHEN i."StatusId" = 5 THEN 4
END
WHERE i."EntityAnalysisModelReprocessingRuleId" = v_rule."Id" AND i."CreatedUser" = 'Tomasz Kowalski' AND i."StatusId" IN (4, 5)
          AND i."RuleScript" IS NULL;

INSERT INTO "EntityAnalysisModelReprocessingRuleInstance" ("EntityAnalysisModelReprocessingRuleId", "StatusId",
                                                           "CreatedDate", "StartedDate",
                                                           "AvailableCount", "SampledCount", "MatchedCount",
                                                           "ProcessedCount", "CompletedDate", "ErrorCount",
                                                           "ReferenceDate", "Deleted", "CreatedUser",
                                                           "Version", "WindowFromDate", "WindowToDate", "SnapshotDate",
                                                           "RuleScriptTypeId", "RuleScript", "ReprocessingSample",
                                                           "RewrittenCount",
                                                           "UnchangedCount", "NoGatewayMatchCount",
                                                           "PartialHistoryCount")
SELECT v_rule."Id",
       4,
       v_now - interval '6 days', v_now - interval '6 days', 24800, 24800, 2051, 24800, v_now - interval '6 days' + interval '16 minutes', 0, v_now - interval '6 days', 0, 'Administrator', 1, v_now - interval '96 days', v_now - interval '6 days', v_now - interval '6 days', v_rule."RuleScriptTypeId", v_rule."CoderRuleScript", v_rule."ReprocessingSample", 1894, 22594, 312, 157
WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelReprocessingRuleInstance" o
    WHERE o."EntityAnalysisModelReprocessingRuleId" = v_rule."Id"
  AND coalesce (o."PartialHistoryCount"
    , 0)
    > 0);
END IF;

INSERT INTO "EntityAnalysisModelReprocessingRule" ("EntityAnalysisModelId", "Active", "Locked", "Priority", "Name",
                                                   "CreatedDate", "Version",
                                                   "CreatedUser", "Deleted", "ReprocessingSample", "CoderRuleScript",
                                                   "RuleScriptTypeId", "ReprocessingValue", "ReprocessingInterval",
                                                   "BuilderRuleScript", "Description")
SELECT v_model,
       1,
       0,
       2,
       'ReprocessOneAccountLastWeek',
       now() at time zone 'utc',
       1,
       'Administrator',
       0,
       100,
       E'If (Payload.AccountId = "ACC-441") Then\n    Return True\nEnd If\nReturn False', 2,
       7,
       'd',
       'Return False',
       'A narrow filter, one account over seven days, that has not been run yet.' WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelReprocessingRule" r
                      WHERE r."EntityAnalysisModelId" = v_model AND lower(r."Name") = lower('ReprocessOneAccountLastWeek'));
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationReprocessingRecords');
