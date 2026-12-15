DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_added
integer := 0;
    v_rule
record;
    v_id
integer;
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationRuleLanguageGatewayRules') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

FOR v_rule IN
SELECT *
FROM (VALUES (E 'ExampleGatewayChannelFilter',
              E 'If (Payload.ChannelId.MatchIn("Web", "App").ToBoolean()) Then\n  Return True\nEnd If',
              E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.ChannelId","operator":"in","value":"Web, App"}]}',
              E 'Demonstrates a gateway rule in the builder: only payments from the Web and App channels go on to the model. Typology: scope control. Taxonomy type: Static and Match Screening.'),
             (E 'ExampleGatewayAmountFloor', E 'If (Payload.AmountEUR > 0) Then\n  Return True\nEnd If',
              E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.AmountEUR","operator":"greater","value":"0"}]}',
              E 'Demonstrates a gateway rule in the builder: zero and negative amounts are kept out of the model. Typology: scope control. Taxonomy type: Static and Match Screening.'),
             (E 'ExampleGatewayCurrencyList',
              E 'If (Payload.Currency.MatchIn("EUR", "GBP", "USD").ToBoolean()) Then\n  Return True\nEnd If',
              E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.Currency","operator":"in","value":"EUR, GBP, USD"}]}',
              E 'Demonstrates a gateway rule in the builder: only the currencies the model was built for are processed. Typology: scope control. Taxonomy type: Cardinality (Same and Different).'),
             (E 'ExampleGatewaySkipTestService', E 'Return False',
              E 'If Payload.ServiceCode = "TEST" Then\n  Return False\nEnd If\nReturn True', 2,
              E '{"rules": [], "condition": "AND"}',
              E 'Demonstrates a gateway rule in the coder: test traffic from the TEST service code is never processed. Typology: scope control. Taxonomy type: Static and Match Screening.'),
             (E 'ExampleGatewayEarlyExit', E 'Return False',
              E 'If Payload.IsModification Then\n  Return True\nEnd If\nReturn Payload.CurrencyAmount > 0', 2,
              E '{"rules": [], "condition": "AND"}',
              E 'Demonstrates an early exit in a gateway rule: modifications are let through at once, before any other test. Typology: scope control. Taxonomy type: Event Sequencing.'),
             (E 'ExampleGatewayDenyListIp', E 'Return False',
              E 'Return List.IPDenyList.Contains(Payload.IP) Or Payload.CurrencyAmount > 0', 2,
              E '{"rules": [], "condition": "AND"}',
              E 'Demonstrates a model list in a gateway rule: payments from an IP address on IPDenyList are still processed, so the activation rules can see them, but only when the amount is real. Typology: known bad infrastructure. Taxonomy type: Static and Match Screening.')) AS r(name, builder_script, coder_script, script_type, json, description)
    LOOP
INSERT
INTO "EntityAnalysisModelGatewayRule" ("EntityAnalysisModelId", "Name", "BuilderRuleScript", "CoderRuleScript",
                                       "RuleScriptTypeId", "Json",
                                       "Priority", "MaxResponseElevation", "GatewaySample", "Active", "Locked",
                                       "Version", "Guid", "CreatedUser", "CreatedDate", "Deleted", "Description")
SELECT v_model
     , v_rule.name
     , v_rule.builder_script
     , v_rule.coder_script
     , v_rule.script_type
     , v_rule.json::jsonb, 1
     , 0
     , 1
     , 0
     , 0
     , 1
     , pg_temp.seed_model_key('EntityAnalysisModelGatewayRule', v_rule.name)
     , 'Administrator'
     , now() at time zone 'utc'
     , 0
     , v_rule.description WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelGatewayRule" o
                          WHERE (o."EntityAnalysisModelId" = v_model AND lower(o."Name") = lower(v_rule.name))
                             OR o."Guid" = pg_temp.seed_model_key('EntityAnalysisModelGatewayRule', v_rule.name))
        RETURNING "Id"
INTO v_id;

IF
v_id IS NOT NULL THEN
            PERFORM pg_temp.seed_approval(v_tenant, 9, v_id);
            v_added
:= v_added + 1;
            v_id
:= NULL;
END IF;
END LOOP;

    IF
v_added > 0 THEN
        INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId", "CreatedUser", "EntityAnalysisModelId")
        VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
END IF;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRuleLanguageGatewayRules');
