DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationNotificationsWatcherAndElevationRanges') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e JOIN "EntityAnalysisModel" m ON m."Id" = e."EntityAnalysisModelId" WHERE m."TenantRegistryId" = v_tenant AND coalesce(e."Deleted", 0) = 0 AND (e."Hold" = 1 OR e."Decline" = 1)) THEN
        RETURN;
END IF;

INSERT INTO "EntityAnalysisModelResponseElevationRange" ("Guid", "EntityAnalysisModelId", "Name", "Minimum", "Maximum",
                                                         "Decline", "Hold", "Locked", "Active", "Content", "Redirect",
                                                         "ForeColor", "BackColor", "EnableHttpEndpoint", "HttpEndpoint",
                                                         "HttpEndpointTypeId", "EnableNotification",
                                                         "NotificationTypeId", "NotificationDestination",
                                                         "NotificationSubject", "NotificationBody", "CreatedDate",
                                                         "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted",
                                                         "DeletedDate", "DeletedUser", "Version",
                                                         "HttpEndpointHeaderName", "HttpEndpointCredentialVariable",
                                                         "Description")
SELECT 'bdc8cc7a-5ab3-4271-b1a3-f2490d92a9c1',
       pg_temp.seed_model_id(),
       'Level 4',
       4,
       4,
       0,
       1,
       0,
       1,
       'Held for review',
       'https://www.jube.io',
       '#000000',
       '#ffe08a',
       0,
       NULL,
       0,
       0,
       0,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-23T08:39:50.846504' - timestamp '2026-11-23T09:20:55'),
       'Administrator',
       NULL,
       NULL,
       NULL,
       NULL,
       NULL,
       1,
       NULL,
       NULL,
       'Holds the payment for a person to release or refuse. No demonstration rule reaches this level, so nothing is held until one is raised to it.' WHERE pg_temp.seed_model_id() IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e WHERE e."Guid" = 'bdc8cc7a-5ab3-4271-b1a3-f2490d92a9c1');
PERFORM
pg_temp.seed_approval(v_tenant, 19, r."Id") FROM "EntityAnalysisModelResponseElevationRange" r WHERE r."Guid" = 'bdc8cc7a-5ab3-4271-b1a3-f2490d92a9c1';

INSERT INTO "EntityAnalysisModelResponseElevationRange" ("Guid", "EntityAnalysisModelId", "Name", "Minimum", "Maximum",
                                                         "Decline", "Hold", "Locked", "Active", "Content", "Redirect",
                                                         "ForeColor", "BackColor", "EnableHttpEndpoint", "HttpEndpoint",
                                                         "HttpEndpointTypeId", "EnableNotification",
                                                         "NotificationTypeId", "NotificationDestination",
                                                         "NotificationSubject", "NotificationBody", "CreatedDate",
                                                         "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted",
                                                         "DeletedDate", "DeletedUser", "Version",
                                                         "HttpEndpointHeaderName", "HttpEndpointCredentialVariable",
                                                         "Description")
SELECT '6218534e-e987-48bf-ade3-7be1ca3085d7',
       pg_temp.seed_model_id(),
       'Level 5',
       5,
       10,
       1,
       0,
       0,
       1,
       'Declined',
       'https://www.jube.io',
       '#ffffff',
       '#c62828',
       0,
       NULL,
       0,
       0,
       0,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-23T08:39:50.879792' - timestamp '2026-11-23T09:20:55'),
       'Administrator',
       NULL,
       NULL,
       NULL,
       NULL,
       NULL,
       1,
       NULL,
       NULL,
       'Declines the payment outright. No demonstration rule reaches this level, so nothing is declined until one is raised to it.' WHERE pg_temp.seed_model_id() IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e WHERE e."Guid" = '6218534e-e987-48bf-ade3-7be1ca3085d7');
PERFORM
pg_temp.seed_approval(v_tenant, 19, r."Id") FROM "EntityAnalysisModelResponseElevationRange" r WHERE r."Guid" = '6218534e-e987-48bf-ade3-7be1ca3085d7';
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationNotificationsWatcherAndElevationRanges') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."PreviousLatitude" IS NOT NULL) THEN
        RETURN;
END IF;

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0088',
       2.3522,
       48.8566,
       'AllIPDenyList',
       'Declined for "AllIPDenyList"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:12:44.212868' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL,
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0088' AND e."ActivationRuleSummary" = 'AllIPDenyList' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:12:44.212868' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0088',
       2.3522,
       48.8566,
       'VolumeThresholdByAccountId',
       'Declined for "VolumeThresholdByAccountId"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:12:44.239859' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL,
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0088' AND e."ActivationRuleSummary" = 'VolumeThresholdByAccountId' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:12:44.239859' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0088',
       4.8357,
       45.764,
       'AllIPDenyList',
       'Declined for "AllIPDenyList"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:13:24.363714' - timestamp '2026-11-23T09:20:55'),
       48.8566,
       2.3522,
       v_now + (timestamp '2026-11-23T09:12:44.212' - timestamp '2026-11-23T09:20:55'),
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0088' AND e."ActivationRuleSummary" = 'AllIPDenyList' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:13:24.363714' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0088',
       4.8357,
       45.764,
       'VolumeThresholdByAccountId',
       'Declined for "VolumeThresholdByAccountId"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:13:24.367662' - timestamp '2026-11-23T09:20:55'),
       48.8566,
       2.3522,
       v_now + (timestamp '2026-11-23T09:12:44.212' - timestamp '2026-11-23T09:20:55'),
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0088' AND e."ActivationRuleSummary" = 'VolumeThresholdByAccountId' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:13:24.367662' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0057',
       -0.1278,
       51.5074,
       'AllIPDenyList',
       'Declined for "AllIPDenyList"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:14:04.474667' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL,
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0057' AND e."ActivationRuleSummary" = 'AllIPDenyList' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:14:04.474667' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0057',
       -0.1278,
       51.5074,
       'VolumeThresholdByAccountId',
       'Declined for "VolumeThresholdByAccountId"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:14:04.485151' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL,
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0057' AND e."ActivationRuleSummary" = 'VolumeThresholdByAccountId' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:14:04.485151' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0057',
       13.405,
       52.52,
       'AllIPDenyList',
       'Declined for "AllIPDenyList"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:14:44.635963' - timestamp '2026-11-23T09:20:55'),
       51.5074,
       -0.1278,
       v_now + (timestamp '2026-11-23T09:14:04.474' - timestamp '2026-11-23T09:20:55'),
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0057' AND e."ActivationRuleSummary" = 'AllIPDenyList' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:14:44.635963' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "ActivationWatcher" ("TenantRegistryId", "Key", "KeyValue", "Longitude", "Latitude",
                                 "ActivationRuleSummary", "ResponseElevationContent", "ResponseElevation", "BackColor",
                                 "ForeColor", "CreatedDate", "PreviousLatitude", "PreviousLongitude",
                                 "PreviousCreatedDate", "ResponseElevationName")
SELECT v_tenant,
       'AccountId',
       'ACC-S0057',
       13.405,
       52.52,
       'VolumeThresholdByAccountId',
       'Declined for "VolumeThresholdByAccountId"',
       2,
       '#f5f2cb',
       '#fb0707',
       v_now + (timestamp '2026-11-23T09:14:44.641815' - timestamp '2026-11-23T09:20:55'),
       51.5074,
       -0.1278,
       v_now + (timestamp '2026-11-23T09:14:04.474' - timestamp '2026-11-23T09:20:55'),
       'Level 2' WHERE NOT EXISTS (SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyValue" = 'ACC-S0057' AND e."ActivationRuleSummary" = 'VolumeThresholdByAccountId' AND e."CreatedDate" = v_now + (timestamp '2026-11-23T09:14:44.641815' - timestamp '2026-11-23T09:20:55'));
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationNotificationsWatcherAndElevationRanges') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "UserNotification" e WHERE e."TenantRegistryId" = v_tenant AND e."DedupeKey" IS DISTINCT FROM 'demonstration-case-digest') THEN
        RETURN;
END IF;

    IF
pg_temp.seed_workflow_id() IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationNotificationsWatcherAndElevationRanges', 'The example case workflow of the target model could not be resolved.');
        RETURN;
END IF;

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 14,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-23T08:39:59.12728' - timestamp '2026-11-23T09:20:55'),
       c."CaseKey",
       'Reviewer',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0039') c
                WHERE c.ordinal = 18)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 14
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T08:39:59.12728' - timestamp '2026-11-23T09:20:55'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 38,
       'Reviewer',
       'Administrator',
       v_now + (timestamp '2026-11-23T08:40:07.30126' - timestamp '2026-11-23T09:20:55'),
       c."CaseKey",
       'The reviewer is away this week and the customer has called twice, so the case is taken over to be finished.',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0039') c
                WHERE c.ordinal = 18)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 38
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T08:40:07.30126' - timestamp '2026-11-23T09:20:55'));

UPDATE "Case" c
SET "Locked"     = 1,
    "LockedUser" = 'Administrator',
    "LockedDate" = v_now + (timestamp '2026-11-23T08:40:07.305526' - timestamp '2026-11-23T09:20:55')
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0039') c
                WHERE c.ordinal = 18)
  AND coalesce(c."Locked", 0) = 0;

INSERT INTO "UserNotification" ("Guid", "TenantRegistryId", "RecipientUser", "KindId", "PriorityId", "CaseId",
                                "ArgumentsJson", "ActorUser", "DedupeKey", "CreatedDate", "ReadDate", "ResolvedDate",
                                "DismissedDate")
SELECT '6669848e-cda0-4c46-a373-6254665f5f86',
       v_tenant,
       'Reviewer',
       12,
       3,
       (SELECT c."Id"
        FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
              FROM "Case" c
                       JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                coalesce(w."Deleted", 0) = 0
              WHERE w."Name" = pg_temp.seed_workflow_name()
                AND c."CaseKey" = 'AccountId'
                AND c."CaseKeyValue" = 'ACC-S0039') c
        WHERE c.ordinal = 18),
       jsonb_set(
               '{"user": "Administrator", "caseId": 1806, "reason": "The reviewer is away this week and the customer has called twice, so the case is taken over to be finished."}'::jsonb,
               '{caseId}', to_jsonb((SELECT c."Id"
                                     FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                                           FROM "Case" c
                                                    JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                                             w."EntityAnalysisModelId" =
                                                                             pg_temp.seed_model_id() AND
                                                                             coalesce(w."Deleted", 0) = 0
                                           WHERE w."Name" = pg_temp.seed_workflow_name()
                                             AND c."CaseKey" = 'AccountId'
                                             AND c."CaseKeyValue" = 'ACC-S0039') c
                                     WHERE c.ordinal = 18))),
       'Administrator',
       'takeover:' || (SELECT max(e."Id")
                       FROM "CaseEvent" e
                       WHERE e."CaseId" = (SELECT c."Id"
                                           FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                                                 FROM "Case" c
                                                          JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                                                   w."EntityAnalysisModelId" =
                                                                                   pg_temp.seed_model_id() AND
                                                                                   coalesce(w."Deleted", 0) = 0
                                                 WHERE w."Name" = pg_temp.seed_workflow_name()
                                                   AND c."CaseKey" = 'AccountId'
                                                   AND c."CaseKeyValue" = 'ACC-S0039') c
                                           WHERE c.ordinal = 18)
                         AND e."CaseEventTypeId" = 38),
       v_now + (timestamp '2026-11-23T08:40:07.305526' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL WHERE (SELECT c."Id" FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND coalesce(w."Deleted", 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name() AND c."CaseKey" = 'AccountId' AND c."CaseKeyValue" = 'ACC-S0039') c WHERE c.ordinal = 18) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "UserNotification" e WHERE e."Guid" = '6669848e-cda0-4c46-a373-6254665f5f86');

INSERT INTO "UserNotification" ("Guid", "TenantRegistryId", "RecipientUser", "KindId", "PriorityId", "CaseId",
                                "ArgumentsJson", "ActorUser", "DedupeKey", "CreatedDate", "ReadDate", "ResolvedDate",
                                "DismissedDate")
SELECT 'e4bf4ae1-3d89-4421-afc1-5fd5d1a04174',
       v_tenant,
       'Administrator',
       5,
       2,
       NULL,
       '{"count": 1}'::jsonb, NULL,
       'entity-risk-review:' || v_tenant || ':' ||
       to_char(v_now + (timestamp '2026-11-23T08:42:26.54418' - timestamp '2026-11-23T09:20:55'), 'YYYYMMDD'),
       v_now + (timestamp '2026-11-23T08:42:26.54418' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL WHERE NOT EXISTS (SELECT 1 FROM "UserNotification" e WHERE e."Guid" = 'e4bf4ae1-3d89-4421-afc1-5fd5d1a04174');

INSERT INTO "UserNotification" ("Guid", "TenantRegistryId", "RecipientUser", "KindId", "PriorityId", "CaseId",
                                "ArgumentsJson", "ActorUser", "DedupeKey", "CreatedDate", "ReadDate", "ResolvedDate",
                                "DismissedDate")
SELECT 'e8d3ca4e-7d0d-467e-9b55-56a9bdb1113b',
       v_tenant,
       'Reviewer',
       5,
       2,
       NULL,
       '{"count": 1}'::jsonb, NULL,
       'entity-risk-review:' || v_tenant || ':' ||
       to_char(v_now + (timestamp '2026-11-23T08:42:26.54418' - timestamp '2026-11-23T09:20:55'), 'YYYYMMDD'),
       v_now + (timestamp '2026-11-23T08:42:26.54418' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL WHERE NOT EXISTS (SELECT 1 FROM "UserNotification" e WHERE e."Guid" = 'e8d3ca4e-7d0d-467e-9b55-56a9bdb1113b');

INSERT INTO "UserNotification" ("Guid", "TenantRegistryId", "RecipientUser", "KindId", "PriorityId", "CaseId",
                                "ArgumentsJson", "ActorUser", "DedupeKey", "CreatedDate", "ReadDate", "ResolvedDate",
                                "DismissedDate")
SELECT '1d1aafd0-23f5-4ca1-9988-deae308ea548',
       v_tenant,
       'Supervisor',
       5,
       2,
       NULL,
       '{"count": 1}'::jsonb, NULL,
       'entity-risk-review:' || v_tenant || ':' ||
       to_char(v_now + (timestamp '2026-11-23T08:42:26.54418' - timestamp '2026-11-23T09:20:55'), 'YYYYMMDD'),
       v_now + (timestamp '2026-11-23T08:42:26.54418' - timestamp '2026-11-23T09:20:55'),
       NULL,
       NULL,
       NULL WHERE NOT EXISTS (SELECT 1 FROM "UserNotification" e WHERE e."Guid" = '1d1aafd0-23f5-4ca1-9988-deae308ea548');
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationNotificationsWatcherAndElevationRanges');
