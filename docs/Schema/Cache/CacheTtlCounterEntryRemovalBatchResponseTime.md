---
layout: default
title: CacheTtlCounterEntryRemovalBatchResponseTime
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheTtlCounterEntryRemovalBatchResponseTime

Timing of each cache operation a counter removal batch performed, by task type.

The CacheTtlCounterEntryRemovalBatchResponseTime table is in the Cache area of the database schema and has 4 columns.

Dynamic SQL may not read the CacheTtlCounterEntryRemovalBatchResponseTime table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheTtlCounterEntryRemovalBatchResponseTime columns

```sql
CREATE TABLE "CacheTtlCounterEntryRemovalBatchResponseTime" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CacheTtlCounterEntryRemovalBatchId" bigint NOT NULL,
    "TaskTypeId" integer,
    -- Which asynchronous engine task the timing was recorded against, from the TaskType enumeration. 1=SanctionsAsync, 3=TtlCountersAsync, 4=AbstractionRulesWithSearchKeysAsync, 5=CachePayloadLatestUpsertAsync, 6=CachePayloadUpsertAsync, 7=CachePayloadInsertAsync, 8=CacheTtlCounterEntryUpsertAsync, 9=CacheTtlCounterEntryIncrementAsync, 13=ExecuteTimeToLiveCounterIterationAsync, 15=CacheSanctionInsertAsync, 16=ExecuteAbstractionRulesWithSearchKeyAsync, 17=BulkInsertCachePayloadRemovalBatchEntry, 18=SortedSetRemoveReferenceDate, 19=SetRemoveAsync, 20=PublishAsync, 21=HashDecrementBytes, 22=HashDecrementCount, 23=HashDeletePayload, 24=HashDeletePayloadBulk, 25=AppendBulkCleanupOfPayloadGuids, 26=SortedSetRemoveReferenceDateLatest, 28=HashDeletePayloadLatest, 30=ProcessTtlCounterDeprecation, 31=BulkInsertTtlCounterEntryRemovalBatchResponseTime, 32=BulkInsertCachePayloadLatestRemovalBatchEntry, 33=SortedSetLruJournalRemove, 34=BulkTtlCounterIdempotencyRemovalBatchEntry, 35=UpsertReferenceDateAsync, 36=InlineFunction, 37=InlineScript, 38=Gateway, 39=HttpAdaptation. 2, 10, 11, 12, 14, 27 and 29 are not defined and never written.
    "ResponseTime" bigint,
    CONSTRAINT "PK_CacheTtlCounterEntryRemovalBatchResponseTime" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CacheTtlCounterEntryRemovalBatchResponseTime_CacheTtlCounter" FOREIGN KEY ("CacheTtlCounterEntryRemovalBatchId") REFERENCES "CacheTtlCounterEntryRemovalBatch" ("Id")
);
COMMENT ON TABLE "CacheTtlCounterEntryRemovalBatchResponseTime" IS 'Timing of each cache operation a counter removal batch performed, by task type.';
```

## CacheTtlCounterEntryRemovalBatchResponseTime indexes

```sql
CREATE INDEX "IX_CacheTtlCounterEntryRemovalBatchResponseTime_CacheTtlCounter" ON "CacheTtlCounterEntryRemovalBatchResponseTime" USING btree ("CacheTtlCounterEntryRemovalBatchId");
```

## CacheTtlCounterEntryRemovalBatchResponseTime relationships

The CacheTtlCounterEntryRemovalBatchResponseTime table joins to these tables:

```text
"CacheTtlCounterEntryRemovalBatchResponseTime"."CacheTtlCounterEntryRemovalBatchId" = "CacheTtlCounterEntryRemovalBatch"."Id" (declared, many to one, "CacheTtlCounterEntryRemovalBatchResponseTime" not readable by dynamic SQL, "CacheTtlCounterEntryRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CacheTtlCounterEntryRemovalBatchResponseTime table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheTtlCounterEntryRemovalBatch["CacheTtlCounterEntryRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CacheTtlCounterEntryRemovalBatchResponseTime["CacheTtlCounterEntryRemovalBatchResponseTime (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CacheTtlCounterEntryRemovalBatchId FK
    }
    CacheTtlCounterEntryRemovalBatchResponseTime }o--|| CacheTtlCounterEntryRemovalBatch : "CacheTtlCounterEntryRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheTtlCounterEntryRemovalBatch", "CacheTtlCounterEntryRemovalBatchResponseTime". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheTtlCounterEntryRemovalBatchResponseTime code

The CacheTtlCounterEntryRemovalBatchResponseTime table is mapped by the class `Jube.Data.Poco.CacheTtlCounterEntryRemovalBatchResponseTime` in `Jube.Data/Poco/CacheTtlCounterEntryRemovalBatchResponseTime.cs`.
