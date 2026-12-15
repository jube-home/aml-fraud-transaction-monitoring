DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_model_guid
uuid;
    v_workflow
uuid;
    v_status
uuid;
    v_range
record;
    v_rule_id
integer;
    v_entry
uuid := md5('jube-seed:Archive:HOLD-DEMO-REQUEST-1')::uuid;
    v_json
jsonb;
    v_request
integer;
    v_added
boolean := false;
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationHeldPaymentWork') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();
    v_model_guid
:= pg_temp.seed_model_guid();
    v_workflow
:= pg_temp.seed_workflow_guid();
    v_status
:= pg_temp.seed_status_guid('First Line Review');

SELECT e.*
INTO v_range
FROM "EntityAnalysisModelResponseElevationRange" e
WHERE e."EntityAnalysisModelId" = v_model
  AND e."Hold" = 1
  AND e."Active" = 1
  AND e."Minimum" <= 4
  AND e."Maximum" >= 4
  AND coalesce(e."Deleted", 0) = 0
ORDER BY e."Id" LIMIT 1;

IF
v_range."Id" IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationHeldPaymentWork', 'No active hold range of the example model covers response elevation 4.');
        RETURN;
END IF;

    IF
v_range."HoldPeriodValue" IS NULL AND pg_temp.seed_is_as_seeded('EntityAnalysisModelResponseElevationRange', v_range."Guid") THEN
UPDATE "EntityAnalysisModelResponseElevationRange"
SET "HoldPeriodValue"    = 4,
    "HoldPeriodInterval" = 'h',
    "HoldPeriodHours"    = 4
WHERE "Id" = v_range."Id";
v_added
:= true;
END IF;

INSERT INTO "EntityAnalysisModelActivationRule" ("EntityAnalysisModelId", "Name", "BuilderRuleScript",
                                                 "CoderRuleScript", "RuleScriptTypeId", "Json",
                                                 "ResponseElevation", "EnableResponseElevation", "ResponseElevationKey",
                                                 "EnableCaseWorkflow", "CaseWorkflowGuid", "CaseWorkflowStatusGuid",
                                                 "CaseKey",
                                                 "Active", "Locked", "Version", "Guid", "CreatedUser", "CreatedDate",
                                                 "EnableTtlCounter", "ResponsePayload", "ReportTable",
                                                 "EnableNotification",
                                                 "EnableBypass", "SendToActivationWatcher", "Visible",
                                                 "EnableReprocessing", "ActivationSample", "Priority", "Shadow",
                                                 "ActivationCounter", "EvaluationCounter",
                                                 "Deleted", "EnableProcess")
SELECT v_model,
       'DeclineDemonstrationPayments',
       E'If (Payload.ChannelId = "DeclineMock") Then\n  Return True\nEnd If', 'Return False',
       '1',
       '{"not": false, "rules": [{"id": "Payload.ChannelId", "type": "string", "field": "Payload.ChannelId", "input": "text", "value": "DeclineMock", "operator": "equal"}], "valid": true, "condition": "AND"}'::jsonb, 7,
       1,
       'AccountId',
       1,
       v_workflow,
       v_status,
       'AccountId',
       1,
       0,
       1,
       pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'DeclineDemonstrationPayments'),
       'Administrator',
       now() at time zone 'utc',
       0,
       1,
       1,
       0,
       0,
       0,
       1,
       0,
       1,
       0,
       0,
       0,
       0,
       0,
       0 WHERE v_workflow IS NOT NULL AND v_status IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelActivationRule" r
                      WHERE (r."EntityAnalysisModelId" = v_model AND lower(r."Name") = lower('DeclineDemonstrationPayments'))
                         OR r."Guid" = pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'DeclineDemonstrationPayments'))
    RETURNING "Id"
INTO v_rule_id;

IF
v_rule_id IS NOT NULL THEN
        PERFORM pg_temp.seed_approval(v_tenant, 16, v_rule_id);
        v_added
:= true;
END IF;

    IF
v_added THEN
        INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId", "CreatedUser", "EntityAnalysisModelId")
        VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
END IF;

    IF
EXISTS (SELECT 1 FROM "Archive" a WHERE a."EntityAnalysisModelInstanceEntryGuid" = v_entry) THEN
        RETURN;
END IF;

SELECT r."Id"
INTO v_rule_id
FROM "EntityAnalysisModelActivationRule" r
WHERE r."EntityAnalysisModelId" = v_model
  AND r."Name" = 'HoldDemonstrationPayments'
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LIMIT 1;

IF
v_rule_id IS NULL THEN
        RETURN;
END IF;

    v_json
:= jsonb_build_object(
        'payload', jsonb_build_object('TxnId', 'HOLD-DEMO-REQUEST-1', 'TxnDateTime', to_char(v_now - interval '1 hour', 'YYYY-MM-DD"T"HH24:MI:SS'),
            'AccountId', 'ACC-HOLD-1', 'CurrencyAmount', 2400, 'AmountEUR', 2400, 'Currency', 'EUR', 'BillingCountry', 'GB', 'ChannelId', 'HoldMock',
            'ResponseCode', '0'),
        'tag', '[]'::jsonb,
        'activation', jsonb_build_object('HoldDemonstrationPayments', jsonb_build_object('visible', true, 'forced', false)),
        'shadowActivation', '{}'::jsonb, 'abstraction', '{}'::jsonb, 'ttlCounter', '{}'::jsonb,
        'responseElevation', jsonb_build_object('value', 4, 'name', v_range."Name", 'createdDate', to_char(v_now - interval '1 hour', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')),
        'responseElevationOutcomeId', 1,
        'prevailingEntityAnalysisModelActivationRuleName', 'HoldDemonstrationPayments', 'entityAnalysisModelActivationRuleCount', 1,
        'entityAnalysisModelGuid', v_model_guid::text, 'entityAnalysisModelName', pg_temp.seed_model_name(),
        'entityAnalysisModelInstanceEntryGuid', v_entry::text,
        'createdDate', to_char(v_now - interval '1 hour', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        'referenceDate', to_char(v_now - interval '1 hour', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        'hold', jsonb_build_object('stateId', 1, 'rangeId', v_range."Id", 'rangeName', v_range."Name", 'rangeMinimum', v_range."Minimum",
            'rangeMaximum', v_range."Maximum", 'elevation', 4, 'stampedDate', to_char(v_now - interval '1 hour', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
            'dueDate', to_char(v_now + interval '3 hours', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), 'legs', '[]'::jsonb));

INSERT INTO "Archive" ("Json", "EntityAnalysisModelInstanceEntryGuid", "EntryKeyValue", "ResponseElevation",
                       "EntityAnalysisModelActivationRuleId",
                       "EntityAnalysisModelId", "ActivationRuleCount", "CreatedDate", "ReferenceDate", "Version",
                       "ResponseElevationOutcomeId")
VALUES (v_json, v_entry, 'HOLD-DEMO-REQUEST-1', 4, v_rule_id, v_model, 1, v_now - interval '1 hour',
        v_now - interval '1 hour', 1, 1);

INSERT INTO "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueFloat",
                          "EntityAnalysisModelInstanceEntryGuid", "Version")
VALUES (1, 'AccountId', 'ACC-HOLD-1', NULL, v_entry, 1),
       (1, 'AmountEUR', NULL, 2400, v_entry, 1),
       (1, 'ChannelId', 'HoldMock', NULL, v_entry, 1);

INSERT INTO "EntityAnalysisModelHoldDecision" ("Guid", "EntityAnalysisModelId", "EntityAnalysisModelInstanceEntryGuid",
                                               "EntryKeyValue", "ActionId",
                                               "Reason", "RangeName", "Elevation", "CreatedDate", "CreatedUser",
                                               "Deleted", "Version")
SELECT md5('jube-seed:EntityAnalysisModelHoldDecision:HOLD-DEMO-REQUEST-1')::uuid, v_model,
       v_entry,
       'HOLD-DEMO-REQUEST-1',
       1,
       'The customer has confirmed the payee by telephone and the amount is in keeping with the account.',
       v_range."Name",
       4,
       v_now - interval '20 minutes', 'Reviewer', 0, 1
WHERE EXISTS (SELECT 1 FROM "UserRegistry" u WHERE u."Name" = 'Reviewer' AND coalesce (u."Deleted", 0) = 0);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationHeldPaymentWork');
