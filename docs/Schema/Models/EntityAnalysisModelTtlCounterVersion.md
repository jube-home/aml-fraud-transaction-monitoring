---
layout: default
title: EntityAnalysisModelTtlCounterVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelTtlCounterVersion

Audit history for EntityAnalysisModelTtlCounter. On update the superseded EntityAnalysisModelTtlCounter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelTtlCounterId points back at the live row. See EntityAnalysisModelTtlCounter for what the columns mean.

The EntityAnalysisModelTtlCounterVersion table is in the Models area of the database schema and has 23 columns.

Dynamic SQL may read the EntityAnalysisModelTtlCounterVersion table.

## EntityAnalysisModelTtlCounterVersion columns

```sql
CREATE TABLE "EntityAnalysisModelTtlCounterVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelTtlCounterId" integer,
    "Name" text,
    "EntityAnalysisModelId" integer,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Version" integer,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "TtlCounterInterval" text,
    "TtlCounterValue" integer,
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "ReportTable" text,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "TtlCounterDataName" text,
    "OnlineAggregation" smallint,
    "EnableLiveForever" smallint,
    "ResolutionInterval" text,
    "TtlCounterDataValue" text,
    "EnableSum" smallint,
    "Description" character varying(500),
    -- The Description the Ttl Counter carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelTtlCounter.
    CONSTRAINT "PK_EntityAnalysisModelTtlCounterVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelTtlCounterVersion" IS 'Audit history for EntityAnalysisModelTtlCounter. On update the superseded EntityAnalysisModelTtlCounter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelTtlCounterId points back at the live row. See EntityAnalysisModelTtlCounter for what the columns mean.';
```

## EntityAnalysisModelTtlCounterVersion indexes

The EntityAnalysisModelTtlCounterVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelTtlCounterVersion relationships

The EntityAnalysisModelTtlCounterVersion table joins to these tables:

```text
"EntityAnalysisModelTtlCounterVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelTtlCounterVersion"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one)
```

The diagram of the EntityAnalysisModelTtlCounterVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelTtlCounter {
        int Id PK
    }
    EntityAnalysisModelTtlCounterVersion {
        int Id PK
        int EntityAnalysisModelTtlCounterId
        int EntityAnalysisModelId
    }
    EntityAnalysisModelTtlCounterVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelTtlCounterVersion }o..o| EntityAnalysisModelTtlCounter : "EntityAnalysisModelTtlCounterId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelTtlCounterVersion code

The EntityAnalysisModelTtlCounterVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelTtlCounterVersion` in `Jube.Data/Poco/EntityAnalysisModelTtlCounterVersion.cs`.
