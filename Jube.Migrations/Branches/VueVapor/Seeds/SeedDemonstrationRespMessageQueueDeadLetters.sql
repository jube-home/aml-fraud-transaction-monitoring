DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_model_guid
uuid;
    v_start
timestamp := date_trunc('minute', now() at time zone 'utc') - interval '1 day';
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationRespMessageQueueDeadLetters') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "RespMessageQueueDeadLetter" d WHERE d."Error" LIKE 'Demonstration:%') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();
SELECT m."Guid"
INTO v_model_guid
FROM "EntityAnalysisModel" m
WHERE m."Id" = v_model;

INSERT INTO "RespMessageQueueDeadLetter" ("DeadLetterGuid", "TenantRegistryId", "EntityAnalysisModelGuid",
                                          "EntityAnalysisModelId", "QueueId", "ReasonId",
                                          "EntityAnalysisModelInstanceEntryGuid", "SqlState", "Error", "Body",
                                          "CreatedDate")
SELECT gen_random_uuid(),
       v_tenant,
       v_model_guid,
       v_model,
       1,
       s.reason,
       s.entry,
       s.sql_state,
       s.error,
       decode('c0', 'hex'),
       v_start + s.at * interval '1 minute'
FROM (VALUES
    (0, 2, gen_random_uuid(), '22021', 'Demonstration: invalid byte sequence for encoding "UTF8": 0x00'), (45, 1, gen_random_uuid(), '23514', 'Demonstration: new row for relation "Archive" violates a check constraint'), (180, 3, NULL ::uuid, NULL, 'Demonstration: the message could not be read')
    ) AS s(at, reason, entry, sql_state, error);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRespMessageQueueDeadLetters');
