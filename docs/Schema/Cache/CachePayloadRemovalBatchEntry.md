---
layout: default
title: CachePayloadRemovalBatchEntry
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayloadRemovalBatchEntry

The individual entries one payload removal batch expired.

The CachePayloadRemovalBatchEntry table is in the Cache area of the database schema and has 4 columns.

Dynamic SQL may not read the CachePayloadRemovalBatchEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayloadRemovalBatchEntry columns

```sql
CREATE TABLE "CachePayloadRemovalBatchEntry" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CachePayloadRemovalBatchId" bigint NOT NULL,
    "EntityAnalysisModelGuid" uuid,
    "ReferenceDate" timestamp without time zone,
    CONSTRAINT "PK_CachePayloadRemovalBatchEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CachePayloadRemovalBatchEntry_CachePayloadRemovalBatchId_Cac" FOREIGN KEY ("CachePayloadRemovalBatchId") REFERENCES "CachePayloadRemovalBatch" ("Id")
);
COMMENT ON TABLE "CachePayloadRemovalBatchEntry" IS 'The individual entries one payload removal batch expired.';
```

## CachePayloadRemovalBatchEntry indexes

```sql
CREATE INDEX "IX_CachePayloadRemovalBatchEntry_CachePayloadRemovalBatchId" ON "CachePayloadRemovalBatchEntry" USING btree ("CachePayloadRemovalBatchId");
```

## CachePayloadRemovalBatchEntry relationships

The CachePayloadRemovalBatchEntry table joins to these tables:

```text
"CachePayloadRemovalBatchEntry"."CachePayloadRemovalBatchId" = "CachePayloadRemovalBatch"."Id" (declared, many to one, "CachePayloadRemovalBatchEntry" not readable by dynamic SQL, "CachePayloadRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CachePayloadRemovalBatchEntry table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayloadRemovalBatch["CachePayloadRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CachePayloadRemovalBatchEntry["CachePayloadRemovalBatchEntry (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CachePayloadRemovalBatchId FK
    }
    CachePayloadRemovalBatchEntry }o--|| CachePayloadRemovalBatch : "CachePayloadRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayloadRemovalBatch", "CachePayloadRemovalBatchEntry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayloadRemovalBatchEntry code

The CachePayloadRemovalBatchEntry table is mapped by the class `Jube.Data.Poco.CachePayloadRemovalBatchEntry` in `Jube.Data/Poco/CachePayloadRemovalBatchEntry.cs`.
