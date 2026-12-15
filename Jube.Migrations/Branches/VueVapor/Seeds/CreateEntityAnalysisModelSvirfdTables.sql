DO
$demo$
DECLARE
v_model integer;
    v_tenant
integer;
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:CreateEntityAnalysisModelSvirfdTables') THEN
        RETURN;
END IF;

SELECT pg_temp.seed_model_id(), pg_temp.seed_tenant()
INTO v_model, v_tenant;

IF
EXISTS (SELECT 1 FROM "EntityAnalysisModelSvirfd" WHERE "EntityAnalysisModelId" = v_model) THEN
        RETURN;
END IF;

UPDATE "EntityAnalysisModelRequestXpath"
SET "DataTypeId"   = 8,
    "DefaultValue" = CASE WHEN "DefaultValue" = '123.456.789.200' THEN '8.8.8.8' ELSE "DefaultValue" END
WHERE "EntityAnalysisModelId" = v_model
  AND "Name" = 'IP'
  AND coalesce("DataTypeId", 1) = 1
  AND coalesce("Deleted", 0) = 0
  AND pg_temp.seed_is_as_seeded('EntityAnalysisModelRequestXpath', "Guid");

UPDATE "EntityAnalysisModelRequestXpathVersion" v
SET "DataTypeId"   = 8,
    "DefaultValue" = CASE
                         WHEN v."DefaultValue" = '123.456.789.200' THEN '8.8.8.8'
                         ELSE v."DefaultValue" END FROM "EntityAnalysisModelRequestXpath" f
WHERE f."Id" = v."EntityAnalysisModelRequestXpathId"
  AND f."EntityAnalysisModelId" = v_model
  AND f."Name" = 'IP'
  AND f."DataTypeId" = 8
  AND v."Name" = 'IP'
  AND coalesce (v."DataTypeId"
    , 1) = 1;

IF
NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelRequestXpath"
        WHERE "EntityAnalysisModelId" = v_model AND "Name" = 'IP' AND "DataTypeId" = 8 AND coalesce("Deleted", 0) = 0) THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:CreateEntityAnalysisModelSvirfdTables', 'The IP field of the target model is not an address field.');
        RETURN;
END IF;

INSERT INTO "EntityAnalysisModelSvirfd" ("EntityAnalysisModelId", "Name", "RequestXPathName",
                                         "ResponsePayload", "ReportTable", "Active", "Locked", "Version", "CreatedDate",
                                         "CreatedUser", "Deleted", "Guid")
VALUES (v_model, 'IP', 'IP', 1, 1, 1, 0, 1, now() at time zone 'utc', 'Administrator', 0,
        pg_temp.seed_model_key('EntityAnalysisModelSvirfd', 'IP'));

PERFORM
pg_temp.seed_approval(v_tenant, 21, r."Id")
    FROM "EntityAnalysisModelSvirfd" r WHERE r."EntityAnalysisModelId" = v_model AND r."Guid" = pg_temp.seed_model_key('EntityAnalysisModelSvirfd', 'IP');

INSERT INTO "EntityAnalysisModelActivationRule" ("EntityAnalysisModelId", "Name", "BuilderRuleScript",
                                                 "CoderRuleScript", "RuleScriptTypeId", "Json",
                                                 "ResponseElevation", "EnableCaseWorkflow", "CaseKey", "Active",
                                                 "Locked", "Version", "Guid", "CreatedUser", "CreatedDate",
                                                 "EnableTtlCounter", "ResponsePayload", "ReportTable",
                                                 "EnableNotification", "EnableResponseElevation", "EnableBypass",
                                                 "Visible", "EnableReprocessing",
                                                 "ActivationSample", "Deleted", "Shadow", "EnableProcess")
VALUES (v_model, 'SvirfdIpIsVpnOrTor', 'Return False',
        E 'If Svirfd.IP.Privacy.Vpn = True Or Svirfd.IP.Privacy.Tor = True Or Svirfd.IP.Privacy.Relay = True Then\n  Return True\nEnd If',
        '2', NULL,
        0, 0, '', 1, 0, 1, pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'SvirfdIpIsVpnOrTor'),
        'Administrator', now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0),
       (v_model, 'SvirfdIpIsHostingOrInvalidRoute', 'Return False',
        E 'If Svirfd.IP.Connection.Hosting = True Or Svirfd.IP.Routing.Origin.Rpki = "invalid" Or Svirfd.IP.Bogon = True Then\n  Return True\nEnd If',
        '2', NULL,
        0, 0, '', 1, 0, 1,
        pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'SvirfdIpIsHostingOrInvalidRoute'), 'Administrator',
        now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0),
       (v_model, 'SvirfdIpFarFromAccount', 'Return False',
        E 'If Svirfd.IP.DistanceKm(Data.AccountLatitude, Data.AccountLongitude) > 500 Then\n  Return True\nEnd If', '2',
        NULL,
        0, 0, '', 1, 0, 1, pg_temp.seed_model_key('EntityAnalysisModelActivationRule', 'SvirfdIpFarFromAccount'),
        'Administrator', now() at time zone 'utc', 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 0);

PERFORM
pg_temp.seed_approval(v_tenant, 16, r."Id")
    FROM "EntityAnalysisModelActivationRule" r WHERE r."EntityAnalysisModelId" = v_model AND r."Name" LIKE 'Svirfd%' AND coalesce(r."Deleted", 0) = 0;

INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId",
                                                          "CreatedUser", "EntityAnalysisModelId")
VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
END
$demo$;

SELECT pg_temp.seed_done('jube-seed:Seed:CreateEntityAnalysisModelSvirfdTables');
