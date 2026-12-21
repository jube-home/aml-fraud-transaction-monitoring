---
layout: default
title: CachePayloadLatest
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayloadLatest

The most recent payload per entry key value for a model, which is what a rule reads when it needs only the latest state of an entity rather than its history.

The CachePayloadLatest table is in the Cache area of the database schema and has 9 columns.

Dynamic SQL may not read the CachePayloadLatest table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayloadLatest columns

```sql
CREATE TABLE "CachePayloadLatest" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "Json" jsonb,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "EntryKey" text,
    "EntryKeyValue" text,
    "ReferenceDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    "Counter" bigint,
    CONSTRAINT "PK_CachePayloadLatest" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CachePayloadLatest" IS 'The most recent payload per entry key value for a model, which is what a rule reads when it needs only the latest state of an entity rather than its history.';
```

## CachePayloadLatest indexes

```sql
CREATE UNIQUE INDEX "IX_CachePayloadLatest_EntityAnalysisModelId_EntryKey_EntryKeyVa" ON "CachePayloadLatest" USING btree ("EntityAnalysisModelId", "EntryKey", "EntryKeyValue");
CREATE INDEX "IX_CachePayloadLatest_EntityAnalysisModelId_EntryKey_UpdatedDat" ON "CachePayloadLatest" USING btree ("EntityAnalysisModelId", "EntryKey", "UpdatedDate" DESC);
```

## CachePayloadLatest relationships

The CachePayloadLatest table joins to these tables:

```text
"CachePayloadLatest"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayloadLatest" not readable by dynamic SQL)
```

The diagram of the CachePayloadLatest table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayloadLatest["CachePayloadLatest (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    CachePayloadLatest }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayloadLatest". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayloadLatest code

The CachePayloadLatest table is mapped by the class `Jube.Data.Poco.CachePayloadLatest` in `Jube.Data/Poco/CachePayloadLatest.cs`.
