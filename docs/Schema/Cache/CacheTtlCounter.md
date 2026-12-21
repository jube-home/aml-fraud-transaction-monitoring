---
layout: default
title: CacheTtlCounter
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheTtlCounter

The current value of each time to live counter for a model, keyed by the counter definition and the data value it counts for.

The CacheTtlCounter table is in the Cache area of the database schema and has 8 columns.

Dynamic SQL may not read the CacheTtlCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheTtlCounter columns

```sql
CREATE TABLE "CacheTtlCounter" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "DataName" text,
    "DataValue" text,
    "EntityAnalysisModelTtlCounterId" integer,
    "Value" integer,
    "UpdatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    CONSTRAINT "PK_CacheTtlCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CacheTtlCounter" IS 'The current value of each time to live counter for a model, keyed by the counter definition and the data value it counts for.';
```

## CacheTtlCounter indexes

```sql
CREATE INDEX "IX_Truncated_CacheTtlCounter_Access_Processing_ReferenceDate" ON "CacheTtlCounter" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "ReferenceDate" DESC);
CREATE UNIQUE INDEX "IX_Truncated_CacheTtlCounter_Access_Realtime" ON "CacheTtlCounter" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "DataValue") INCLUDE ("Value");
```

## CacheTtlCounter relationships

The CacheTtlCounter table joins to these tables:

```text
"CacheTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounter"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
```

The diagram of the CacheTtlCounter table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheTtlCounter["CacheTtlCounter (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint EntityAnalysisModelId
        int EntityAnalysisModelTtlCounterId
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelTtlCounter {
        int Id PK
    }
    CacheTtlCounter }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    CacheTtlCounter }o..o| EntityAnalysisModelTtlCounter : "EntityAnalysisModelTtlCounterId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheTtlCounter". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheTtlCounter code

The CacheTtlCounter table is mapped by the class `Jube.Data.Poco.CacheTtlCounter` in `Jube.Data/Poco/CacheTtlCounter.cs`.
