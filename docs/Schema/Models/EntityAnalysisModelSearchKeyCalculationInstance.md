---
layout: default
title: EntityAnalysisModelSearchKeyCalculationInstance
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSearchKeyCalculationInstance

One background pass over a search key for a model, counting its distinct values and expiring stale cache, which is the work that keeps abstraction rules answerable without scanning the archive.

The EntityAnalysisModelSearchKeyCalculationInstance table is in the Models area of the database schema and has 14 columns.

Dynamic SQL may read the EntityAnalysisModelSearchKeyCalculationInstance table.

## EntityAnalysisModelSearchKeyCalculationInstance columns

```sql
CREATE TABLE "EntityAnalysisModelSearchKeyCalculationInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SearchKey" text,
    -- Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.
    "CreatedDate" timestamp without time zone,
    "Completed" smallint,
    "CompletedDate" timestamp without time zone,
    "Priority" smallint,
    "DistinctValuesCount" integer,
    "DistinctValuesUpdatedDate" timestamp without time zone,
    "DistinctValuesProcessedValuesCount" integer,
    "DistinctValuesProcessedValuesUpdatedDate" timestamp without time zone,
    "DistinctFetchToDate" timestamp without time zone,
    "ExpiredSearchKeyCacheDate" timestamp without time zone,
    "ExpiredSearchKeyCacheCount" integer,
    "EntityAnalysisModelGuid" uuid,
    CONSTRAINT "PK_EntityAnalysisModelSearchKeyCalculationInstance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSearchKeyCalculationInstance" IS 'One background pass over a search key for a model, counting its distinct values and expiring stale cache, which is the work that keeps abstraction rules answerable without scanning the archive.';
```

## EntityAnalysisModelSearchKeyCalculationInstance indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSearchKeyCalculationInstance_EntityAnalys" ON "EntityAnalysisModelSearchKeyCalculationInstance" USING btree ("EntityAnalysisModelGuid");
```

## EntityAnalysisModelSearchKeyCalculationInstance relationships

These tables join to the EntityAnalysisModelSearchKeyCalculationInstance table:

```text
"EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."EntityAnalysisModelSearchKeyCalculationInstanceId" = "EntityAnalysisModelSearchKeyCalculationInstance"."Id" (declared, many to zero or one)
```

The EntityAnalysisModelSearchKeyCalculationInstance table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelSearchKeyCalculationInstance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelSearchKeyCalculationInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelSearchKeyCalculationInstance {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance {
        int EntityAnalysisModelSearchKeyCalculationInstanceId FK
    }
    EntityAnalysisModelSearchKeyCalculationInstance }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance }o--o| EntityAnalysisModelSearchKeyCalculationInstance : "EntityAnalysisModelSearchKeyCalculationInstanceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelSearchKeyCalculationInstance code

The EntityAnalysisModelSearchKeyCalculationInstance table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSearchKeyCalculationInstance` in `Jube.Data/Poco/EntityAnalysisModelSearchKeyCalculationInstance.cs`.
