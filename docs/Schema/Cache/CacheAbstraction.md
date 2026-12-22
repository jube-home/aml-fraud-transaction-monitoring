---
layout: default
title: CacheAbstraction
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheAbstraction

Postgres backed store for abstraction values keyed by search key and value, used where Redis is not the cache. Equivalent to the Redis abstraction cache rather than an addition to it.

The CacheAbstraction table is in the Cache area of the database schema and has 8 columns.

Dynamic SQL may not read the CacheAbstraction table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheAbstraction columns

```sql
CREATE TABLE "CacheAbstraction" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "SearchKey" text,
    -- Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.
    "SearchValue" text,
    "Name" text,
    "Value" double precision,
    "CreatedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CacheAbstraction" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CacheAbstraction" IS 'Postgres backed store for abstraction values keyed by search key and value, used where Redis is not the cache. Equivalent to the Redis abstraction cache rather than an addition to it.';
```

## CacheAbstraction indexes

```sql
CREATE INDEX "IX_CacheAbstraction_EntityAnalysisModelId_CreatedDate" ON "CacheAbstraction" USING btree ("EntityAnalysisModelId", "CreatedDate");
CREATE INDEX "IX_CacheAbstraction_EntityAnalysisModelId_SearchKey_SearchValue" ON "CacheAbstraction" USING btree ("EntityAnalysisModelId", "SearchKey", "SearchValue", "Name") INCLUDE ("Value", "Id");
```

## CacheAbstraction relationships

The CacheAbstraction table joins to these tables:

```text
"CacheAbstraction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheAbstraction" not readable by dynamic SQL)
```

The diagram of the CacheAbstraction table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheAbstraction["CacheAbstraction (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    CacheAbstraction }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheAbstraction". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheAbstraction code

The CacheAbstraction table is mapped by the class `Jube.Data.Poco.CacheAbstraction` in `Jube.Data/Poco/CacheAbstraction.cs`.
