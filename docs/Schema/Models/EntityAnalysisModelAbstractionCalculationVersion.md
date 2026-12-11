---
layout: default
title: EntityAnalysisModelAbstractionCalculationVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelAbstractionCalculationVersion

Audit history for EntityAnalysisModelAbstractionCalculation. On update the superseded EntityAnalysisModelAbstractionCalculation row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelAbstractionCalculationId points back at the live row. See EntityAnalysisModelAbstractionCalculation for what the columns mean.

The EntityAnalysisModelAbstractionCalculationVersion table is in the Models area of the database schema and has 20 columns.

Dynamic SQL may read the EntityAnalysisModelAbstractionCalculationVersion table.

## EntityAnalysisModelAbstractionCalculationVersion columns

```sql
CREATE TABLE "EntityAnalysisModelAbstractionCalculationVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelAbstractionCalculationId" integer,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "InheritedId" integer,
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "ReportTable" smallint,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "FunctionScript" text,
    "Guid" uuid,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Description" character varying(500),
    -- The Description the Abstraction Calculation carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelAbstractionCalculation.
    CONSTRAINT "PK_EntityAnalysisModelAbstractionCalculationVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelAbstractionCalculationVersion_EntityAnaly" FOREIGN KEY ("EntityAnalysisModelAbstractionCalculationId") REFERENCES "EntityAnalysisModelAbstractionCalculation" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelAbstractionCalculationVersion" IS 'Audit history for EntityAnalysisModelAbstractionCalculation. On update the superseded EntityAnalysisModelAbstractionCalculation row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelAbstractionCalculationId points back at the live row. See EntityAnalysisModelAbstractionCalculation for what the columns mean.';
```

## EntityAnalysisModelAbstractionCalculationVersion indexes

The EntityAnalysisModelAbstractionCalculationVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelAbstractionCalculationVersion relationships

The EntityAnalysisModelAbstractionCalculationVersion table joins to these tables:

```text
"EntityAnalysisModelAbstractionCalculationVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelAbstractionCalculationVersion"."EntityAnalysisModelAbstractionCalculationId" = "EntityAnalysisModelAbstractionCalculation"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelAbstractionCalculationVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelAbstractionCalculation {
        int Id PK
    }
    EntityAnalysisModelAbstractionCalculationVersion {
        int Id PK
        int EntityAnalysisModelAbstractionCalculationId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelAbstractionCalculationVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelAbstractionCalculationVersion }o--o| EntityAnalysisModelAbstractionCalculation : "EntityAnalysisModelAbstractionCalculationId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelAbstractionCalculationVersion code

The EntityAnalysisModelAbstractionCalculationVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelAbstractionCalculationVersion` in `Jube.Data/Poco/EntityAnalysisModelAbstractionCalculationVersion.cs`.
