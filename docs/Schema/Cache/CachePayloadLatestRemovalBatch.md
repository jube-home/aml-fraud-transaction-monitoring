---
layout: default
title: CachePayloadLatestRemovalBatch
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayloadLatestRemovalBatch

One run of the background job that expires latest payload entries for a model, recording what the run found and when it finished.

The CachePayloadLatestRemovalBatch table is in the Cache area of the database schema and has 9 columns.

Dynamic SQL may not read the CachePayloadLatestRemovalBatch table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayloadLatestRemovalBatch columns

```sql
CREATE TABLE "CachePayloadLatestRemovalBatch" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid NOT NULL,
    "CreatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    "Key" text,
    "ExpiredSortedSetCount" integer NOT NULL,
    "FirstExpiredSortedSetReferenceDate" timestamp without time zone,
    "LastExpiredSortedSetReferenceDate" timestamp without time zone,
    "FinishedDate" timestamp without time zone,
    CONSTRAINT "PK_CachePayloadLatestRemovalBatch" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CachePayloadLatestRemovalBatch" IS 'One run of the background job that expires latest payload entries for a model, recording what the run found and when it finished.';
```

## CachePayloadLatestRemovalBatch indexes

```sql
CREATE INDEX "IX_CachePayloadLatestRemovalBatch_CreatedDate" ON "CachePayloadLatestRemovalBatch" USING btree ("CreatedDate");
CREATE INDEX "IX_CachePayloadLatestRemovalBatch_EntityAnalysisModelGuid" ON "CachePayloadLatestRemovalBatch" USING btree ("EntityAnalysisModelGuid");
```

## CachePayloadLatestRemovalBatch relationships

These tables join to the CachePayloadLatestRemovalBatch table:

```text
"CachePayloadLatestRemovalBatchEntry"."CachePayloadLatestRemovalBatchId" = "CachePayloadLatestRemovalBatch"."Id" (declared, many to one, "CachePayloadLatestRemovalBatchEntry" not readable by dynamic SQL, "CachePayloadLatestRemovalBatch" not readable by dynamic SQL)
"CachePayloadLatestRemovalBatchResponseTime"."CachePayloadLatestRemovalBatchId" = "CachePayloadLatestRemovalBatch"."Id" (declared, many to one, "CachePayloadLatestRemovalBatchResponseTime" not readable by dynamic SQL, "CachePayloadLatestRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CachePayloadLatestRemovalBatch table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayloadLatestRemovalBatch["CachePayloadLatestRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CachePayloadLatestRemovalBatchEntry["CachePayloadLatestRemovalBatchEntry (not readable by dynamic SQL)"] {
        bigint CachePayloadLatestRemovalBatchId FK
    }
    CachePayloadLatestRemovalBatchResponseTime["CachePayloadLatestRemovalBatchResponseTime (not readable by dynamic SQL)"] {
        bigint CachePayloadLatestRemovalBatchId FK
    }
    CachePayloadLatestRemovalBatchEntry }o--|| CachePayloadLatestRemovalBatch : "CachePayloadLatestRemovalBatchId = Id, declared, not readable by dynamic SQL"
    CachePayloadLatestRemovalBatchResponseTime }o--|| CachePayloadLatestRemovalBatch : "CachePayloadLatestRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayloadLatestRemovalBatch", "CachePayloadLatestRemovalBatchEntry", "CachePayloadLatestRemovalBatchResponseTime". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayloadLatestRemovalBatch code

The CachePayloadLatestRemovalBatch table is mapped by the class `Jube.Data.Poco.CachePayloadLatestRemovalBatch` in `Jube.Data/Poco/CachePayloadLatestRemovalBatch.cs`.
