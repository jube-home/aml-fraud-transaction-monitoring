DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_workflow
uuid;
    v_status
uuid;
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationPaymentHold') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();
    v_workflow
:= pg_temp.seed_workflow_guid();
    v_status
:= pg_temp.seed_status_guid('First Line Review');

    IF
v_workflow IS NULL OR v_status IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationPaymentHold', 'The example workflow or its First Line Review status could not be resolved.');
        RETURN;
END IF;

    IF
NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e
                   WHERE e."EntityAnalysisModelId" = v_model AND e."Hold" = 1 AND coalesce(e."Decline", 0) = 0 AND e."Active" = 1
                     AND e."Minimum" <= 4 AND e."Maximum" >= 4 AND coalesce(e."Deleted", 0) = 0) THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationPaymentHold', 'No active hold range of the example model covers response elevation 4.');
        RETURN;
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
       'HoldDemonstrationPayments',
       E'If (Payload.ChannelId = "HoldMock") Then\n  Return True\nEnd If', 'Return False',
       '1',
       '{"not": false, "rules": [{"id": "Payload.ChannelId", "type": "string", "field": "Payload.ChannelId", "input": "text", "value": "HoldMock", "operator": "equal"}], "valid": true, "condition": "AND"}',
       4,
       1,
       'AccountId',
       1,
       v_workflow,
       v_status,
       'AccountId',
       1,
       0,
       1,
       pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'HoldDemonstrationPayments'),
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
       0 WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelActivationRule" r
                      WHERE r."EntityAnalysisModelId" = v_model
                        AND (lower(r."Name") = lower('HoldDemonstrationPayments')
                             OR r."Guid" = pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'HoldDemonstrationPayments')));

IF
FOUND THEN
        PERFORM pg_temp.seed_approval(v_tenant, 16, r."Id")
        FROM "EntityAnalysisModelActivationRule" r
        WHERE r."EntityAnalysisModelId" = v_model AND r."Guid" = pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'HoldDemonstrationPayments');

UPDATE "EntityAnalysisModelResponseElevationRange" e
SET "Description" = 'Holds the payment for a person to release or refuse. The demonstration rule HoldDemonstrationPayments reaches this level for transactions of channel HoldMock.'
WHERE e."EntityAnalysisModelId" = v_model
  AND e."Description" =
      'Holds the payment for a person to release or refuse. No demonstration rule reaches this level, so nothing is held until one is raised to it.';

INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId",
                                                          "CreatedUser", "EntityAnalysisModelId")
VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
END IF;

INSERT INTO "EntityAnalysisModelReleaseHook" ("Guid", "EntityAnalysisModelId", "Name", "Active", "Locked",
                                              "SourceField", "SourceValue", "ReleaseUrl", "RefuseUrl",
                                              "HttpEndpointTypeId",
                                              "EnableNotification", "NotificationTypeId", "NotificationDestination",
                                              "ReleaseNotificationSubject", "ReleaseNotificationBody",
                                              "RefuseNotificationSubject", "RefuseNotificationBody",
                                              "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_model_key('EntityAnalysisModelReleaseHook', 'Demonstration release (mock bank)'),
       v_model,
       'Demonstration release (mock bank)',
       1,
       0,
       'ChannelId',
       'HoldMock',
       'http://localhost:5001/api/MockPaymentHold/Release',
       'http://localhost:5001/api/MockPaymentHold/Refuse',
       1,
       0,
       1,
       'payments.operations@example.com',
       'Your payment has been sent',
       'The payment we were checking has now been sent.',
       'Your payment has not been sent',
       'We have not sent the payment we were checking. Please contact us.',
       now() at time zone 'utc',
       'Administrator',
       0,
       1 WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelReleaseHook" h
                      WHERE h."EntityAnalysisModelId" = v_model
                        AND (h."Guid" = pg_temp.seed_model_key('EntityAnalysisModelReleaseHook', 'Demonstration release (mock bank)')
                             OR lower(h."Name") = lower('Demonstration release (mock bank)')));

IF
FOUND THEN
        PERFORM pg_temp.seed_approval(v_tenant, 25, h."Id")
        FROM "EntityAnalysisModelReleaseHook" h
        WHERE h."EntityAnalysisModelId" = v_model AND h."Guid" = pg_temp.seed_model_key('EntityAnalysisModelReleaseHook', 'Demonstration release (mock bank)');
END IF;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationPaymentHold');
