---
layout: default
title: CachePayloadRemovalBatchResponseTime
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayloadRemovalBatchResponseTime

Timing of each cache operation a payload removal batch performed, by task type.

The CachePayloadRemovalBatchResponseTime table is in the Cache area of the database schema and has 4 columns.

Dynamic SQL may not read the CachePayloadRemovalBatchResponseTime table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayloadRemovalBatchResponseTime columns

```sql
CREATE TABLE "CachePayloadRemovalBatchResponseTime" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CachePayloadRemovalBatchId" bigint NOT NULL,
    "TaskTypeId" integer,
    -- Which asynchronous engine task the timing was recorded against, from the TaskType enumeration. 1=SanctionsAsync, 3=TtlCountersAsync, 4=AbstractionRulesWithSearchKeysAsync, 5=CachePayloadLatestUpsertAsync, 6=CachePayloadUpsertAsync, 7=CachePayloadInsertAsync, 8=CacheTtlCounterEntryUpsertAsync, 9=CacheTtlCounterEntryIncrementAsync, 13=ExecuteTimeToLiveCounterIterationAsync, 15=CacheSanctionInsertAsync, 16=ExecuteAbstractionRulesWithSearchKeyAsync, 17=BulkInsertCachePayloadRemovalBatchEntry, 18=SortedSetRemoveReferenceDate, 19=SetRemoveAsync, 20=PublishAsync, 21=HashDecrementBytes, 22=HashDecrementCount, 23=HashDeletePayload, 24=HashDeletePayloadBulk, 25=AppendBulkCleanupOfPayloadGuids, 26=SortedSetRemoveReferenceDateLatest, 28=HashDeletePayloadLatest, 30=ProcessTtlCounterDeprecation, 31=BulkInsertTtlCounterEntryRemovalBatchResponseTime, 32=BulkInsertCachePayloadLatestRemovalBatchEntry, 33=SortedSetLruJournalRemove, 34=BulkTtlCounterIdempotencyRemovalBatchEntry, 35=UpsertReferenceDateAsync, 36=InlineFunction, 37=InlineScript, 38=Gateway, 39=HttpAdaptation. 2, 10, 11, 12, 14, 27 and 29 are not defined and never written.
    "ResponseTime" bigint,
    CONSTRAINT "PK_CachePayloadRemovalBatchResponseTime" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CachePayloadRemovalBatchResponseTime_CachePayloadRemovalBatc" FOREIGN KEY ("CachePayloadRemovalBatchId") REFERENCES "CachePayloadRemovalBatch" ("Id")
);
COMMENT ON TABLE "CachePayloadRemovalBatchResponseTime" IS 'Timing of each cache operation a payload removal batch performed, by task type.';
```

## CachePayloadRemovalBatchResponseTime indexes

```sql
CREATE INDEX "IX_CachePayloadRemovalBatchResponseTime_CachePayloadRemovalBatc" ON "CachePayloadRemovalBatchResponseTime" USING btree ("CachePayloadRemovalBatchId");
```

## CachePayloadRemovalBatchResponseTime relationships

The CachePayloadRemovalBatchResponseTime table joins to these tables:

```text
"CachePayloadRemovalBatchResponseTime"."CachePayloadRemovalBatchId" = "CachePayloadRemovalBatch"."Id" (declared, many to one, "CachePayloadRemovalBatchResponseTime" not readable by dynamic SQL, "CachePayloadRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CachePayloadRemovalBatchResponseTime table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayloadRemovalBatch["CachePayloadRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CachePayloadRemovalBatchResponseTime["CachePayloadRemovalBatchResponseTime (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CachePayloadRemovalBatchId FK
    }
    CachePayloadRemovalBatchResponseTime }o--|| CachePayloadRemovalBatch : "CachePayloadRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayloadRemovalBatch", "CachePayloadRemovalBatchResponseTime". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayloadRemovalBatchResponseTime code

The CachePayloadRemovalBatchResponseTime table is mapped by the class `Jube.Data.Poco.CachePayloadRemovalBatchResponseTime` in `Jube.Data/Poco/CachePayloadRemovalBatchResponseTime.cs`.
