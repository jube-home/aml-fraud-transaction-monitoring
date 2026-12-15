DO
$seed$
DECLARE
v_tenant integer;
    v_model
integer;
    v_start
timestamp := date_trunc('minute', now() at time zone 'utc') - interval '1 day';
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationRespMessageQueuePerformanceCounters') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "RespMessageQueuePerformanceCounter" c WHERE c."Instance" = 'demonstration') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_model
:= pg_temp.seed_model_id();

INSERT INTO "RespMessageQueuePerformanceCounter" ("TenantRegistryId", "EntityAnalysisModelId", "QueueId", "Depth",
                                                  "Enqueued",
                                                  "Processed", "Requeued", "DeadLettered", "Instance", "CreatedDate")
SELECT v_tenant,
       CASE WHEN s.queue = 7 THEN NULL ELSE v_model END,
       s.queue,
       s.depth,
       s.enqueued,
       s.processed,
       s.requeued,
       s.dead,
       'demonstration',
       v_start + s.at * interval '1 minute'
FROM (VALUES
    (0, 1, 0, 600, 600, 0, 0), (1, 1, 4200, 660, 0, 3, 0), (2, 1, 11800, 720, 0, 5, 0), (3, 1, 5100, 640, 7340, 0, 3), (4, 1, 0, 610, 5710, 0, 0), (4, 2, 0, 14, 14, 0, 0), (45, 5, 2, 9, 7, 4, 0), (180, 7, 0, 5, 5, 0, 0)
    ) AS s(at, queue, depth, enqueued, processed, requeued, dead);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRespMessageQueuePerformanceCounters');
