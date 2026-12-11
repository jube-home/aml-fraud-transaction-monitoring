---
layout: default
title: EntityAnalysisModelTaskPerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelTaskPerformanceCounter

Timing and allocation for each asynchronous cache task a model performed, split by whether it was reading or writing. This is where Redis or Postgres cache cost is attributed task by task.

The EntityAnalysisModelTaskPerformanceCounter table is in the Monitoring area of the database schema and has 13 columns.

Dynamic SQL may read the EntityAnalysisModelTaskPerformanceCounter table.

## EntityAnalysisModelTaskPerformanceCounter columns

```sql
CREATE TABLE "EntityAnalysisModelTaskPerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid,
    "DirectionId" integer,
    -- Whether the task being timed was reading from or writing to the cache. 1=Read, 2=Write.
    "TaskTypeId" integer,
    -- Which asynchronous engine task the timing was recorded against, from the TaskType enumeration. 1=SanctionsAsync, 3=TtlCountersAsync, 4=AbstractionRulesWithSearchKeysAsync, 5=CachePayloadLatestUpsertAsync, 6=CachePayloadUpsertAsync, 7=CachePayloadInsertAsync, 8=CacheTtlCounterEntryUpsertAsync, 9=CacheTtlCounterEntryIncrementAsync, 13=ExecuteTimeToLiveCounterIterationAsync, 15=CacheSanctionInsertAsync, 16=ExecuteAbstractionRulesWithSearchKeyAsync, 17=BulkInsertCachePayloadRemovalBatchEntry, 18=SortedSetRemoveReferenceDate, 19=SetRemoveAsync, 20=PublishAsync, 21=HashDecrementBytes, 22=HashDecrementCount, 23=HashDeletePayload, 24=HashDeletePayloadBulk, 25=AppendBulkCleanupOfPayloadGuids, 26=SortedSetRemoveReferenceDateLatest, 28=HashDeletePayloadLatest, 30=ProcessTtlCounterDeprecation, 31=BulkInsertTtlCounterEntryRemovalBatchResponseTime, 32=BulkInsertCachePayloadLatestRemovalBatchEntry, 33=SortedSetLruJournalRemove, 34=BulkTtlCounterIdempotencyRemovalBatchEntry, 35=UpsertReferenceDateAsync, 36=InlineFunction, 37=InlineScript, 38=Gateway, 39=HttpAdaptation. 2, 10, 11, 12, 14, 27 and 29 are not defined and never written.
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "TotalAllocatedBytes" bigint,
    "MinAllocatedBytes" bigint,
    "MaxAllocatedBytes" bigint,
    "InvokeCount" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_EntityAnalysisModelTaskPerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelTaskPerformanceCounter" IS 'Timing and allocation for each asynchronous cache task a model performed, split by whether it was reading or writing. This is where Redis or Postgres cache cost is attributed task by task.';
```

## EntityAnalysisModelTaskPerformanceCounter indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelTaskPerformanceCounter_CreatedDate" ON "EntityAnalysisModelTaskPerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelTaskPerformanceCounter_DirectionId" ON "EntityAnalysisModelTaskPerformanceCounter" USING btree ("DirectionId");
CREATE INDEX "IX_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisMode" ON "EntityAnalysisModelTaskPerformanceCounter" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelTaskPerformanceCounter_TaskTypeId" ON "EntityAnalysisModelTaskPerformanceCounter" USING btree ("TaskTypeId");
```

## EntityAnalysisModelTaskPerformanceCounter relationships

The EntityAnalysisModelTaskPerformanceCounter table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelTaskPerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelTaskPerformanceCounter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelTaskPerformanceCounter {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelTaskPerformanceCounter }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelTaskPerformanceCounter code

The EntityAnalysisModelTaskPerformanceCounter table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelTaskPerformanceCounter` in `Jube.Data/Poco/EntityAnalysisModelTaskPerformanceCounter.cs`.
