---
layout: default
title: CacheTtlCounterEntryRemovalBatch
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheTtlCounterEntryRemovalBatch

One run of the background job that ages out time to live counter entries, recording what it found and when it finished.

The CacheTtlCounterEntryRemovalBatch table is in the Cache area of the database schema and has 8 columns.

Dynamic SQL may not read the CacheTtlCounterEntryRemovalBatch table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheTtlCounterEntryRemovalBatch columns

```sql
CREATE TABLE "CacheTtlCounterEntryRemovalBatch" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelTtlCounterGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    "ExpiredHashSetCount" integer NOT NULL,
    "FirstExpiredHashSetReferenceDate" timestamp without time zone,
    "LastExpiredHashSetReferenceDate" timestamp without time zone,
    "FinishedDate" timestamp without time zone,
    CONSTRAINT "PK_CacheTtlCounterEntryRemovalBatch" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CacheTtlCounterEntryRemovalBatch" IS 'One run of the background job that ages out time to live counter entries, recording what it found and when it finished.';
```

## CacheTtlCounterEntryRemovalBatch indexes

```sql
CREATE INDEX "IX_CacheTtlCounterEntryRemovalBatch_CreatedDate" ON "CacheTtlCounterEntryRemovalBatch" USING btree ("CreatedDate");
CREATE INDEX "IX_CacheTtlCounterEntryRemovalBatch_EntityAnalysisModelTtlCount" ON "CacheTtlCounterEntryRemovalBatch" USING btree ("EntityAnalysisModelTtlCounterGuid");
```

## CacheTtlCounterEntryRemovalBatch relationships

These tables join to the CacheTtlCounterEntryRemovalBatch table:

```text
"CacheTtlCounterEntryRemovalBatchEntry"."CacheTtlCounterEntryRemovalBatchId" = "CacheTtlCounterEntryRemovalBatch"."Id" (declared, many to one, "CacheTtlCounterEntryRemovalBatchEntry" not readable by dynamic SQL, "CacheTtlCounterEntryRemovalBatch" not readable by dynamic SQL)
"CacheTtlCounterEntryRemovalBatchResponseTime"."CacheTtlCounterEntryRemovalBatchId" = "CacheTtlCounterEntryRemovalBatch"."Id" (declared, many to one, "CacheTtlCounterEntryRemovalBatchResponseTime" not readable by dynamic SQL, "CacheTtlCounterEntryRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CacheTtlCounterEntryRemovalBatch table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheTtlCounterEntryRemovalBatch["CacheTtlCounterEntryRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CacheTtlCounterEntryRemovalBatchEntry["CacheTtlCounterEntryRemovalBatchEntry (not readable by dynamic SQL)"] {
        bigint CacheTtlCounterEntryRemovalBatchId FK
    }
    CacheTtlCounterEntryRemovalBatchResponseTime["CacheTtlCounterEntryRemovalBatchResponseTime (not readable by dynamic SQL)"] {
        bigint CacheTtlCounterEntryRemovalBatchId FK
    }
    CacheTtlCounterEntryRemovalBatchEntry }o--|| CacheTtlCounterEntryRemovalBatch : "CacheTtlCounterEntryRemovalBatchId = Id, declared, not readable by dynamic SQL"
    CacheTtlCounterEntryRemovalBatchResponseTime }o--|| CacheTtlCounterEntryRemovalBatch : "CacheTtlCounterEntryRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheTtlCounterEntryRemovalBatch", "CacheTtlCounterEntryRemovalBatchEntry", "CacheTtlCounterEntryRemovalBatchResponseTime". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheTtlCounterEntryRemovalBatch code

The CacheTtlCounterEntryRemovalBatch table is mapped by the class `Jube.Data.Poco.CacheTtlCounterEntryRemovalBatch` in `Jube.Data/Poco/CacheTtlCounterEntryRemovalBatch.cs`.
