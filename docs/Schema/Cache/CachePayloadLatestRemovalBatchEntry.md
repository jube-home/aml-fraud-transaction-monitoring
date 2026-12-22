---
layout: default
title: CachePayloadLatestRemovalBatchEntry
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayloadLatestRemovalBatchEntry

The individual entries one latest payload removal batch expired.

The CachePayloadLatestRemovalBatchEntry table is in the Cache area of the database schema and has 4 columns.

Dynamic SQL may not read the CachePayloadLatestRemovalBatchEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayloadLatestRemovalBatchEntry columns

```sql
CREATE TABLE "CachePayloadLatestRemovalBatchEntry" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CachePayloadLatestRemovalBatchId" bigint NOT NULL,
    "Value" text,
    "ReferenceDate" timestamp without time zone,
    CONSTRAINT "PK_CachePayloadLatestRemovalBatchEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CachePayloadLatestRemovalBatchEntry_CachePayloadLatestRemova" FOREIGN KEY ("CachePayloadLatestRemovalBatchId") REFERENCES "CachePayloadLatestRemovalBatch" ("Id")
);
COMMENT ON TABLE "CachePayloadLatestRemovalBatchEntry" IS 'The individual entries one latest payload removal batch expired.';
```

## CachePayloadLatestRemovalBatchEntry indexes

```sql
CREATE INDEX "IX_CachePayloadLatestRemovalBatchEntry_CachePayloadLatestRemova" ON "CachePayloadLatestRemovalBatchEntry" USING btree ("CachePayloadLatestRemovalBatchId");
```

## CachePayloadLatestRemovalBatchEntry relationships

The CachePayloadLatestRemovalBatchEntry table joins to these tables:

```text
"CachePayloadLatestRemovalBatchEntry"."CachePayloadLatestRemovalBatchId" = "CachePayloadLatestRemovalBatch"."Id" (declared, many to one, "CachePayloadLatestRemovalBatchEntry" not readable by dynamic SQL, "CachePayloadLatestRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CachePayloadLatestRemovalBatchEntry table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayloadLatestRemovalBatch["CachePayloadLatestRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CachePayloadLatestRemovalBatchEntry["CachePayloadLatestRemovalBatchEntry (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CachePayloadLatestRemovalBatchId FK
    }
    CachePayloadLatestRemovalBatchEntry }o--|| CachePayloadLatestRemovalBatch : "CachePayloadLatestRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayloadLatestRemovalBatch", "CachePayloadLatestRemovalBatchEntry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayloadLatestRemovalBatchEntry code

The CachePayloadLatestRemovalBatchEntry table is mapped by the class `Jube.Data.Poco.CachePayloadLatestRemovalBatchEntry` in `Jube.Data/Poco/CachePayloadLatestRemovalBatchEntry.cs`.
