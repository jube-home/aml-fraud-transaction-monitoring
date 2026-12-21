-- Copied from the jube-performance-watch skill (scripts/collect.sql); keep the two in step. Used by ci/soak.sh.
-- jube-performance-watch: one read-only pass over the platform's counter and metric tables.
-- psql variables: since, upto (UTC timestamps, bucket boundaries), bucket (interval, e.g. '5 minutes').
-- Every statement returns the same eight columns:
--   bucket, source, instance, subject, metric, kind, value, n
-- kind: rate (load, context only) | latency (average, higher is worse) | peak (maximum, noisy) |
--       level (gauge; growth is a leak or saturation) | bad (should be zero; only written when above zero)
-- n: for latency and peak the number of operations behind the value, otherwise the number of stored samples.
-- Seeded demonstration rows carry Instance 'demonstration' and are left out.

\set ON_ERROR_STOP on

-- HttpProcessingCounter: per interval counts, one row per node per minute.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'HttpProcessingCounter', a.i, '', m.metric, m.kind, round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, count(*) n,
             avg("All") v_all, avg("Model") v_model, avg("AsynchronousModel") v_async, avg("Callback") v_callback,
             avg("Sanction") v_sanction, avg("Tag") v_tag, avg("Exhaustive") v_exhaustive,
             sum("Error") v_error, sum("CallbackTimeout") v_cbto,
             100.0*sum("Error")/nullif(sum("All"),0) v_errpct
      FROM "HttpProcessingCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2) a
CROSS JOIN LATERAL (VALUES
  ('all_per_min','rate',a.v_all::float8), ('model_per_min','rate',a.v_model::float8),
  ('async_model_per_min','rate',a.v_async::float8), ('callback_per_min','rate',a.v_callback::float8),
  ('sanction_per_min','rate',a.v_sanction::float8), ('tag_per_min','rate',a.v_tag::float8),
  ('exhaustive_per_min','rate',a.v_exhaustive::float8),
  ('errors','bad',a.v_error::float8), ('callback_timeouts','bad',a.v_cbto::float8),
  ('error_percent','level',a.v_errpct::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- EntityAnalysisModelProcessingCounter: per interval, one row per model per node per minute.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'EntityAnalysisModelProcessingCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4),
       CASE WHEN m.kind IN ('latency','peak') THEN a.invokes ELSE a.n END
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "EntityAnalysisModelGuid"::text s, count(*) n,
             coalesce(sum("ModelInvoke"),0) invokes, avg("ModelInvoke") v_invoke, avg("GatewayMatch") v_gateway,
             avg("ResponseElevation") v_elev, avg("ImplicitAsyncInvoke") v_ia,
             sum("ModelTotalResponseTime")::float8/nullif(sum("ModelInvoke"),0) v_avg_us,
             max("MaxResponseTimeMicroseconds") v_max_us,
             sum("ImplicitAsyncTimeout") v_iato, sum("ImplicitAsyncFaultedAfterTimeout") v_iafault,
             sum("ResponseElevationLimit") v_freqlimit, sum("ResponseElevationValueLimit") v_valuelimit,
             max("ArchiveWalPendingCount") v_wal
      FROM "EntityAnalysisModelProcessingCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES
  ('invoke_per_min','rate',a.v_invoke::float8), ('gateway_match_per_min','rate',a.v_gateway::float8),
  ('response_elevation_per_min','rate',a.v_elev::float8), ('implicit_async_per_min','rate',a.v_ia::float8),
  ('avg_response_us','latency',a.v_avg_us::float8), ('max_response_us','peak',a.v_max_us::float8),
  ('implicit_async_timeouts','bad',a.v_iato::float8), ('implicit_async_faults_after_timeout','bad',a.v_iafault::float8),
  ('elevation_frequency_limit_hits','rate',a.v_freqlimit::float8), ('elevation_value_limit_hits','rate',a.v_valuelimit::float8),
  ('archive_wal_pending','level',a.v_wal::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- EntityAnalysisModelStagePerformanceCounter: per interval, written only for stages that ran. subject = model:StageId.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'EntityAnalysisModelStagePerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.invokes
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i,
             "EntityAnalysisModelGuid"::text||':'||"StageId" s, sum("InvokeCount") invokes,
             sum("TotalMicroseconds")::float8/nullif(sum("InvokeCount"),0) v_avg, max("MaxMicroseconds") v_max
      FROM "EntityAnalysisModelStagePerformanceCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('avg_us','latency',a.v_avg::float8), ('max_us','peak',a.v_max::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL;

-- EntityAnalysisModelResponseTimePipelineCounter: time and allocation per pipeline step. subject = model:SequenceNumber:StageId.
-- Allocation is a difference of per-thread counters, so a step that awaits and resumes on another thread records
-- nonsense (hundreds of megabytes, floor of zero). It is kept only for buckets where no single value exceeded 64 MB.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'EntityAnalysisModelResponseTimePipelineCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.invokes
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i,
             "EntityAnalysisModelGuid"::text||':'||"SequenceNumber"||':'||"StageId" s, sum("InvokeCount") invokes,
             sum("TotalMicroseconds")::float8/nullif(sum("InvokeCount"),0) v_avg,
             CASE WHEN max("MaxAllocatedBytes") < 67108864 THEN sum("TotalAllocatedBytes")::float8/nullif(sum("InvokeCount"),0) END v_alloc
      FROM "EntityAnalysisModelResponseTimePipelineCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('avg_us','latency',a.v_avg::float8), ('avg_allocated_bytes','latency',a.v_alloc::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL;

-- EntityAnalysisModelTaskPerformanceCounter: cache task cost. subject = model:DirectionId:TaskTypeId (1 read, 2 write).
-- Its allocation columns are not collected: every task awaits, so they are per-thread counter differences across threads.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'EntityAnalysisModelTaskPerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.invokes
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i,
             "EntityAnalysisModelGuid"::text||':'||"DirectionId"||':'||"TaskTypeId" s, sum("InvokeCount") invokes,
             sum("TotalMicroseconds")::float8/nullif(sum("InvokeCount"),0) v_avg, max("MaxMicroseconds") v_max
      FROM "EntityAnalysisModelTaskPerformanceCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('avg_us','latency',a.v_avg::float8), ('max_us','peak',a.v_max::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL;

-- ArchiverStagePerformanceCounter: subject = model:StageId.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'ArchiverStagePerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.invokes
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i,
             "EntityAnalysisModelGuid"::text||':'||"StageId" s, sum("InvokeCount") invokes,
             sum("TotalMicroseconds")::float8/nullif(sum("InvokeCount"),0) v_avg, max("MaxMicroseconds") v_max
      FROM "ArchiverStagePerformanceCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('avg_us','latency',a.v_avg::float8), ('max_us','peak',a.v_max::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL;

-- CaseCreationStagePerformanceCounter: subject = StageId.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'CaseCreationStagePerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.invokes
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "StageId"::text s,
             sum("InvokeCount") invokes,
             sum("TotalMicroseconds")::float8/nullif(sum("InvokeCount"),0) v_avg, max("MaxMicroseconds") v_max
      FROM "CaseCreationStagePerformanceCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('avg_us','latency',a.v_avg::float8), ('max_us','peak',a.v_max::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL;

-- EntityAnalysisAsynchronousQueueBalance: queue depths at sample time, one row per node per minute.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'EntityAnalysisAsynchronousQueueBalance', a.i, '', m.metric, 'level', round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, count(*) n,
             max("AsynchronousInvoke") q1, max("AsynchronousCallback") q2, max("CaseCreation") q3, max("Tagging") q4,
             max("Notification") q5, max("Webhook") q6, max("Process") q7, max("AsynchronousImplicitAsyncOverdue") q8
      FROM "EntityAnalysisAsynchronousQueueBalance"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2) a
CROSS JOIN LATERAL (VALUES ('async_invoke_depth',a.q1::float8), ('callback_depth',a.q2::float8), ('case_creation_depth',a.q3::float8),
  ('tagging_depth',a.q4::float8), ('notification_depth',a.q5::float8), ('webhook_depth',a.q6::float8),
  ('process_depth',a.q7::float8), ('implicit_async_overdue',a.q8::float8)) m(metric,value)
WHERE m.value IS NOT NULL;

-- EntityAnalysisModelAsynchronousQueueBalance: per model queue depths at sample time.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'EntityAnalysisModelAsynchronousQueueBalance', a.i, a.s, m.metric, 'level', round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "EntityAnalysisModelGuid"::text s, count(*) n,
             max("Archive") q1, max("ActivationWatcher") q2, max("ImplicitAsyncOverdue") q3
      FROM "EntityAnalysisModelAsynchronousQueueBalance"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('archive_depth',a.q1::float8), ('activation_watcher_depth',a.q2::float8),
                           ('implicit_async_overdue',a.q3::float8)) m(metric,value)
WHERE m.value IS NOT NULL;

-- DotNetRuntimeMetric: gauges plus counters that are cumulative since the process started (differenced here).
WITH s AS (
  SELECT "Instance" i, "CreatedDate" t,
         extract(epoch FROM "CreatedDate" - lag("CreatedDate") OVER w) dt,
         "Gen0CollectionCount" - lag("Gen0CollectionCount") OVER w d0,
         "Gen1CollectionCount" - lag("Gen1CollectionCount") OVER w d1,
         "Gen2CollectionCount" - lag("Gen2CollectionCount") OVER w d2,
         "TotalAllocatedBytes" - lag("TotalAllocatedBytes") OVER w dalloc,
         "CpuTimeMicroseconds" - lag("CpuTimeMicroseconds") OVER w dcpu,
         "GcPauseTimeMicroseconds" - lag("GcPauseTimeMicroseconds") OVER w dpause,
         "LockContentionCount" - lag("LockContentionCount") OVER w dlock,
         "ContainerCpuThrottledMicroseconds" - lag("ContainerCpuThrottledMicroseconds") OVER w dthrottle,
         "HeapSizeBytes" heap, "FragmentedBytes" frag, "WorkingSetBytes" ws, "PrivateMemoryBytes" priv,
         "RuntimeCommittedMemoryBytes" committed, "ContainerMemoryUsageBytes" cmem, "ContainerMemoryLimitBytes" climit,
         "MemoryLoadBytes" mload, "HighMemoryLoadThresholdBytes" mhigh,
         "ThreadCount" threads, "ThreadPoolQueueLength" tpq, "ThreadPoolWorkerThreadsBusy" tpbusy
  FROM "DotNetRuntimeMetric"
  WHERE "CreatedDate" >= :'since'::timestamp - interval '10 minutes' AND "CreatedDate" < :'upto'::timestamp
    AND "Instance" <> 'demonstration'
  WINDOW w AS (PARTITION BY "Instance" ORDER BY "CreatedDate")
), a AS (
  SELECT date_bin(:'bucket'::interval,t,timestamp '2000-01-01') b, i, count(*) n,
         count(*) FILTER (WHERE dcpu < 0 OR dalloc < 0) restarts,
         nullif(sum(dt) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0),0) secs,
         sum(d0) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) s0,
         sum(d1) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) s1,
         sum(d2) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) s2,
         sum(dalloc) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) salloc,
         sum(dcpu) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) scpu,
         sum(dpause) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) spause,
         sum(dlock) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) slock,
         sum(dthrottle) FILTER (WHERE dt > 0 AND dt <= 900 AND dcpu >= 0 AND dalloc >= 0) sthrottle,
         avg(heap) heap, avg(frag) frag, avg(ws) ws, avg(priv) priv, avg(committed) committed, avg(cmem) cmem,
         max(100.0*cmem/nullif(climit,0)) cmempct, max(100.0*mload/nullif(mhigh,0)) mloadpct,
         max(threads) threads, max(tpq) tpq, max(tpbusy) tpbusy
  FROM s WHERE t >= :'since'::timestamp GROUP BY 1,2)
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'DotNetRuntimeMetric', a.i, '', m.metric, m.kind, round(m.value::numeric,4), a.n
FROM a CROSS JOIN LATERAL (VALUES
  ('process_restarts','bad',a.restarts::float8),
  ('heap_bytes','level',a.heap::float8), ('fragmented_bytes','level',a.frag::float8),
  ('working_set_bytes','level',a.ws::float8), ('private_bytes','level',a.priv::float8),
  ('committed_bytes','level',a.committed::float8), ('container_memory_bytes','level',a.cmem::float8),
  ('container_memory_percent_of_limit','level',a.cmempct::float8),
  ('memory_load_percent_of_high_threshold','level',a.mloadpct::float8),
  ('thread_count','level',a.threads::float8), ('threadpool_queue_length','level',a.tpq::float8),
  ('threadpool_workers_busy','level',a.tpbusy::float8),
  ('gen0_per_min','rate',(60.0*a.s0/a.secs)::float8), ('gen1_per_min','rate',(60.0*a.s1/a.secs)::float8),
  ('gen2_per_min','level',(60.0*a.s2/a.secs)::float8),
  ('allocated_bytes_per_min','rate',(60.0*a.salloc/a.secs)::float8),
  ('cpu_cores_used','level',(a.scpu/1e6/a.secs)::float8),
  ('gc_pause_percent','level',(100.0*a.spause/1e6/a.secs)::float8),
  ('lock_contentions_per_min','level',(60.0*a.slock/a.secs)::float8),
  ('cpu_throttled_percent','level',(100.0*a.sthrottle/1e6/a.secs)::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- PostgresMetric: pg_stat_database counters are cumulative since the last statistics reset (differenced here).
WITH s AS (
  SELECT "Instance" i, "CreatedDate" t,
         extract(epoch FROM "CreatedDate" - lag("CreatedDate") OVER w) dt,
         "TransactionsCommitted" - lag("TransactionsCommitted") OVER w dcommit,
         "TransactionsRolledBack" - lag("TransactionsRolledBack") OVER w drollback,
         "Deadlocks" - lag("Deadlocks") OVER w ddead,
         "TempBytesWritten" - lag("TempBytesWritten") OVER w dtemp,
         "RowsInserted" - lag("RowsInserted") OVER w dins,
         "RowsReturned" - lag("RowsReturned") OVER w dret,
         "WalBytesGenerated" - lag("WalBytesGenerated") OVER w dwal,
         "ActiveConnections" conns, "WaitingBackends" waiting, "LongestRunningQuerySeconds" longest,
         "DatabaseSizeBytes" dbsize, "CacheHitRatioPercent" hit, "ReplicationLagSeconds" lag_s
  FROM "PostgresMetric"
  WHERE "CreatedDate" >= :'since'::timestamp - interval '10 minutes' AND "CreatedDate" < :'upto'::timestamp
    AND "Instance" <> 'demonstration'
  WINDOW w AS (PARTITION BY "Instance" ORDER BY "CreatedDate")
), a AS (
  SELECT date_bin(:'bucket'::interval,t,timestamp '2000-01-01') b, i, count(*) n,
         nullif(sum(dt) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0),0) secs,
         sum(dcommit) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) scommit,
         sum(drollback) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) srollback,
         sum(ddead) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) sdead,
         sum(dtemp) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) stemp,
         sum(dins) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) sins,
         sum(dret) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) sret,
         sum(dwal) FILTER (WHERE dt > 0 AND dt <= 900 AND dcommit >= 0) swal,
         max(conns) conns, max(waiting) waiting, max(longest) longest, max(dbsize) dbsize, avg(hit) hit, max(lag_s) lag_s
  FROM s WHERE t >= :'since'::timestamp GROUP BY 1,2)
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'PostgresMetric', a.i, '', m.metric, m.kind, round(m.value::numeric,4), a.n
FROM a CROSS JOIN LATERAL (VALUES
  ('connections','level',a.conns::float8), ('waiting_on_lock','level',a.waiting::float8),
  ('longest_running_query_seconds','peak',greatest(a.longest,0)::float8), ('database_size_bytes','level',a.dbsize::float8),
  ('cache_miss_percent','level',(100.0 - a.hit)::float8), ('replication_lag_seconds','level',a.lag_s::float8),
  ('commits_per_min','rate',(60.0*a.scommit/a.secs)::float8), ('rollbacks_per_min','level',(60.0*a.srollback/a.secs)::float8),
  ('rows_inserted_per_min','rate',(60.0*a.sins/a.secs)::float8), ('rows_returned_per_min','rate',(60.0*a.sret/a.secs)::float8),
  ('wal_bytes_per_min','rate',(60.0*a.swal/a.secs)::float8), ('temp_bytes_per_min','level',(60.0*a.stemp/a.secs)::float8),
  ('deadlocks','bad',a.sdead::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- RespMetric: server INFO. Command, eviction and expiry totals are cumulative since the server started (differenced here).
WITH s AS (
  SELECT "Instance" i, "CreatedDate" t,
         extract(epoch FROM "CreatedDate" - lag("CreatedDate") OVER w) dt,
         "UptimeSeconds" - lag("UptimeSeconds") OVER w dup,
         "TotalCommandsProcessed" - lag("TotalCommandsProcessed") OVER w dcmd,
         "EvictedKeys" - lag("EvictedKeys") OVER w devict,
         "ExpiredKeys" - lag("ExpiredKeys") OVER w dexpire,
         "UsedMemoryBytes" used, "UsedMemoryRssBytes" rss, "MaxMemoryBytes" maxmem, "ConnectedClients" clients,
         "BlockedClients" blocked, "TotalKeys" keys, "MemoryFragmentationRatio" fragratio, "HitRatePercent" hit
  FROM "RespMetric"
  WHERE "CreatedDate" >= :'since'::timestamp - interval '10 minutes' AND "CreatedDate" < :'upto'::timestamp
    AND "Instance" <> 'demonstration'
  WINDOW w AS (PARTITION BY "Instance" ORDER BY "CreatedDate")
), a AS (
  SELECT date_bin(:'bucket'::interval,t,timestamp '2000-01-01') b, i, count(*) n,
         count(*) FILTER (WHERE dup < 0) restarts,
         nullif(sum(dt) FILTER (WHERE dt > 0 AND dt <= 900 AND dup >= 0 AND dcmd >= 0),0) secs,
         sum(dcmd) FILTER (WHERE dt > 0 AND dt <= 900 AND dup >= 0 AND dcmd >= 0) scmd,
         sum(devict) FILTER (WHERE dt > 0 AND dt <= 900 AND dup >= 0 AND dcmd >= 0) sevict,
         sum(dexpire) FILTER (WHERE dt > 0 AND dt <= 900 AND dup >= 0 AND dcmd >= 0) sexpire,
         avg(used) used, avg(rss) rss, max(100.0*used/nullif(maxmem,0)) usedpct, max(clients) clients, max(blocked) blocked,
         max(keys) keys, avg(fragratio) fragratio, avg(hit) hit
  FROM s WHERE t >= :'since'::timestamp GROUP BY 1,2)
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'RespMetric', a.i, '', m.metric, m.kind, round(m.value::numeric,4), a.n
FROM a CROSS JOIN LATERAL (VALUES
  ('server_restarts','bad',a.restarts::float8),
  ('used_memory_bytes','level',a.used::float8), ('rss_bytes','level',a.rss::float8),
  ('used_memory_percent_of_max','level',a.usedpct::float8), ('connected_clients','level',a.clients::float8),
  ('blocked_clients','level',a.blocked::float8), ('total_keys','level',a.keys::float8),
  ('memory_fragmentation_ratio','level',a.fragratio::float8), ('keyspace_miss_percent','level',(100.0 - a.hit)::float8),
  ('commands_per_min','rate',(60.0*a.scmd/a.secs)::float8), ('expired_keys_per_min','rate',(60.0*a.sexpire/a.secs)::float8),
  ('evicted_keys','bad',a.sevict::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- RespCallCounter: per interval client side timing of each kind of cache call. subject = Call.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'RespCallCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.calls
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "Call" s, sum("Count") calls,
             count(*) rows_n, sum("TotalMicroseconds")::float8/nullif(sum("Count"),0) v_avg, max("MaxMicroseconds") v_max
      FROM "RespCallCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('avg_us','latency',a.v_avg::float8), ('max_us','peak',a.v_max::float8),
                           ('calls_per_min','rate',(a.calls::float8/nullif(a.rows_n,0)))) m(metric,kind,value)
WHERE m.value IS NOT NULL;

-- RespConnectionMultiplexerMetric: client side multiplexer. Outstanding work is a gauge; failure counts are cumulative.
WITH s AS (
  SELECT "Instance" i, coalesce("ClientName",'') c, "CreatedDate" t,
         "ConnectionFailedCount" - lag("ConnectionFailedCount") OVER w dfail,
         "InteractiveFailedAsynchronously" - lag("InteractiveFailedAsynchronously") OVER w dfailasync,
         "InternalErrorCount" - lag("InternalErrorCount") OVER w dinternal,
         "TotalOutstanding" outstanding, "InteractivePendingUnsentItems" unsent,
         "InteractiveSentItemsAwaitingResponse" awaiting, "InteractiveResponsesAwaitingAsyncCompletion" completion,
         CASE WHEN "IsConnected" THEN 0 ELSE 1 END disconnected
  FROM "RespConnectionMultiplexerMetric"
  WHERE "CreatedDate" >= :'since'::timestamp - interval '10 minutes' AND "CreatedDate" < :'upto'::timestamp
    AND "Instance" <> 'demonstration'
  WINDOW w AS (PARTITION BY "Instance", coalesce("ClientName",'') ORDER BY "CreatedDate")
), a AS (
  SELECT date_bin(:'bucket'::interval,t,timestamp '2000-01-01') b, i, c, count(*) n,
         sum(greatest(dfail,0)) sfail, sum(greatest(dfailasync,0)) sfailasync, sum(greatest(dinternal,0)) sinternal,
         max(outstanding) outstanding, max(unsent) unsent, max(awaiting) awaiting, max(completion) completion,
         sum(disconnected) disconnected
  FROM s WHERE t >= :'since'::timestamp GROUP BY 1,2,3)
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'RespConnectionMultiplexerMetric', a.i, a.c, m.metric, m.kind, round(m.value::numeric,4), a.n
FROM a CROSS JOIN LATERAL (VALUES
  ('total_outstanding','level',a.outstanding::float8), ('pending_unsent','level',a.unsent::float8),
  ('sent_awaiting_response','level',a.awaiting::float8), ('responses_awaiting_completion','level',a.completion::float8),
  ('connection_failures','bad',a.sfail::float8), ('failed_asynchronously','bad',a.sfailasync::float8),
  ('internal_errors','bad',a.sinternal::float8), ('samples_disconnected','bad',a.disconnected::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- BackgroundJobPerformanceCounter: one row per job per node per minute, even when idle. subject = Job.
-- Start-up jobs that run once report Alive 0 from then on, so only the change from alive to not alive is counted.
WITH s AS (
  SELECT "Instance", "Job", "CreatedDate", "Runs", "Failures", "ConsecutiveFailures", "Items", "TotalMilliseconds",
         "MaximumMilliseconds", "RunningMilliseconds",
         CASE WHEN "Alive" = 0 AND lag("Alive") OVER w = 1 THEN 1 ELSE 0 END died
  FROM "BackgroundJobPerformanceCounter"
  WHERE "CreatedDate" >= :'since'::timestamp - interval '10 minutes' AND "CreatedDate" < :'upto'::timestamp
    AND "Instance" <> 'demonstration'
  WINDOW w AS (PARTITION BY "Instance", "Job" ORDER BY "CreatedDate"))
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'BackgroundJobPerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4),
       CASE WHEN m.kind IN ('latency','peak') AND m.metric <> 'running_ms' THEN a.runs ELSE a.n END
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "Job" s, count(*) n,
             coalesce(sum("Runs"),0) runs, sum(died) dead, sum("Failures") failures,
             max("ConsecutiveFailures") consecutive, avg("Items") items,
             sum("TotalMilliseconds")::float8/nullif(sum("Runs"),0) v_avg, max("MaximumMilliseconds") v_max,
             max("RunningMilliseconds") running
      FROM s
      WHERE "CreatedDate" >= :'since'::timestamp
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES
  ('stopped_being_alive','bad',a.dead::float8), ('failures','bad',a.failures::float8),
  ('consecutive_failures','bad',a.consecutive::float8), ('items_per_min','rate',nullif(a.items,0)::float8),
  ('avg_run_ms','latency',nullif(a.v_avg,0)::float8), ('max_run_ms','peak',nullif(a.v_max,0)::float8),
  ('running_ms','peak',nullif(a.running,0)::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- BackgroundQueuePerformanceCounter: one row per queue, backlog or pool gauge per node per minute. subject = Queue.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'BackgroundQueuePerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "Queue" s, count(*) n,
             max(greatest("Depth","MaximumDepth")) depth, sum("Dropped") dropped, max("OldestMilliseconds") oldest
      FROM "BackgroundQueuePerformanceCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('depth','level',a.depth::float8), ('dropped','bad',a.dropped::float8),
                           ('oldest_ms','level',a.oldest::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- DynamicSqlPerformanceCounter: per consumer per node per minute, only when there was activity. subject = Consumer.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'DynamicSqlPerformanceCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4),
       CASE WHEN m.kind IN ('latency','peak') THEN a.execs ELSE a.n END
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "Consumer" s, count(*) n,
             coalesce(sum("Executions"),0) execs, sum("Failures") failures, sum("Timeouts") timeouts,
             sum("RowLimitHits") rowlimits,
             sum("TotalMilliseconds")::float8/nullif(sum("Executions"),0) v_avg, max("MaximumMilliseconds") v_max
      FROM "DynamicSqlPerformanceCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('executions','rate',a.execs::float8), ('failures','bad',a.failures::float8),
  ('timeouts','bad',a.timeouts::float8), ('row_limit_hits','rate',a.rowlimits::float8),
  ('avg_ms','latency',a.v_avg::float8), ('max_ms','peak',a.v_max::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- CaptureQueueHealth: the observability capture queues themselves. DroppedCount is per interval. subject = QueueId.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'CaptureQueueHealth', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "QueueId"::text s, count(*) n,
             max("QueueDepth") depth, sum("DroppedCount") dropped
      FROM "CaptureQueueHealth"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('depth','level',a.depth::float8), ('dropped','bad',a.dropped::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- OtlpDispatchCounter: the telemetry exporter, only when EnableOpenTelemetry is on. subject = SignalId (1 traces, 2 metrics, 3 logs).
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'OtlpDispatchCounter', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.dispatches
FROM (SELECT date_bin(:'bucket'::interval,"CreatedDate",timestamp '2000-01-01') b, "Instance" i, "SignalId"::text s,
             coalesce(sum("Count"),0) dispatches, sum("FailureCount") failures, sum("DroppedCount") dropped,
             sum("TotalMicroseconds")::float8/nullif(sum("Count"),0) v_avg
      FROM "OtlpDispatchCounter"
      WHERE "CreatedDate" >= :'since'::timestamp AND "CreatedDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('failures','bad',a.failures::float8), ('dropped','bad',a.dropped::float8),
                           ('avg_us','latency',a.v_avg::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- Threshold breach and event tables: a row exists only when something was slow or went wrong, so the count is the signal.
SELECT to_char(date_bin(:'bucket'::interval,e.t,timestamp '2000-01-01'),'YYYY-MM-DD"T"HH24:MI'), e.source, e.i, e.s, 'rows', 'bad', count(*), count(*)
FROM (
  SELECT "OccurredDate" t, 'ModelInvokeWarning' source, "Instance" i, coalesce("EntityAnalysisModelGuid"::text,'') s FROM "ModelInvokeWarning"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp
  UNION ALL
  SELECT "OccurredDate", 'ArchiverWarning', "Instance", coalesce("EntityAnalysisModelGuid"::text,'')||':'||coalesce("StageId"::text,'') FROM "ArchiverWarning"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp
  UNION ALL
  SELECT "OccurredDate", 'CaseCreationWarning', "Instance", coalesce("StageId"::text,'') FROM "CaseCreationWarning"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp
  UNION ALL
  SELECT "OccurredDate", 'RespSlowOperation', "Instance", coalesce("CommandName",'') FROM "RespSlowOperation"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp
  UNION ALL
  SELECT "OccurredDate", 'RespConnectionEvent', "Instance", 'event:'||coalesce("EventTypeId"::text,'') FROM "RespConnectionEvent"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp
  UNION ALL
  SELECT "OccurredDate", 'ApplicationLogEntry', "Instance", upper("Level") FROM "ApplicationLogEntry"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp AND upper("Level") IN ('ERROR','FATAL')
  UNION ALL
  SELECT "OccurredDate", 'PostgresLogEntry', "Instance", upper("Level") FROM "PostgresLogEntry"
    WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp AND upper("Level") IN ('ERROR','FATAL','PANIC')
) e
WHERE coalesce(e.i,'') <> 'demonstration'
GROUP BY 1,2,3,4;

-- DockerContainerMetric: only when DockerMonitoringProxyUrl is set. subject = container Name. Timed by OccurredDate.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'DockerContainerMetric', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,"OccurredDate",timestamp '2000-01-01') b, "Instance" i, "Name" s, count(*) n,
             avg("CpuUsagePercent") cpu, avg("MemoryUsageBytes") mem, max("MemoryPercent") mempct, max("PidsCurrent") pids,
             max("RestartCount") restarts, count(*) FILTER (WHERE "OomKilled") oom
      FROM "DockerContainerMetric"
      WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
      GROUP BY 1,2,3) a
CROSS JOIN LATERAL (VALUES ('cpu_percent','level',a.cpu::float8), ('memory_bytes','level',a.mem::float8),
  ('memory_percent_of_limit','level',a.mempct::float8), ('pids','level',a.pids::float8),
  ('restart_count','level',a.restarts::float8), ('samples_oom_killed','bad',a.oom::float8)) m(metric,kind,value)
WHERE m.value IS NOT NULL AND (m.kind <> 'bad' OR m.value > 0);

-- LocalCacheInstanceLru and HashCacheAssemblyInstanceJournal: size of the in-process caches. The node comes from the parent row.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), a.source, a.i, '', m.metric, 'level', round(m.value::numeric,4), a.n
FROM (SELECT date_bin(:'bucket'::interval,l."CreatedDate",timestamp '2000-01-01') b, 'LocalCacheInstanceLru' source, p."Instance" i,
             count(*) n, max(l."Bytes") bytes, max(l."Count") items
      FROM "LocalCacheInstanceLru" l JOIN "LocalCacheInstance" p ON p."Id" = l."LocalCacheInstanceId"
      WHERE l."CreatedDate" >= :'since'::timestamp AND l."CreatedDate" < :'upto'::timestamp AND p."Instance" <> 'demonstration'
      GROUP BY 1,3
      UNION ALL
      SELECT date_bin(:'bucket'::interval,j."CreatedDate",timestamp '2000-01-01'), 'HashCacheAssemblyInstanceJournal', p."Instance",
             count(*), max(j."Bytes"), max(j."Count")
      FROM "HashCacheAssemblyInstanceJournal" j JOIN "HashCacheAssemblyInstance" p ON p."Id" = j."HashCacheAssemblyInstanceId"
      WHERE j."CreatedDate" >= :'since'::timestamp AND j."CreatedDate" < :'upto'::timestamp AND p."Instance" <> 'demonstration'
      GROUP BY 1,3) a
CROSS JOIN LATERAL (VALUES ('bytes',a.bytes::float8), ('entries',a.items::float8)) m(metric,value)
WHERE m.value IS NOT NULL;

-- OpenTelemetryMetric: the process's own instruments, captured in process whether or not EnableOpenTelemetry is on.
-- Only four instruments are taken: first-chance exceptions by type, HTTP request duration by route and status (seconds
-- in the table, milliseconds here), Postgres client command duration by operation and outcome, and busy pool connections.
SELECT to_char(a.b,'YYYY-MM-DD"T"HH24:MI'), 'OpenTelemetryMetric', a.i, a.s, m.metric, m.kind, round(m.value::numeric,4), a.observations
FROM (SELECT date_bin(:'bucket'::interval,"OccurredDate",timestamp '2000-01-01') b, "Instance" i, "MetricName" name,
             CASE "MetricName"
               WHEN 'dotnet.exceptions' THEN 'exception ' || coalesce(substring("Tags" FROM 'error\.type=([^,]*)'),'')
               WHEN 'http.server.request.duration' THEN 'http ' || coalesce(substring("Tags" FROM 'http\.request\.method=([^,]*)'),'') || ' ' ||
                    coalesce(substring("Tags" FROM 'http\.route=([^,]*)'),'(no route)') || ' ' || coalesce(substring("Tags" FROM 'http\.response\.status_code=([^,]*)'),'')
               WHEN 'jube.postgres.client.command.duration' THEN 'pg ' || coalesce("Tags",'')
               ELSE 'pg pool' END s,
             coalesce(sum("Count"),0) observations, sum("Sum") total, max("Max") peak,
             extract(epoch FROM :'bucket'::interval)/60.0 minutes
      FROM "OpenTelemetryMetric"
      WHERE "OccurredDate" >= :'since'::timestamp AND "OccurredDate" < :'upto'::timestamp AND "Instance" <> 'demonstration'
        AND "MetricName" IN ('dotnet.exceptions','http.server.request.duration','jube.postgres.client.command.duration','jube.postgres.client.busy_connections')
      GROUP BY 1,2,3,4) a
CROSS JOIN LATERAL (VALUES
  ('exceptions_per_min','level', CASE WHEN a.name = 'dotnet.exceptions' THEN (a.total/a.minutes)::float8 END),
  ('avg_ms','latency', CASE WHEN a.name = 'http.server.request.duration' THEN (1000.0*a.total/nullif(a.observations,0))::float8 END),
  ('max_ms','peak', CASE WHEN a.name = 'http.server.request.duration' THEN (1000.0*a.peak)::float8 END),
  ('requests_per_min','rate', CASE WHEN a.name = 'http.server.request.duration' THEN (a.observations/a.minutes)::float8 END),
  ('avg_ms','latency', CASE WHEN a.name = 'jube.postgres.client.command.duration' THEN (a.total/nullif(a.observations,0))::float8 END),
  ('max_ms','peak', CASE WHEN a.name = 'jube.postgres.client.command.duration' THEN a.peak::float8 END),
  ('commands_per_min','rate', CASE WHEN a.name = 'jube.postgres.client.command.duration' THEN (a.observations/a.minutes)::float8 END),
  ('busy_connections_max','level', CASE WHEN a.name = 'jube.postgres.client.busy_connections' THEN a.peak::float8 END)) m(metric,kind,value)
WHERE m.value IS NOT NULL;
