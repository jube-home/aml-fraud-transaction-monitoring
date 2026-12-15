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
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationRuleLanguageInlineFunctions') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

FOR v_rule IN
SELECT *
FROM (VALUES (E 'ExampleCountryCurrencyFunction',
              E 'If Payload.Email.Contains("@") Then\n  Return Payload.BillingCountry & "-" & Payload.Currency\nEnd If\nReturn ""',
              1,
              E 'Demonstrates an inline function that derives text: the billing country and currency joined with a dash, such as IE-EUR, so rules compare one value instead of two, and an empty text when there is no email address to tie the payment to. Typology: currency mismatch. Taxonomy type: Cardinality (Same and Different).'),
             (E 'ExampleAmountBandFunction',
              E 'If Payload.AmountEUR < 100 Then\n  Return 1\nElseIf Payload.AmountEUR < 1000 Then\n  Return 2\nElseIf Payload.AmountEUR < 10000 Then\n  Return 3\nEnd If\nReturn 4',
              3,
              E 'Demonstrates an inline function that derives a number: an amount band from 1 to 4 that rules can test with one comparison instead of repeating the limits. Typology: behavioural baseline. Taxonomy type: Behavioral Baseline and Ratio.')) AS r(name, script, return_type, description)
    LOOP
INSERT
INTO "EntityAnalysisModelInlineFunction" ("EntityAnalysisModelId", "Name", "FunctionScript", "ReturnDataTypeId",
                                          "Active", "Locked", "Version", "InheritedId", "ResponsePayload",
                                          "ReportTable", "Guid", "CreatedUser", "CreatedDate", "Deleted", "Description")
SELECT v_model,
       v_rule.name,
       v_rule.script,
       v_rule.return_type,
       0,
       0,
       1,
       0,
       0,
       0,
       pg_temp.seed_model_key('EntityAnalysisModelInlineFunction', v_rule.name),
       'Administrator',
       now() at time zone 'utc',
       0,
       v_rule.description WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelInlineFunction" o
                          WHERE (o."EntityAnalysisModelId" = v_model AND lower(o."Name") = lower(v_rule.name))
                             OR o."Guid" = pg_temp.seed_model_key('EntityAnalysisModelInlineFunction', v_rule.name))
        RETURNING "Id"
INTO v_id;

IF
v_id IS NOT NULL THEN
            PERFORM pg_temp.seed_approval(v_tenant, 8, v_id);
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

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRuleLanguageInlineFunctions');
