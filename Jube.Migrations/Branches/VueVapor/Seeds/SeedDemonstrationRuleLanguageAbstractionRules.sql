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
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationRuleLanguageAbstractionRules') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

FOR v_rule IN
SELECT *
FROM (VALUES (E 'ExampleAbstractionDeclineCount1Day', E 'If (Payload.ResponseCode <> "0") Then\n  Return True\nEnd If',
              E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.ResponseCode","operator":"not_equal","value":"0"}]}', 1,
              NULL, NULL, 1, 1, E 'd',
              E 'Demonstrates an abstraction rule in the builder: it counts the declined transactions of the account in one day. Typology: card testing. Taxonomy type: Velocity and Volume.'),
             (E 'ExampleAbstractionAppSpend1Day', E 'If (Payload.ChannelId = "App") Then\n  Return True\nEnd If',
              E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.ChannelId","operator":"equal","value":"App"}]}', 3,
              E 'AmountEUR', NULL, 1, 1, E 'd',
              E 'Demonstrates an abstraction rule in the builder that sums: the euro spent through the App channel by the account in one day. Typology: velocity. Taxonomy type: Velocity and Volume.'),
             (E 'ExampleAbstractionForeignCount1Week',
              E 'If (Payload.BillingCountry <> "IE") Then\n  Return True\nEnd If', E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.BillingCountry","operator":"not_equal","value":"IE"}]}', 1,
              NULL, NULL, 1, 7, E 'd',
              E 'Demonstrates an abstraction rule in the builder: how many transactions of the account in one week were billed outside Ireland. Typology: cross-border. Taxonomy type: Cardinality (Same and Different).'),
             (E 'ExampleAbstractionLargeCount30Days', E 'If (Payload.AmountEUR > 1000) Then\n  Return True\nEnd If',
              E 'Return False', 1,
              E '{"condition":"AND","rules":[{"id":"Payload.AmountEUR","operator":"greater","value":"1000"}]}', 1, NULL,
              NULL, 1, 30, E 'd',
              E 'Demonstrates an abstraction rule in the builder: how many transactions of the account in thirty days were above 1000 euro. Typology: high value payment. Taxonomy type: Velocity and Volume.'),
             (E 'ExampleThirdAndFifthAmount1Week', E 'Return False',
              E 'Matched = Cursor.Position = 3 Or Cursor.Position = 5\nIf Cursor.Position >= 5 Then Exit For', 2,
              E '{"rules": [], "condition": "AND"}', 3, E 'AmountEUR', NULL, 1, 7, E 'd',
              E 'Demonstrates picking records by position with the cursor: the sum of the third and the fifth transaction of the account in the week, oldest first, and Exit For stops the walk at the fifth so the rest are never read. Compare PatternThirdAmount1Day. Typology: positional analysis. Taxonomy type: Event Sequencing.'),
             (E 'ExampleDeclinesSinceLastApproval', E 'Return False',
              E 'If Payload.ResponseCode = "0" Then Exit For\nMatched = True', 2, E '{"rules": [], "condition": "AND"}',
              1, NULL, NULL, 2, 7, E 'd',
              E 'Demonstrates descending order with an early exit: the walk starts at the most recent transaction and Exit For stops at the first approval, so the count is the run of declines since the account was last approved. Typology: card testing. Taxonomy type: Event Sequencing.'),
             (E 'ExampleApprovedSpendSkippingCurrent', E 'Return False',
              E 'If Cursor.IsCurrent Then Continue For\nIf Payload.ResponseCode <> "0" Then Continue For\nMatched = True',
              2, E '{"rules": [], "condition": "AND"}', 3, E 'AmountEUR', NULL, 1, 1, E 'd',
              E 'Demonstrates skipping records with Continue For: the current transaction and every decline are skipped, so the sum is what the account had approved in the day before this payment. Compare PatternSumBeforeThisOne1Day. Typology: velocity. Taxonomy type: Velocity and Volume.'),
             (E 'ExampleAverageApprovedTicket1Week', E 'Return False',
              E 'Static total As Double = 0\nStatic count As Integer = 0\nIf Payload.ResponseCode <> "0" Then Continue For\ntotal = total + Payload.AmountEUR\ncount = count + 1\nCursor.Result = total / count',
              2, E '{"rules": [], "condition": "AND"}', 46, NULL, NULL, 1, 7, E 'd',
              E 'Demonstrates a Cursor.Result accumulator with Static variables: a running total and a running count of approved transactions kept along the walk, and Cursor.Result set to their mean, read through the Cursor result function. Typology: behavioural baseline. Taxonomy type: Behavioral Baseline and Ratio.'),
             (E 'ExampleRecentForeignPosition1Week', E 'Return False',
              E 'If Payload.BillingCountry <> "IE" Then\n  Cursor.Result = Cursor.Position\n  Exit For\nEnd If', 2,
              E '{"rules": [], "condition": "AND"}', 46, NULL, NULL, 2, 7, E 'd',
              E 'Demonstrates descending order with Cursor.Result and an early exit: newest first, the position of the most recent transaction billed outside Ireland, so 1 means this very payment and 4 means three home payments since. Typology: cross-border. Taxonomy type: Event Sequencing.'),
             (E 'ExampleConvertedLargeCount1Day', E 'Return False',
              E 'Dim converted As Boolean = Payload.IsCurrencyConverted\nMatched = converted And Payload.AmountEUR > 500',
              2, E '{"rules": [], "condition": "AND"}', 1, NULL, NULL, 1, 1, E 'd',
              E 'Demonstrates a Dim variable in an abstraction rule: a value worked out once per record and then tested, here a converted payment above 500 euro. Typology: conversion abuse. Taxonomy type: Behavioral Baseline and Ratio.')) AS r(name,
                                                                                                                                                                                                                                                    builder_script,
                                                                                                                                                                                                                                                    coder_script,
                                                                                                                                                                                                                                                    script_type,
                                                                                                                                                                                                                                                    json,
                                                                                                                                                                                                                                                    function_id,
                                                                                                                                                                                                                                                    function_key,
                                                                                                                                                                                                                                                    parameters,
                                                                                                                                                                                                                                                    order_id,
                                                                                                                                                                                                                                                    search_value,
                                                                                                                                                                                                                                                    search_interval,
                                                                                                                                                                                                                                                    description)
    LOOP
INSERT
INTO "EntityAnalysisModelAbstractionRule" ("EntityAnalysisModelId", "Name", "BuilderRuleScript", "CoderRuleScript",
                                           "RuleScriptTypeId", "Json",
                                           "SearchKey", "SearchFunctionTypeId", "SearchFunctionKey",
                                           "SearchFunctionParameters", "IterationOrderId", "SearchValue",
                                           "SearchInterval", "Search",
                                           "Offset", "OffsetTypeId", "OffsetValue", "ResponsePayload", "ReportTable",
                                           "Active", "Locked", "InheritedId", "Version", "Guid", "CreatedUser",
                                           "CreatedDate", "Deleted", "Description")
SELECT v_model,
       v_rule.name,
       v_rule.builder_script,
       v_rule.coder_script,
       v_rule.script_type,
       v_rule.json::jsonb, 'AccountId',
       v_rule.function_id,
       v_rule.function_key,
       v_rule.parameters::jsonb, v_rule.order_id,
       v_rule.search_value,
       v_rule.search_interval,
       1,
       0,
       1,
       0,
       0,
       0,
       0,
       0,
       0,
       1,
       pg_temp.seed_model_key('EntityAnalysisModelAbstractionRule', v_rule.name),
       'Administrator',
       now() at time zone 'utc',
       0,
       v_rule.description WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelAbstractionRule" o
                          WHERE (o."EntityAnalysisModelId" = v_model AND lower(o."Name") = lower(v_rule.name))
                             OR o."Guid" = pg_temp.seed_model_key('EntityAnalysisModelAbstractionRule', v_rule.name))
        RETURNING "Id"
INTO v_id;

IF
v_id IS NOT NULL THEN
            PERFORM pg_temp.seed_approval(v_tenant, 11, v_id);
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

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRuleLanguageAbstractionRules');
