DO
$demo$
DECLARE
v_model integer;
    v_tenant
integer;
    v_registry
uuid;
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:CreateEntityAnalysisModelGraphRecallTables') THEN
        RETURN;
END IF;

SELECT pg_temp.seed_model_id(), pg_temp.seed_tenant()
INTO v_model, v_tenant;

IF
EXISTS (SELECT 1 FROM "EntityAnalysisModelGraphRecall" WHERE "EntityAnalysisModelId" = v_model) THEN
        RETURN;
END IF;

SELECT "Guid"
INTO v_registry
FROM "GraphRegistry"
WHERE "Guid" = pg_temp.seed_model_key('GraphRegistry', 'Demonstration payments network')
  AND coalesce("Deleted", 0) = 0;

INSERT INTO "EntityAnalysisModelGraphRecall" ("EntityAnalysisModelId", "Name", "RequestXPathName", "NodeKey",
                                              "GraphRegistryGuid", "CounterpartName",
                                              "ResponsePayload", "ReportTable", "Active", "Locked", "Version",
                                              "CreatedDate", "CreatedUser", "Deleted", "Guid")
VALUES (v_model, 'AccountId', 'AccountId', NULL, v_registry, 'Payee', 1, 0, 1, 0, 1, now() at time zone 'utc',
        'Administrator', 0, pg_temp.seed_model_key('EntityAnalysisModelGraphRecall', 'AccountId')),
       (v_model, 'Payee', 'ToAccountId', 'AccountId', v_registry, 'AccountId', 1, 0, 1, 0, 1, now() at time zone 'utc',
        'Administrator', 0, pg_temp.seed_model_key('EntityAnalysisModelGraphRecall', 'Payee')),
       (v_model, 'Device', 'FingerprintHash', NULL, v_registry, 'AccountId', 1, 0, 1, 0, 1, now() at time zone 'utc',
        'Administrator', 0, pg_temp.seed_model_key('EntityAnalysisModelGraphRecall', 'Device')),
       (v_model, 'Network', 'MAC', NULL, v_registry, 'AccountId', 1, 0, 1, 0, 1, now() at time zone 'utc',
        'Administrator', 0, pg_temp.seed_model_key('EntityAnalysisModelGraphRecall', 'Network')),
       (v_model, 'Email', 'Email', NULL, v_registry, 'AccountId', 1, 0, 1, 0, 1, now() at time zone 'utc',
        'Administrator', 0, pg_temp.seed_model_key('EntityAnalysisModelGraphRecall', 'Email')),
       (v_model, 'Card', 'CreditCardHash', NULL, v_registry, 'AccountId', 1, 0, 1, 0, 1, now() at time zone 'utc',
        'Administrator', 0, pg_temp.seed_model_key('EntityAnalysisModelGraphRecall', 'Card'));

PERFORM
pg_temp.seed_approval(v_tenant, 20, r."Id")
    FROM "EntityAnalysisModelGraphRecall" r WHERE r."EntityAnalysisModelId" = v_model;

INSERT INTO "EntityAnalysisModelActivationRule" ("EntityAnalysisModelId", "Name", "BuilderRuleScript",
                                                 "CoderRuleScript", "RuleScriptTypeId", "Json",
                                                 "ResponseElevation", "EnableCaseWorkflow", "CaseKey", "Active",
                                                 "Locked", "Version", "Guid", "CreatedUser", "CreatedDate",
                                                 "EnableTtlCounter", "ResponsePayload", "ReportTable",
                                                 "EnableNotification", "EnableResponseElevation", "EnableBypass",
                                                 "Visible", "EnableReprocessing",
                                                 "ActivationSample", "Deleted", "Shadow", "EnableProcess")
VALUES (v_model, 'GraphAccountNearConfirmedFraud',
        E 'If (Graph.AccountId.DistanceToConfirmed <= 2) Then\n  Return True\nEnd If', 'Return False', '1',
        '{"not": false, "rules": [{"id": "Graph.AccountId.DistanceToConfirmed", "type": "integer", "field": "Graph.AccountId.DistanceToConfirmed", "input": "number", "value": 2, "operator": "less_or_equal"}], "valid": true, "condition": "AND"}',
        0, 0, '', 1, 0, 1,
        pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'GraphAccountNearConfirmedFraud'), 'Administrator',
        now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0),
       (v_model, 'GraphPayeeIsHubOrInRiskyCommunity', 'Return False',
        E 'If Graph.Payee.Hub Or Graph.Payee.CommunityConfirmedRate > 0.2 Then\n  Return True\nEnd If', '2', NULL,
        0, 0, '', 1, 0, 1,
        pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'GraphPayeeIsHubOrInRiskyCommunity'),
        'Administrator', now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0),
       (v_model, 'GraphFirstPaymentToKnownPayee', 'Return False',
        E 'If Graph.Payee.Known And Not Graph.Payee.Edge.Exists Then\n  Return True\nEnd If', '2', NULL,
        0, 0, '', 1, 0, 1, pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'GraphFirstPaymentToKnownPayee'),
        'Administrator', now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0),
       (v_model, 'GraphSharedDeviceBridgesToConfirmedFraud', 'Return False',
        E 'If Graph.Device.BridgesToTagged Or Graph.Device.RelaxedDistanceToConfirmed <= 1 Then\n  Return True\nEnd If',
        '2', NULL,
        0, 0, '', 1, 0, 1,
        pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'GraphSharedDeviceBridgesToConfirmedFraud'),
        'Administrator', now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0);

PERFORM
pg_temp.seed_approval(v_tenant, 16, r."Id")
    FROM "EntityAnalysisModelActivationRule" r WHERE r."EntityAnalysisModelId" = v_model AND r."Name" LIKE 'Graph%' AND coalesce(r."Deleted", 0) = 0;

INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId",
                                                          "CreatedUser", "EntityAnalysisModelId")
VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
END
$demo$;

SELECT pg_temp.seed_done('jube-seed:Seed:CreateEntityAnalysisModelGraphRecallTables');
