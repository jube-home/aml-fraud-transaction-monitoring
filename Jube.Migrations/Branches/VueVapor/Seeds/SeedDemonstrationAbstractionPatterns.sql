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
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationAbstractionPatterns') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

FOR v_rule IN
SELECT *
FROM (VALUES ('PatternThirdAmount1Day', 13, 'AmountEUR', NULL, 1, 1, 'd',
              E 'Matched = Cursor.Position = 3\nIf Cursor.Position >= 3 Then Exit For',
              'The Nth record: the amount of the third transaction of the account in one day, oldest first. Exit For ends the walk once it is found.'),
             ('PatternFirstFiveDeclines1Week', 1, NULL, NULL, 1, 7, 'd',
              E 'Matched = Payload.ResponseCode <> "0"\nIf Cursor.Matches >= 5 Then Exit For',
              'The first N matching records: counts declines over a week and stops at the fifth, so the value is never above five.'),
             ('PatternSumBeforeThisOne1Day', 3, 'AmountEUR', NULL, 1, 1, 'd',
              E 'If Cursor.IsCurrent Then Continue For\nMatched = True',
              'Skip the transaction being processed: what the account had already spent in the day before this transaction.'),
             ('PatternMostRecentThree1Week', 3, 'AmountEUR', NULL, 2, 7, 'd',
              E 'If Cursor.Position > 3 Then Exit For\nMatched = True',
              'Descending order: the walk starts at the most recent transaction, so the sum is of the last three transactions of the week.'),
             ('PatternTransactionsToReach1000', 46, NULL, NULL, 1, 7, 'd',
              E 'Static total As Double = 0\ntotal = total + Payload.AmountEUR\nCursor.Result = Cursor.Position\nIf total >= 1000 Then Exit For',
              'Running total until a limit: how many transactions it took the account to reach 1000 euro in the week. A Static variable keeps its value along the walk.'),
             ('PatternShareOfPositionsDeclined1Day', 46, NULL, NULL, 1, 1, 'd',
              E 'Static declines As Integer = 0\nIf Payload.ResponseCode <> "0" Then declines = declines + 1\nCursor.Result = declines / Cursor.Position',
              'Return a value the rule computes: the share of the transactions of the day that were declined, between 0 and 1.'),
             ('PatternCountryChanges1Week', 46, NULL, NULL, 1, 7, 'd',
              E 'Static previous As String = ""\nStatic changes As Integer = 0\nIf Not Cursor.IsFirst Then\n  If Payload.BillingCountry <> previous Then changes = changes + 1\nEnd If\nprevious = Payload.BillingCountry\nCursor.Result = changes',
              'Comparing each record with the one before: how many times the billing country changed during the week.'),
             ('PatternLargestStepUp1Week', 46, NULL, NULL, 1, 7, 'd',
              E 'Static previous As Double = 0\nStatic largest As Double = 0\nIf Not Cursor.IsFirst Then\n  If Payload.AmountEUR - previous > largest Then largest = Payload.AmountEUR - previous\nEnd If\nprevious = Payload.AmountEUR\nCursor.Result = largest',
              'The largest increase in euro from one transaction of the account to the next during the week.'),
             ('PatternPercentile90Amount30Days', 26, 'AmountEUR', '{"percentile": 90}', 1, 30, 'd',
              E 'Return True',
              'A function with a parameter: the amount below which nine in ten of the transactions of the last thirty days fall.'),
             ('PatternTrimmedMeanAmount30Days', 19, 'AmountEUR', '{"trimFraction": 0.1}', 1, 30, 'd',
              E 'Return True',
              'The mean amount of thirty days with the highest and lowest tenth removed, so one very large payment does not move it.'),
             ('PatternShareAbove500Amount1Week', 37, 'AmountEUR', '{"threshold": 500}', 1, 7, 'd',
              E 'Return True',
              'The share of the transactions of the week whose amount is above 500 euro.')) AS r(name, function_id,
                                                                                                 function_key,
                                                                                                 parameters, order_id,
                                                                                                 search_value,
                                                                                                 search_interval,
                                                                                                 script, description)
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
       'Return False',
       v_rule.script,
       2,
       '{"rules": [], "condition": "AND"}'::jsonb, 'AccountId',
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
       1,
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

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationAbstractionPatterns');
