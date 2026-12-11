---
layout: default
title: CachePayload
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CachePayload

Postgres backed store of recent request payloads keyed by model and entry, used where Redis is not the cache and read when a rule needs history for the same entity.

The CachePayload table is in the Cache area of the database schema and has 7 columns.

Dynamic SQL may not read the CachePayload table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CachePayload columns

```sql
CREATE TABLE "CachePayload" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "Json" jsonb,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "ReferenceDate" timestamp without time zone,
    "CreatedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    CONSTRAINT "PK_CachePayload" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CachePayload" IS 'Postgres backed store of recent request payloads keyed by model and entry, used where Redis is not the cache and read when a rule needs history for the same entity.';
```

## CachePayload indexes

```sql
CREATE INDEX "IX_CachePayload_EntityAnalysisModelId_CreatedDate" ON "CachePayload" USING btree ("EntityAnalysisModelId", "CreatedDate" DESC);
CREATE UNIQUE INDEX "IX_CachePayload_EntityAnalysisModelInstanceEntryGuid" ON "CachePayload" USING btree ("EntityAnalysisModelInstanceEntryGuid");
```

## CachePayload relationships

The CachePayload table joins to these tables:

```text
"CachePayload"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayload" not readable by dynamic SQL)
```

The diagram of the CachePayload table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CachePayload["CachePayload (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    CachePayload }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CachePayload". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CachePayload code

The CachePayload table is mapped by the class `Jube.Data.Poco.CachePayload` in `Jube.Data/Poco/CachePayload.cs`.
