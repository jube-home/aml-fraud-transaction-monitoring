---
layout: default
title: CacheTtlCounterEntryRemovalBatchEntry
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheTtlCounterEntryRemovalBatchEntry

The individual entries one counter removal batch expired, with the decrement applied and the count that remained.

The CacheTtlCounterEntryRemovalBatchEntry table is in the Cache area of the database schema and has 6 columns.

Dynamic SQL may not read the CacheTtlCounterEntryRemovalBatchEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheTtlCounterEntryRemovalBatchEntry columns

```sql
CREATE TABLE "CacheTtlCounterEntryRemovalBatchEntry" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CacheTtlCounterEntryRemovalBatchId" bigint NOT NULL,
    "Value" text,
    "ReferenceDate" timestamp without time zone,
    "DecrementCount" double precision,
    "RevisedCount" double precision,
    CONSTRAINT "PK_CacheTtlCounterEntryRemovalBatchEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CacheTtlCounterEntryRemovalBatchEntry_CacheTtlCounterEntryRe" FOREIGN KEY ("CacheTtlCounterEntryRemovalBatchId") REFERENCES "CacheTtlCounterEntryRemovalBatch" ("Id")
);
COMMENT ON TABLE "CacheTtlCounterEntryRemovalBatchEntry" IS 'The individual entries one counter removal batch expired, with the decrement applied and the count that remained.';
```

## CacheTtlCounterEntryRemovalBatchEntry indexes

```sql
CREATE INDEX "IX_CacheTtlCounterEntryRemovalBatchEntry_CacheTtlCounterEntryRe" ON "CacheTtlCounterEntryRemovalBatchEntry" USING btree ("CacheTtlCounterEntryRemovalBatchId");
```

## CacheTtlCounterEntryRemovalBatchEntry relationships

The CacheTtlCounterEntryRemovalBatchEntry table joins to these tables:

```text
"CacheTtlCounterEntryRemovalBatchEntry"."CacheTtlCounterEntryRemovalBatchId" = "CacheTtlCounterEntryRemovalBatch"."Id" (declared, many to one, "CacheTtlCounterEntryRemovalBatchEntry" not readable by dynamic SQL, "CacheTtlCounterEntryRemovalBatch" not readable by dynamic SQL)
```

The diagram of the CacheTtlCounterEntryRemovalBatchEntry table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheTtlCounterEntryRemovalBatch["CacheTtlCounterEntryRemovalBatch (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CacheTtlCounterEntryRemovalBatchEntry["CacheTtlCounterEntryRemovalBatchEntry (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CacheTtlCounterEntryRemovalBatchId FK
    }
    CacheTtlCounterEntryRemovalBatchEntry }o--|| CacheTtlCounterEntryRemovalBatch : "CacheTtlCounterEntryRemovalBatchId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheTtlCounterEntryRemovalBatch", "CacheTtlCounterEntryRemovalBatchEntry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheTtlCounterEntryRemovalBatchEntry code

The CacheTtlCounterEntryRemovalBatchEntry table is mapped by the class `Jube.Data.Poco.CacheTtlCounterEntryRemovalBatchEntry` in `Jube.Data/Poco/CacheTtlCounterEntryRemovalBatchEntry.cs`.
