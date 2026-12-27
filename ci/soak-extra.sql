-- What the soak's drops and connections judges need beyond ci/soak-collect.sql. Used by ci/soak.sh, read only.
-- psql variables: since, upto (UTC timestamps), model_guid. Every row has four tab separated columns, the first names the section:
--   pool    bucket (YYYY-MM-DDTHH:MI), metric, value            the pool's own gauges (maximum in the minute), and any Kestrel instrument captured
--   seen    status, observations                                 http.server.request.duration observations for the invoke route, by status code
--   figure  name, value                                          counted, processed, archived, archive_wal_pending_end
--   queue   name, dropped                                        every queue or capture queue that dropped anything
--   id      TxnId                                                one per archived request of the model, from the payload
-- ci/soak_record.py turns them into extra.tsv, ledger.json and archived_ids.txt.

\set ON_ERROR_STOP on

SELECT 'pool', to_char(date_bin('1 minute',"OccurredDate",timestamp '2000-01-01'),'YYYY-MM-DD"T"HH24:MI'),
       regexp_replace("MetricName", '^jube\.postgres\.client\.', ''), round(max("Max")::numeric,2)::text
FROM "OpenTelemetryMetric"
WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
  AND ("MetricName" IN ('jube.postgres.client.busy_connections','jube.postgres.client.idle_connections') OR "MetricName" LIKE 'kestrel.%')
GROUP BY 2, 3;

SELECT 'seen', coalesce(substring("Tags" FROM 'http\.response\.status_code=([^,]*)'),'none'), coalesce(sum("Count"),0)::text, ''
FROM "OpenTelemetryMetric"
WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
  AND "MetricName" = 'http.server.request.duration' AND "Tags" ~* 'http\.route=[^,]*/Invoke/EntityAnalysisModel'
GROUP BY 2;

SELECT 'figure', 'counted', coalesce(sum("Model"),0)::text, ''
FROM "HttpProcessingCounter"
WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration';

SELECT 'figure', 'processed', coalesce(sum("ModelInvoke"),0)::text, ''
FROM "EntityAnalysisModelProcessingCounter"
WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
  AND "EntityAnalysisModelGuid"::text = :'model_guid';

SELECT 'figure', 'archived', count(*)::text, ''
FROM "Archive" a
WHERE a."CreatedDate" >= :'since'::timestamp AND a."CreatedDate" < :'upto'::timestamp
  AND a."EntityAnalysisModelId" = (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."Guid"::text = :'model_guid');

SELECT 'figure', 'archive_wal_pending_end',
       coalesce((SELECT "ArchiveWalPendingCount" FROM "EntityAnalysisModelProcessingCounter"
                 WHERE "EntityAnalysisModelGuid"::text = :'model_guid' AND "Instance" <> 'demonstration'
                   AND "CreatedDate" >= :'since'::timestamp
                 ORDER BY "CreatedDate" DESC LIMIT 1),0)::text, '';

SELECT 'queue', 'queue ' || "Queue", sum("Dropped")::text, ''
FROM "BackgroundQueuePerformanceCounter"
WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
GROUP BY 2 HAVING sum("Dropped") > 0;

SELECT 'queue', 'capture ' || "QueueId"::text, sum("DroppedCount")::text, ''
FROM "CaptureQueueHealth"
WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
GROUP BY 2 HAVING sum("DroppedCount") > 0;

SELECT 'id', a."Json" -> 'payload' ->> 'TxnId', '', ''
FROM "Archive" a
WHERE a."CreatedDate" >= :'since'::timestamp AND a."CreatedDate" < :'upto'::timestamp
  AND a."EntityAnalysisModelId" = (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."Guid"::text = :'model_guid');
