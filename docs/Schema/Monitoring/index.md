---
layout: default
title: Monitoring Tables
nav_order: 15
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Monitoring Tables

Performance counters, health probes, container, database and cache telemetry, logs and the web application firewall. The Monitoring area of the database schema has 54 tables.

## Monitoring table list

- [ApplicationLogEntry](ApplicationLogEntry.md): Application log lines captured from log4net into the database for the observability pages.
- [BackgroundJobPerformanceCounter](BackgroundJobPerformanceCounter.md): One row per background job per node per minute, written even when the job did nothing so that a dead or stuck job is visible instead of absent.
- [BackgroundQueuePerformanceCounter](BackgroundQueuePerformanceCounter.md): One row per queue, buffer, backlog or pool gauge per node per minute: how deep it was at sample time, how deep it got, what went in, what came out and what was dropped.
- [CaptureQueueHealth](CaptureQueueHealth.md): Depth and dropped count for each in memory capture queue feeding the observability tables, sampled per instance.
- [CaseCreationStagePerformanceCounter](CaseCreationStagePerformanceCounter.md): Timing for each stage of case creation on one instance, aggregated per sampling period.
- [ContainerLogEntry](ContainerLogEntry.md): Log lines captured from container standard output and standard error for the observability pages, one row per line, with the container it came from.
- [DockerContainerMetric](DockerContainerMetric.md): A sample of one container's state and resource use at a point in time, for the infrastructure observability pages.
- [DockerEvent](DockerEvent.md): Docker daemon events as they occurred, naming the actor and the action, for the infrastructure observability pages.
- [DockerHostMetric](DockerHostMetric.md): A sample of the Docker host as a whole: its version and capacity, how many containers are in each state, and how much disk the images, containers and volumes occupy.
- [DotNetRuntimeMetric](DotNetRuntimeMetric.md): A sample of one process's .NET runtime: garbage collection counts, heap and working set, thread pool availability and queue length, lock contention, and the container limits it is running under.
- [DynamicSqlPerformanceCounter](DynamicSqlPerformanceCounter.md): Per consumer per node per minute, written only when there was activity: how many dynamic SQL statements (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) ran through the guarded read only executor, how many failed, timed out, were cancelled or hit a row cap, and how long they took.
- [EntityAnalysisAsynchronousQueueBalance](EntityAnalysisAsynchronousQueueBalance.md): Depth of each asynchronous engine queue on one instance at a point in time, which is how a backlog in callbacks, case creation, tagging or notification is seen before it becomes a timeout.
- [EntityAnalysisInstance](EntityAnalysisInstance.md): One engine process that has started, identified by a Guid and the instance name it runs under.
- [EntityAnalysisModelAsynchronousQueueBalance](EntityAnalysisModelAsynchronousQueueBalance.md): Depth of the archive and activation watcher queues for one model on one instance at a point in time.
- [EntityAnalysisModelEngineSnapshot](EntityAnalysisModelEngineSnapshot.md): The whole of one model's synchronised configuration as the engine holds it, written per instance, which is how what a running engine actually believes can be compared with what the database says.
- [EntityAnalysisModelProcessingCounter](EntityAnalysisModelProcessingCounter.md): The headline throughput counters for one model on one instance per sampling period: invocations, gateway matches, elevations and the limits that were hit, the implicit asynchronous outcomes, and the fastest and slowest response.
- [EntityAnalysisModelResponseTimePipelineCounter](EntityAnalysisModelResponseTimePipelineCounter.md): Timing and allocation for each stage of the invocation pipeline in sequence, for one model on one instance, which is how the time inside a single invocation is attributed stage by stage.
- [EntityAnalysisModelStagePerformanceCounter](EntityAnalysisModelStagePerformanceCounter.md): Timing for each stage of model invocation on one instance, aggregated per sampling period.
- [EntityAnalysisModelSynchronisationError](EntityAnalysisModelSynchronisationError.md): Errors raised while an engine was synchronising its configuration, by step.
- [EntityAnalysisModelSynchronisationNodeStatusEntry](EntityAnalysisModelSynchronisationNodeStatusEntry.md): The heartbeat and last synchronised time of each engine node for a tenant, which is how a node that has stopped taking configuration changes is spotted.
- [EntityAnalysisModelSynchronisationSchedule](EntityAnalysisModelSynchronisationSchedule.md): A request for the engines of a tenant to resynchronise their configuration at a given time.
- [EntityAnalysisModelTaskPerformanceCounter](EntityAnalysisModelTaskPerformanceCounter.md): Timing and allocation for each asynchronous cache task a model performed, split by whether it was reading or writing.
- [EtcdClusterEvent](EtcdClusterEvent.md): Changes observed in the etcd cluster backing Patroni, with the previous and new value, for the cluster orchestration pages.
- [EtcdMemberStatus](EtcdMemberStatus.md): A sample of one etcd member: its health, its raft state and indexes, proposal counts, fsync and commit latency, and any alarms raised.
- [HAProxyReachabilityProbe](HAProxyReachabilityProbe.md): One probe of a target through HAProxy, with whether it connected, how long it took and the status it got back.
- [HAProxyServerStatus](HAProxyServerStatus.md): A sample of one HAProxy backend server: its status, health check result, current sessions and queue, and its response code counts.
- [HttpProcessingCounter](HttpProcessingCounter.md): Request counts by endpoint family for one instance per sampling period, which is the front door view of load.
- [HttpResponseHeader](HttpResponseHeader.md): Response headers the application adds to every HTTP response.
- [OpenTelemetryExclude](OpenTelemetryExclude.md): Names excluded from OpenTelemetry collection, which is how a noisy instrument is silenced without changing code.
- [OpenTelemetryLogCounter](OpenTelemetryLogCounter.md): A named regular expression counted against log output, which is how an arbitrary log pattern becomes a metric.
- [OpenTelemetryMetric](OpenTelemetryMetric.md): Metrics received over OpenTelemetry, one row per instrument and tag set per sampling period, with count, sum, minimum and maximum.
- [OtlpDispatchCounter](OtlpDispatchCounter.md): How the OpenTelemetry exporter itself is faring per signal: how many dispatches succeeded, failed or were dropped, and how long they took.
- [OverlayNetworkTaskDrift](OverlayNetworkTaskDrift.md): Comparison of what DNS resolves a service to against what Swarm says its tasks are, which is how a stale overlay network entry is caught before it causes intermittent failures.
- [PatroniClusterEvent](PatroniClusterEvent.md): Changes observed in the Patroni cluster, such as a leader change, with the previous and new value and the timeline it happened on.
- [PatroniMemberStatus](PatroniMemberStatus.md): A sample of one Patroni member: its role and state, its timeline, its replication lag, and whether it is waiting on a restart.
- [PostgresLogEntry](PostgresLogEntry.md): Postgres server log lines captured for the database observability pages.
- [PostgresMetric](PostgresMetric.md): A sample of the Postgres instance as a whole: connections, transaction and row throughput, cache hit ratio, deadlocks, temporary file use, replication lag and database size.
- [PostgresReplicationStatus](PostgresReplicationStatus.md): A sample of one replication connection: where the replica has got to, how far behind it is at each stage, and whether it is synchronous.
- [RespCallCounter](RespCallCounter.md): Timing of each kind of Redis call made by one instance per sampling period.
- [RespConnectionEvent](RespConnectionEvent.md): Connection level Redis events, such as a failure or a restoration, with the endpoint, the retry count and backoff, and how many transactions were affected.
- [RespConnectionMultiplexerMetric](RespConnectionMultiplexerMetric.md): A detailed sample of one StackExchange.Redis multiplexer: outstanding work, completion counts and socket state on both the interactive and subscription connections.
- [RespMessageQueueDeadLetter](RespMessageQueueDeadLetter.md): Queued messages the database rejected for a reason that can never succeed, or that could not be read, kept with the error so an operator can replay them.
- [RespMessageQueuePerformanceCounter](RespMessageQueuePerformanceCounter.md): One row per tenant, model and message queue held in RESP, per node per minute: how deep the queue was at sample time and how many messages this node put in, took off, returned and dead lettered since its last sample.
- [RespMetric](RespMetric.md): A sample of the Redis server as a whole: clients, memory against its limit, operations per second, keyspace hits and misses, evictions and expiries, replication offset and persistence state.
- [RespOrchestratorEvent](RespOrchestratorEvent.md): What the RESP orchestrator decided and did: leadership, formation, failovers with the estimated loss, attachment of replicas and the loss and return of quorum.
- [RespOrchestratorQuorum](RespOrchestratorQuorum.md): What one instance could see of every party to a RESP failover at one moment: etcd, the observers, the replicas of the primary and the redundancy of the store.
- [RespOrchestratorStatus](RespOrchestratorStatus.md): A sample of one store node as the leader saw it: its role, whether it answered, its generation, replication offset, lag behind the primary and primary link.
- [RespSentinelEvent](RespSentinelEvent.md): Messages published by Redis Sentinel, which is where a failover announces itself.
- [RespSentinelStatus](RespSentinelStatus.md): A sample of one entity known to Sentinel, whether master, replica or another sentinel, with its link status, quorum and lag.
- [RespSlowOperation](RespSlowOperation.md): Entries from the Redis slow log, with the command, how long it took and which client issued it, broken out by command and key name so a slow pattern can be grouped.
- [UploadScanEvent](UploadScanEvent.md): One upload refused by the optional upload scan, or one reachability probe of the scanner that failed.
- [WafAttack](WafAttack.md): One request the web application firewall matched against a signature, with where it came from, what matched and what was done about it.
- [WafException](WafException.md): An exemption from a web application firewall signature for a particular route or field, which is how a legitimate pattern is allowed through without disabling the signature.
- [WafSignature](WafSignature.md): One web application firewall signature: the pattern, what it scans, how long it may spend matching, and whether a match drops the request or merely records it.

## Monitoring joins

Every declared, mapped or by name join that has a table of the Monitoring area at either end, child table first:

```text
"EntityAnalysisModelAsynchronousQueueBalance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelEngineSnapshot"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL)
"EntityAnalysisModelEngineSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelInstance"."EntityAnalysisInstanceGuid" = "EntityAnalysisInstance"."Guid" (declared, many to zero or one, "EntityAnalysisInstance" not readable by dynamic SQL)
"EntityAnalysisModelProcessingCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelResponseTimePipelineCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelSynchronisationNodeStatusEntry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelSynchronisationSchedule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSynchronisationSchedule"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelTaskPerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"RespMessageQueueDeadLetter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL)
"RespMessageQueueDeadLetter"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"RespMessageQueuePerformanceCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (mapped in code, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL)
"RespMessageQueuePerformanceCounter"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UploadScanEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UploadScanEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"WafAttack"."WafSignatureId" = "WafSignature"."Id" (by name, many to zero or one, "WafAttack" not readable by dynamic SQL, "WafSignature" not readable by dynamic SQL)
"WafException"."WafSignatureId" = "WafSignature"."Id" (by name, many to zero or one, "WafException" not readable by dynamic SQL, "WafSignature" not readable by dynamic SQL)
```

The diagram of the Monitoring area shows its 54 tables, the 2 joins between them and the 16 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    ApplicationLogEntry["ApplicationLogEntry (not readable by dynamic SQL)"]
    BackgroundJobPerformanceCounter["BackgroundJobPerformanceCounter (not readable by dynamic SQL)"]
    BackgroundQueuePerformanceCounter["BackgroundQueuePerformanceCounter (not readable by dynamic SQL)"]
    CaptureQueueHealth["CaptureQueueHealth (not readable by dynamic SQL)"]
    CaseCreationStagePerformanceCounter["CaseCreationStagePerformanceCounter (not readable by dynamic SQL)"]
    ContainerLogEntry["ContainerLogEntry (not readable by dynamic SQL)"]
    DockerContainerMetric["DockerContainerMetric (not readable by dynamic SQL)"]
    DockerEvent["DockerEvent (not readable by dynamic SQL)"]
    DockerHostMetric["DockerHostMetric (not readable by dynamic SQL)"]
    DotNetRuntimeMetric["DotNetRuntimeMetric (not readable by dynamic SQL)"]
    DynamicSqlPerformanceCounter["DynamicSqlPerformanceCounter (not readable by dynamic SQL)"]
    EntityAnalysisAsynchronousQueueBalance["EntityAnalysisAsynchronousQueueBalance (not readable by dynamic SQL)"]
    EntityAnalysisInstance["EntityAnalysisInstance (not readable by dynamic SQL)"]
    EntityAnalysisModel
    EntityAnalysisModelAsynchronousQueueBalance
    EntityAnalysisModelEngineSnapshot["EntityAnalysisModelEngineSnapshot (not readable by dynamic SQL)"]
    EntityAnalysisModelInstance
    EntityAnalysisModelProcessingCounter
    EntityAnalysisModelResponseTimePipelineCounter
    EntityAnalysisModelStagePerformanceCounter
    EntityAnalysisModelSynchronisationError["EntityAnalysisModelSynchronisationError (not readable by dynamic SQL)"]
    EntityAnalysisModelSynchronisationNodeStatusEntry
    EntityAnalysisModelSynchronisationSchedule
    EntityAnalysisModelTaskPerformanceCounter
    EtcdClusterEvent["EtcdClusterEvent (not readable by dynamic SQL)"]
    EtcdMemberStatus["EtcdMemberStatus (not readable by dynamic SQL)"]
    HAProxyReachabilityProbe["HAProxyReachabilityProbe (not readable by dynamic SQL)"]
    HAProxyServerStatus["HAProxyServerStatus (not readable by dynamic SQL)"]
    HttpProcessingCounter["HttpProcessingCounter (not readable by dynamic SQL)"]
    HttpResponseHeader["HttpResponseHeader (not readable by dynamic SQL)"]
    OpenTelemetryExclude["OpenTelemetryExclude (not readable by dynamic SQL)"]
    OpenTelemetryLogCounter["OpenTelemetryLogCounter (not readable by dynamic SQL)"]
    OpenTelemetryMetric["OpenTelemetryMetric (not readable by dynamic SQL)"]
    OtlpDispatchCounter["OtlpDispatchCounter (not readable by dynamic SQL)"]
    OverlayNetworkTaskDrift["OverlayNetworkTaskDrift (not readable by dynamic SQL)"]
    PatroniClusterEvent["PatroniClusterEvent (not readable by dynamic SQL)"]
    PatroniMemberStatus["PatroniMemberStatus (not readable by dynamic SQL)"]
    PostgresLogEntry["PostgresLogEntry (not readable by dynamic SQL)"]
    PostgresMetric["PostgresMetric (not readable by dynamic SQL)"]
    PostgresReplicationStatus["PostgresReplicationStatus (not readable by dynamic SQL)"]
    RespCallCounter["RespCallCounter (not readable by dynamic SQL)"]
    RespConnectionEvent["RespConnectionEvent (not readable by dynamic SQL)"]
    RespConnectionMultiplexerMetric["RespConnectionMultiplexerMetric (not readable by dynamic SQL)"]
    RespMessageQueueDeadLetter["RespMessageQueueDeadLetter (not readable by dynamic SQL)"]
    RespMessageQueuePerformanceCounter["RespMessageQueuePerformanceCounter (not readable by dynamic SQL)"]
    RespMetric["RespMetric (not readable by dynamic SQL)"]
    RespOrchestratorEvent["RespOrchestratorEvent (not readable by dynamic SQL)"]
    RespOrchestratorQuorum["RespOrchestratorQuorum (not readable by dynamic SQL)"]
    RespOrchestratorStatus["RespOrchestratorStatus (not readable by dynamic SQL)"]
    RespSentinelEvent["RespSentinelEvent (not readable by dynamic SQL)"]
    RespSentinelStatus["RespSentinelStatus (not readable by dynamic SQL)"]
    RespSlowOperation["RespSlowOperation (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    UploadScanEvent["UploadScanEvent (not readable by dynamic SQL)"]
    WafAttack["WafAttack (not readable by dynamic SQL)"]
    WafException["WafException (not readable by dynamic SQL)"]
    WafSignature["WafSignature (not readable by dynamic SQL)"]
    EntityAnalysisModelAsynchronousQueueBalance }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelEngineSnapshot }o..|| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    EntityAnalysisModelEngineSnapshot }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    EntityAnalysisModelInstance }o--o| EntityAnalysisInstance : "declared, not readable by dynamic SQL"
    EntityAnalysisModelProcessingCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelResponseTimePipelineCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelStagePerformanceCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelSynchronisationNodeStatusEntry }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityAnalysisModelSynchronisationSchedule }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelSynchronisationSchedule }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityAnalysisModelTaskPerformanceCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    RespMessageQueueDeadLetter }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    RespMessageQueueDeadLetter }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    RespMessageQueuePerformanceCounter }o..o| EntityAnalysisModel : "mapped in code, not readable by dynamic SQL"
    RespMessageQueuePerformanceCounter }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    UploadScanEvent }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    WafAttack }o..o| WafSignature : "by name, not readable by dynamic SQL"
    WafException }o..o| WafSignature : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ApplicationLogEntry", "BackgroundJobPerformanceCounter", "BackgroundQueuePerformanceCounter", "CaptureQueueHealth", "CaseCreationStagePerformanceCounter", "ContainerLogEntry", "DockerContainerMetric", "DockerEvent", "DockerHostMetric", "DotNetRuntimeMetric", "DynamicSqlPerformanceCounter", "EntityAnalysisAsynchronousQueueBalance", "EntityAnalysisInstance", "EntityAnalysisModelEngineSnapshot", "EntityAnalysisModelSynchronisationError", "EtcdClusterEvent", "EtcdMemberStatus", "HAProxyReachabilityProbe", "HAProxyServerStatus", "HttpProcessingCounter", "HttpResponseHeader", "OpenTelemetryExclude", "OpenTelemetryLogCounter", "OpenTelemetryMetric", "OtlpDispatchCounter", "OverlayNetworkTaskDrift", "PatroniClusterEvent", "PatroniMemberStatus", "PostgresLogEntry", "PostgresMetric", "PostgresReplicationStatus", "RespCallCounter", "RespConnectionEvent", "RespConnectionMultiplexerMetric", "RespMessageQueueDeadLetter", "RespMessageQueuePerformanceCounter", "RespMetric", "RespOrchestratorEvent", "RespOrchestratorQuorum", "RespOrchestratorStatus", "RespSentinelEvent", "RespSentinelStatus", "RespSlowOperation", "TenantRegistry", "UploadScanEvent", "WafAttack", "WafException", "WafSignature". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
