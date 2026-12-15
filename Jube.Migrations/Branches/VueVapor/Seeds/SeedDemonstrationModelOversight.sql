DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_model_guid
uuid;
    v_model_version
integer;
    v_series
record;
    v_today
timestamp := date_trunc('day', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationModelOversight') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

SELECT m."Guid", coalesce(m."Version", 1)
INTO v_model_guid, v_model_version
FROM "EntityAnalysisModel" m
WHERE m."Id" = v_model;

INSERT INTO "ModelGovernanceRecord" ("TenantRegistryId", "KindId", "ModelGuid", "Version", "OwnerUser",
                                     "IntendedPurpose", "RiskTierId",
                                     "HumanOversight", "NextReviewDate", "CreatedUser", "CreatedDate")
SELECT v_tenant,
       4,
       h."Guid",
       1,
       'Supervisor',
       'Asks an external scoring endpoint for a second opinion on the likelihood of fraud, so that rules can compare it with the trained adaptation.',
       1,
       'The score alone closes nothing and declines nothing. A rule that reads it raises a case for a person to decide.',
       (now() at time zone 'utc') + interval '90 days', 'Administrator', now() at time zone 'utc'
FROM "EntityAnalysisModelHttpAdaptation" h
WHERE h."EntityAnalysisModelId" = v_model
  AND coalesce (h."Deleted"
    , 0) = 0
  AND h."Name" = 'ExampleFraudScoreLocalEndpoint'
  AND NOT EXISTS (SELECT 1 FROM "ModelGovernanceRecord" g WHERE g."TenantRegistryId" = v_tenant
  AND g."KindId" = 4
  AND g."ModelGuid" = h."Guid");

FOR v_series IN
SELECT 4                    AS source,
       'Response elevation' AS score_name,
       1                    AS kind,
       v_model_guid         AS guid,
       v_model_version      AS version,
       0.030                AS start_psi,
       0.024                AS step
UNION ALL
SELECT 1, i."Name", 2, i."Guid", coalesce(i."Version", 1), 0.020, 0.011
FROM "ExhaustiveSearchInstance" i
WHERE i."EntityAnalysisModelId" = v_model
  AND i."Name" = 'FraudScore'
  AND coalesce(i."Deleted", 0) = 0
UNION ALL
SELECT 3, h."Name", 4, h."Guid", coalesce(h."Version", 1), 0.015, 0.004
FROM "EntityAnalysisModelHttpAdaptation" h
WHERE h."EntityAnalysisModelId" = v_model
  AND h."Name" = 'ExampleFraudScoreLocalEndpoint'
  AND coalesce(h."Deleted", 0) = 0 LOOP
        IF EXISTS (SELECT 1 FROM "ModelDriftObservation" o
                   WHERE o."TenantRegistryId" = v_tenant AND o."EntityAnalysisModelId" = v_model AND o."SourceId" = v_series.source) THEN
            CONTINUE;
END IF;

INSERT INTO "ModelDriftObservation" ("TenantRegistryId", "EntityAnalysisModelId", "SourceId", "ScoreName",
                                     "ObservedDate", "BaselineCount",
                                     "CurrentCount", "Psi", "StatusId", "ModelKindId", "ModelGuid", "ModelVersion",
                                     "FixedBaselineFromDate", "FixedBaselineCount", "FixedPsi",
                                     "FixedStatusId")
SELECT v_tenant,
       v_model,
       v_series.source,
       v_series.score_name,
       v_today - make_interval(days = > (11 - w.n) * 7 + 1),
       4200 + w.n * 35,
       1400 + w.n * 20,
       p.psi,
       CASE WHEN p.psi > 0.25 THEN 3 WHEN p.psi >= 0.1 THEN 2 ELSE 1 END,
       v_series.kind,
       v_series.guid,
       v_series.version,
       v_today - interval '180 days', 4000, p.fixed_psi, CASE WHEN p.fixed_psi > 0.25 THEN 3 WHEN p.fixed_psi >= 0.1 THEN 2 ELSE 1 END
FROM generate_series(0, 11) AS w(n)
    CROSS JOIN LATERAL (SELECT round((v_series.start_psi + v_series.step * w.n):: numeric, 4):: double precision AS psi, round((v_series.start_psi + v_series.step * w.n * 1.3):: numeric, 4):: double precision AS fixed_psi) AS p;
END LOOP;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationModelOversight');
