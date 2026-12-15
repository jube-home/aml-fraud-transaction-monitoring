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
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_today
timestamp := date_trunc('day', now() at time zone 'utc');
    v_hold_rule
integer;
    v_decline_rule
integer;
    v_hold_range
text;
    v_decline_range
text;
    v_holds
integer[] := ARRAY[12, 9, 14, 10, 7, 11];
    v_declines
integer[] := ARRAY[3, 1, 4, 2, 2, 3];
    v_range_id
integer;
    v_level
record;
    v_added
boolean := false;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationWhatTheModelDidAndRuleScores') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();
    v_model_guid
:= pg_temp.seed_model_guid();

SELECT coalesce(m."Version", 1)
INTO v_model_version
FROM "EntityAnalysisModel" m
WHERE m."Id" = v_model;

BEGIN
FOR v_level IN
SELECT *
FROM (VALUES (1, 'Level 1', 'Monitor', '#1b5e20', '#e8f5e9',
              'Names the lowest response elevation: one rule of low weight matched. Nothing is held or declined, and the caller may show the name.'),
             (2, 'Level 2', 'Watch', '#5d4037', '#fff3cd',
              'Names a response elevation of two: the rules that matched together weigh more than a single low weight rule. Nothing is held or declined.'),
             (3, 'Level 3', 'Review', '#000000', '#ffd8a8',
              'Names a response elevation of three: the transaction is worth a person looking at, though nothing is held or declined until it reaches the hold range.')) AS l(level, name, content, fore, back, description) LOOP
            v_range_id := NULL;

INSERT INTO "EntityAnalysisModelResponseElevationRange" ("Guid", "EntityAnalysisModelId", "Name", "Minimum", "Maximum",
                                                         "Decline", "Hold", "Locked", "Active", "Content", "Redirect",
                                                         "ForeColor", "BackColor", "EnableHttpEndpoint", "HttpEndpoint",
                                                         "HttpEndpointTypeId", "EnableNotification",
                                                         "NotificationTypeId", "NotificationDestination",
                                                         "NotificationSubject", "NotificationBody", "CreatedDate",
                                                         "CreatedUser", "Deleted", "Version", "Description")
SELECT pg_temp.seed_model_key('EntityAnalysisModelResponseElevationRange', v_level.name),
       v_model,
       v_level.name,
       v_level.level,
       v_level.level,
       0,
       0,
       0,
       1,
       v_level.content,
       'https://www.jube.io',
       v_level.fore,
       v_level.back,
       0,
       NULL,
       0,
       0,
       0,
       NULL,
       NULL,
       NULL,
       v_now,
       'Administrator',
       0,
       1,
       v_level.description WHERE NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e WHERE e."Guid" = pg_temp.seed_model_key('EntityAnalysisModelResponseElevationRange', v_level.name))
              AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e
                              WHERE e."EntityAnalysisModelId" = v_model AND coalesce(e."Deleted", 0) = 0 AND e."Minimum" <= v_level.level AND e."Maximum" >= v_level.level)
            RETURNING "Id"
INTO v_range_id;

IF
v_range_id IS NOT NULL THEN
                PERFORM pg_temp.seed_approval(v_tenant, 19, v_range_id);
                v_added
:= true;
END IF;
END LOOP;
END;

    IF
v_added THEN
        INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId", "CreatedUser", "EntityAnalysisModelId")
        VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
END IF;

SELECT r."Id"
INTO v_hold_rule
FROM "EntityAnalysisModelActivationRule" r
WHERE r."EntityAnalysisModelId" = v_model
  AND r."Name" = 'HoldDemonstrationPayments'
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LIMIT 1;

SELECT r."Id"
INTO v_decline_rule
FROM "EntityAnalysisModelActivationRule" r
WHERE r."EntityAnalysisModelId" = v_model
  AND r."Name" = 'DeclineDemonstrationPayments'
  AND coalesce(r."Deleted", 0) = 0
ORDER BY r."Id" LIMIT 1;

SELECT e."Name"
INTO v_hold_range
FROM "EntityAnalysisModelResponseElevationRange" e
WHERE e."EntityAnalysisModelId" = v_model
  AND e."Hold" = 1
  AND e."Active" = 1
  AND e."Minimum" <= 4
  AND e."Maximum" >= 4
  AND coalesce(e."Deleted", 0) = 0
ORDER BY e."Id" LIMIT 1;

SELECT e."Name"
INTO v_decline_range
FROM "EntityAnalysisModelResponseElevationRange" e
WHERE e."EntityAnalysisModelId" = v_model
  AND e."Decline" = 1
  AND e."Active" = 1
  AND e."Minimum" <= 7
  AND e."Maximum" >= 7
  AND coalesce(e."Deleted", 0) = 0
ORDER BY e."Id" LIMIT 1;

IF
v_hold_rule IS NOT NULL AND v_decline_rule IS NOT NULL AND v_hold_range IS NOT NULL AND v_decline_range IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM "Archive" a WHERE a."EntityAnalysisModelId" = v_model AND a."EntryKeyValue" LIKE 'WMD-%') THEN
        CREATE
TEMP TABLE wmd_txn ON COMMIT DROP
AS
SELECT m.i * 100 + k.k           AS n,
       m.i                       AS month_ix,
       k.k                       AS k,
       (k.k <= v_holds[m.i + 1]) AS is_hold,
       v_today - make_interval(days = > m.i * 30 + 1 + (k.k * 3) % 26) + make_interval(hours = > 9 + k.k % 8) AS at,
               'ACC-' || (200 + (k.k * 11 + m.i * 5) % 60) AS account,
               round((250 + ((k.k * 137 + m.i * 29) % 1900))::numeric, 2)::double precision AS amount,
               md5('jube-seed:Archive:WMD-' || (m.i * 100 + k.k))::uuid AS guid
FROM generate_series(0, 5) AS m(i)
    CROSS JOIN LATERAL generate_series(1, v_holds[m.i + 1] + v_declines[m.i + 1]) AS k(k);

INSERT INTO "Archive" ("Json", "EntityAnalysisModelInstanceEntryGuid", "EntryKeyValue", "ResponseElevation",
                       "EntityAnalysisModelActivationRuleId",
                       "EntityAnalysisModelId", "ActivationRuleCount", "CreatedDate", "ReferenceDate", "Version",
                       "ResponseElevationOutcomeId")
SELECT jsonb_build_object(
               'payload',
               jsonb_build_object('TxnId', 'WMD-' || t.n, 'TxnDateTime', to_char(t.at, 'YYYY-MM-DD"T"HH24:MI:SS'),
                                  'AccountId', t.account,
                                  'CurrencyAmount', t.amount, 'AmountEUR', t.amount, 'Currency', 'EUR',
                                  'BillingCountry', 'GB',
                                  'ChannelId', CASE WHEN t.is_hold THEN 'HoldMock' ELSE 'DeclineMock' END,
                                  'ResponseCode', '0'),
               'tag', '[]'::jsonb,
               'activation', jsonb_build_object(
                       CASE WHEN t.is_hold THEN 'HoldDemonstrationPayments' ELSE 'DeclineDemonstrationPayments' END,
                       jsonb_build_object('visible', true, 'forced', false)),
               'responseElevationOutcomeId', CASE WHEN t.is_hold THEN 1 ELSE 2 END,
               'shadowActivation', '{}'::jsonb, 'abstraction', '{}'::jsonb, 'ttlCounter', '{}'::jsonb,
               'responseElevation', jsonb_build_object('value', CASE WHEN t.is_hold THEN 4 ELSE 7 END, 'name',
                                                       CASE WHEN t.is_hold THEN v_hold_range ELSE v_decline_range END,
                                                       'createdDate', to_char(t.at, 'YYYY-MM-DD"T"HH24:MI:SS"Z"')),
               'prevailingEntityAnalysisModelActivationRuleName',
               CASE WHEN t.is_hold THEN 'HoldDemonstrationPayments' ELSE 'DeclineDemonstrationPayments' END,
               'entityAnalysisModelActivationRuleCount', 1, 'entityAnalysisModelGuid', v_model_guid::text,
               'entityAnalysisModelName', pg_temp.seed_model_name(),
               'entityAnalysisModelInstanceEntryGuid', t.guid::text, 'createdDate',
               to_char(t.at, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
               'referenceDate', to_char(t.at, 'YYYY-MM-DD"T"HH24:MI:SS"Z"')),
       t.guid,
       'WMD-' || t.n,
       CASE WHEN t.is_hold THEN 4 ELSE 7 END,
       CASE WHEN t.is_hold THEN v_hold_rule ELSE v_decline_rule END,
       v_model,
       1,
       t.at,
       t.at,
       1,
       CASE WHEN t.is_hold THEN 1 ELSE 2 END
FROM wmd_txn t;

INSERT INTO "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueFloat",
                          "EntityAnalysisModelInstanceEntryGuid", "Version")
SELECT 1, c."Key", c."Text", c."Number", t.guid, 1
FROM wmd_txn t
         CROSS JOIN LATERAL (VALUES ('AccountId', t.account, NULL::double precision),
                                    ('ChannelId', CASE WHEN t.is_hold THEN 'HoldMock' ELSE 'DeclineMock' END, NULL),
                                    ('AmountEUR', NULL, t.amount)) AS c("Key", "Text", "Number");
END IF;

INSERT INTO "ModelDriftObservation" ("TenantRegistryId", "EntityAnalysisModelId", "SourceId", "ScoreName",
                                     "ObservedDate", "BaselineCount",
                                     "CurrentCount", "Psi", "StatusId", "ModelKindId", "ModelGuid", "ModelVersion",
                                     "FixedBaselineFromDate", "FixedBaselineCount", "FixedPsi",
                                     "FixedStatusId")
SELECT v_tenant,
       v_model,
       5,
       s.name,
       v_today - make_interval(days = > (11 - w.n) * 7 + 1),
       4200 + w.n * 35,
       1400 + w.n * 20,
       p.psi,
       CASE WHEN p.psi > 0.25 THEN 3 WHEN p.psi >= 0.1 THEN 2 ELSE 1 END,
       1,
       v_model_guid,
       v_model_version,
       v_today - interval '180 days', 4000, p.fixed_psi, CASE WHEN p.fixed_psi > 0.25 THEN 3 WHEN p.fixed_psi >= 0.1 THEN 2 ELSE 1 END
FROM (VALUES ('StructuringBroad', 0.021, 0.006), ('StructuringTuned', 0.018, 0.004), ('RapidVelocity', 0.030, 0.014), ('MuleRingFanOut', 0.012, 0.002), ('ImpossibleTravel', 0.020, 0.021)) AS s(name, start_psi, step)
    JOIN "EntityAnalysisModelActivationRule" r
ON r."EntityAnalysisModelId" = v_model AND r."Name" = s.name AND coalesce (r."Deleted", 0) = 0
    CROSS JOIN generate_series(0, 11) AS w(n)
    CROSS JOIN LATERAL (SELECT round((s.start_psi + s.step * w.n):: numeric, 4):: double precision AS psi,
    round((s.start_psi + s.step * w.n * 1.3):: numeric, 4):: double precision AS fixed_psi) AS p
WHERE NOT EXISTS (SELECT 1 FROM "ModelDriftObservation" o
    WHERE o."TenantRegistryId" = v_tenant
  AND o."EntityAnalysisModelId" = v_model
  AND o."SourceId" = 5
  AND o."ScoreName" = s.name);

INSERT INTO "ArchiveTag" ("EntityAnalysisModelInstanceEntryGuid", "Name", "Version", "CreatedDate", "CreatedUser",
                          "Deleted")
SELECT a."EntityAnalysisModelInstanceEntryGuid", 'MoneyMule', 1, a."ReferenceDate" + interval '2 days', 'Supervisor', 0
FROM "Archive" a
WHERE a."EntityAnalysisModelId" = v_model
  AND a."EntryKeyValue" LIKE 'EXE-%'
  AND a."Json" -
    > 'activation' ? 'MuleRingFanOut'
  AND ('x' || substr(md5(a."EntityAnalysisModelInstanceEntryGuid"::text)
    , 1
    , 6)):: bit (24):: int % 5 = 0
  AND NOT EXISTS (SELECT 1 FROM "ArchiveTag" t
    WHERE t."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
  AND t."Name" = 'MoneyMule');

INSERT INTO "ArchiveTag" ("EntityAnalysisModelInstanceEntryGuid", "Name", "Version", "CreatedDate", "CreatedUser",
                          "Deleted")
SELECT a."EntityAnalysisModelInstanceEntryGuid",
       'CustomerVerified',
       1,
       a."ReferenceDate" + interval '1 day', 'Reviewer', 0
FROM "Archive" a
WHERE a."EntityAnalysisModelId" = v_model
  AND a."EntryKeyValue" LIKE 'EXE-%'
  AND a."Json" -
    > 'activation' <> '{}'::jsonb
  AND ('x' || substr(md5(a."EntityAnalysisModelInstanceEntryGuid"::text)
    , 7
    , 6)):: bit (24):: int % 6 = 0
  AND NOT EXISTS (SELECT 1 FROM "ArchiveTag" t
    WHERE t."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
  AND t."Name" IN ('CustomerVerified'
    , 'ConfirmedFraud'));

CREATE
TEMP TABLE wmd_score ON COMMIT DROP
AS
SELECT a."Id" AS id,
       round((CASE
                  WHEN f.fraud THEN 0.70 + 0.29 * h.roll
                  WHEN f.cleared THEN 0.30 + 0.56 * h.roll
                  WHEN a."Json" - > 'activation' <> '{}'::jsonb THEN 0.20 + 0.66 * h.roll
                  ELSE 0.04 + 0.58 * h.roll * h.roll END):: numeric, 4) ::double precision AS score,
           h.jitter
FROM "Archive" a
    CROSS JOIN LATERAL (SELECT (('x' || substr(md5(a."EntityAnalysisModelInstanceEntryGuid"::text), 13, 6)):: bit (24):: int % 1000) / 1000.0 AS roll, (('x' || substr(md5(a."EntityAnalysisModelInstanceEntryGuid"::text), 19, 6)):: bit (24):: int % 200) / 1000.0 - 0.1 AS jitter, ('x' || substr(md5(a."EntityAnalysisModelInstanceEntryGuid"::text), 25, 6)):: bit (24):: int % 3 AS pick) AS h
    CROSS JOIN LATERAL (SELECT EXISTS (SELECT 1 FROM "ArchiveTag" t WHERE t."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
    AND coalesce (t."Deleted", 0) = 0 AND t."Name" IN ('ConfirmedFraud', 'MoneyMule')) AS fraud, EXISTS (SELECT 1 FROM "ArchiveTag" t WHERE t."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
    AND coalesce (t."Deleted", 0) = 0 AND t."Name" IN ('FalsePositive', 'CustomerVerified')) AS cleared) AS f
WHERE a."EntityAnalysisModelId" = v_model
  AND a."EntryKeyValue" LIKE 'EXE-%'
  AND NOT (a."Json" ? 'exhaustiveAdaptation')
  AND (f.fraud
   OR f.cleared
   OR a."Json" -
    > 'activation' <> '{}'::jsonb
   OR h.pick = 0);

UPDATE "Archive" a
SET "Json" = a."Json" || jsonb_build_object(
        'exhaustiveAdaptation', jsonb_build_object('FraudScore', s.score),
        'httpAdaptation', jsonb_build_object('ExampleFraudScoreLocalEndpoint',
                                             jsonb_build_object('value',
                                                                round(least(0.99, greatest(0.01, s.score * 0.8 + s.jitter))::numeric, 4))),
        'thresholdBreach', jsonb_build_object('FraudScore', s.score >= 0.8,
                                              'ExampleFraudScoreLocalEndpoint',
                                              least(0.99, greatest(0.01, s.score * 0.8 + s.jitter)) >=
                                              0.5)) FROM wmd_score s
WHERE a."Id" = s.id;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationWhatTheModelDidAndRuleScores');
