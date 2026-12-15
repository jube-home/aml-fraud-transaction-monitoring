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
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationRuleLanguageAbstractionCalculations') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

FOR v_rule IN
SELECT *
FROM (VALUES (E 'ExampleApprovedShareWithZeroGuard',
              E 'If Abstraction.ResponseCodeEqual0Volume + Abstraction.NotResponseCodeEqual0Volume = 0 Then\n  Return 0\nEnd If\nReturn Abstraction.ResponseCodeEqual0Volume / (Abstraction.ResponseCodeEqual0Volume + Abstraction.NotResponseCodeEqual0Volume)',
              E 'Demonstrates an abstraction calculation with a zero guard: the approved share of the volume of the account, and 0 when there is no volume at all, so the division never runs on nothing. Typology: behavioural baseline. Taxonomy type: Behavioral Baseline and Ratio.'),
             (E 'ExampleDeclineShareCalculation',
              E 'Return Abstraction.NotResponseCodeEqual0Volume.ShareOfSumWith(Abstraction.ResponseCodeEqual0Volume).ZeroIfUndefined()',
              E 'Demonstrates an abstraction calculation with the ShareOfSumWith step: the declined share of the volume, ZeroIfUndefined turning an empty pair into 0. Typology: card testing. Taxonomy type: Behavioral Baseline and Ratio.'),
             (E 'ExampleAverageTicketCalculation',
              E 'If TTLCounter.TtlCounterAll = 0 Then\n  Return 0\nEnd If\nReturn Abstraction.ResponseCodeEqual0Volume / TTLCounter.TtlCounterAll',
              E 'Demonstrates an abstraction calculation for the average ticket: the approved volume divided by the number of transactions in the counter, guarded against an empty counter. Typology: behavioural baseline. Taxonomy type: Behavioral Baseline and Ratio.'),
             (E 'ExampleUndefinedRatioCalculation',
              E 'Return Abstraction.NotResponseCodeEqual0Volume.RatioOf(Abstraction.ResponseCodeEqual0Volume)',
              E 'Demonstrates an abstraction calculation that is undefined on purpose: with RatioOf an empty denominator gives NaN, which fails every comparison in the rules that read it, so they fail closed. Typology: behavioural baseline. Taxonomy type: Behavioral Baseline and Ratio.')) AS r(name, script, description)
    LOOP
INSERT
INTO "EntityAnalysisModelAbstractionCalculation" ("EntityAnalysisModelId", "Name", "FunctionScript", "Active", "Locked",
                                                  "Version", "InheritedId", "ResponsePayload", "ReportTable",
                                                  "Guid", "CreatedUser", "CreatedDate", "Deleted", "Description")
SELECT v_model,
       v_rule.name,
       v_rule.script,
       0,
       0,
       1,
       0,
       0,
       0,
       pg_temp.seed_model_key('EntityAnalysisModelAbstractionCalculation', v_rule.name),
       'Administrator',
       now() at time zone 'utc',
       0,
       v_rule.description WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelAbstractionCalculation" o
                          WHERE (o."EntityAnalysisModelId" = v_model AND lower(o."Name") = lower(v_rule.name))
                             OR o."Guid" = pg_temp.seed_model_key('EntityAnalysisModelAbstractionCalculation', v_rule.name))
        RETURNING "Id"
INTO v_id;

IF
v_id IS NOT NULL THEN
            PERFORM pg_temp.seed_approval(v_tenant, 12, v_id);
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

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRuleLanguageAbstractionCalculations');
