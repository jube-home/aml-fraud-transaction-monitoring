---
layout: default
title: CachePayloadRemovalBatch
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayloadRemovalBatch

One run of the background job that expires payload history for a model, recording what the run found and when it finished.

The CachePayloadRemovalBatch table is in the Cache area of the database schema and has 8 columns.

Dynamic SQL may not read the CachePayloadRemovalBatch table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayloadRemovalBatch columns

```sql
CREATE TABLE "CachePayloadRemovalBatch" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid NOT NULL,
    "CreatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    "ExpiredSortedSetCount" integer NOT NULL,
    "FirstExpiredSortedSetReferenceDate" timestamp without time zone,
    "LastExpiredSortedSetReferenceDate" timestamp without time zone,
    "FinishedDate" timestamp without time zone,
    CONSTRAINT "PK_CachePayloadRemovalBatch" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CachePayloadRemovalBatch" IS 'One run of the background job that expires payload history for a model, recording what the run found and when it finished.';
```

## CachePayloadRemovalBatch indexes

```sql
CREATE INDEX "IX_CachePayloadRemovalBatch_CreatedDate" ON "CachePayloadRemovalBatch" USING btree ("CreatedDate");
CREATE INDEX "IX_CachePayloadRemovalBatch_EntityAnalysisModelGuid" ON "CachePayloadRemovalBatch" USING btree ("EntityAnalysisModelGuid");
```

## CachePayloadRemovalBatch relationships

These tables join to the CachePayloadRemovalBatch table:

```text
"CachePayloadRemovalBatchEntry"."CachePayloadRemovalBatchId" = "CachePayloadRemovalBatch"."Id" (declared, many to one, "CachePayloadRemovalBatchEntry" not readable by dynamic SQL, "CachePayloadRemovalBatch" not readable by dynamic SQL)
"CachePayloadRemovalBatchResponseTime"."CachePayloadRemovalBatchId" = "CachePayloadRemovalBatch"."Id" (declared, many to one, "CachePayloadRemovalBatchResponseTime" not readable by dynamic SQL, "CachePayloadRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CachePayloadRemovalBatch table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayloadRemovalBatch["CachePayloadRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CachePayloadRemovalBatchEntry["CachePayloadRemovalBatchEntry (not readable by dynamic SQL)"] {
        bigint CachePayloadRemovalBatchId FK
    }
    CachePayloadRemovalBatchResponseTime["CachePayloadRemovalBatchResponseTime (not readable by dynamic SQL)"] {
        bigint CachePayloadRemovalBatchId FK
    }
    CachePayloadRemovalBatchEntry }o--|| CachePayloadRemovalBatch : "CachePayloadRemovalBatchId = Id, declared, not readable by dynamic SQL"
    CachePayloadRemovalBatchResponseTime }o--|| CachePayloadRemovalBatch : "CachePayloadRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayloadRemovalBatch", "CachePayloadRemovalBatchEntry", "CachePayloadRemovalBatchResponseTime". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayloadRemovalBatch code

The CachePayloadRemovalBatch table is mapped by the class `Jube.Data.Poco.CachePayloadRemovalBatch` in `Jube.Data/Poco/CachePayloadRemovalBatch.cs`.
