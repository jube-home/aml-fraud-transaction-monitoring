---
layout: default
title: CacheTtlCounterEntry
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheTtlCounterEntry

The individual dated entries behind a time to live counter, which is what allows the counter to be decremented as entries age out rather than recalculated.

The CacheTtlCounterEntry table is in the Cache area of the database schema and has 9 columns.

Dynamic SQL may not read the CacheTtlCounterEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheTtlCounterEntry columns

```sql
CREATE TABLE "CacheTtlCounterEntry" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "DataName" text,
    "DataValue" text,
    "EntityAnalysisModelTtlCounterId" integer,
    "CreatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    "Value" integer NOT NULL,
    "UpdatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CacheTtlCounterEntry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CacheTtlCounterEntry" IS 'The individual dated entries behind a time to live counter, which is what allows the counter to be decremented as entries age out rather than recalculated.';
```

## CacheTtlCounterEntry indexes

```sql
CREATE INDEX "IX_CacheTtlCounterEntry_Truncated_CreatedDate" ON "CacheTtlCounterEntry" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "CreatedDate");
CREATE INDEX "IX_CacheTtlCounterEntry_Truncated_ReferenceDate" ON "CacheTtlCounterEntry" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "ReferenceDate");
CREATE UNIQUE INDEX "IX_CacheTtlCounterEntry_Truncated_ReferenceDate_Value" ON "CacheTtlCounterEntry" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelTtlCounterId", "DataName", "DataValue", "ReferenceDate") INCLUDE ("Value");
```

## CacheTtlCounterEntry relationships

The CacheTtlCounterEntry table joins to these tables:

```text
"CacheTtlCounterEntry"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
```

The diagram of the CacheTtlCounterEntry table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheTtlCounterEntry["CacheTtlCounterEntry (not readable by dynamic SQL)"] {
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
    CacheTtlCounterEntry }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    CacheTtlCounterEntry }o..o| EntityAnalysisModelTtlCounter : "EntityAnalysisModelTtlCounterId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheTtlCounterEntry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheTtlCounterEntry code

The CacheTtlCounterEntry table is mapped by the class `Jube.Data.Poco.CacheTtlCounterEntry` in `Jube.Data/Poco/CacheTtlCounterEntry.cs`.
