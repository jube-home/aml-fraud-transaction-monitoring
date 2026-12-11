---
layout: default
title: EntityAnalysisModelAbstractionCalculation
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelAbstractionCalculation

A calculation over abstraction values, written as a function script, producing a further named value rules may predicate on.

The EntityAnalysisModelAbstractionCalculation table is in the Models area of the database schema and has 22 columns.

Dynamic SQL may read the EntityAnalysisModelAbstractionCalculation table.

## EntityAnalysisModelAbstractionCalculation columns

```sql
CREATE TABLE "EntityAnalysisModelAbstractionCalculation" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Compiled" smallint,
    "CompileError" text,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Abstraction Calculation is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelAbstractionCalculation" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelAbstractionCalculation_EntityAnalysisMode" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelAbstractionCalculation_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelAbstractionCalculation" IS 'A calculation over abstraction values, written as a function script, producing a further named value rules may predicate on.';
```

## EntityAnalysisModelAbstractionCalculation indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelAbstractionCalculation_EntityAnalysisMode" ON "EntityAnalysisModelAbstractionCalculation" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelAbstractionCalculation_Guid" ON "EntityAnalysisModelAbstractionCalculation" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelAbstractionCalculation_ImportId" ON "EntityAnalysisModelAbstractionCalculation" USING btree ("ImportId");
```

## EntityAnalysisModelAbstractionCalculation relationships

The EntityAnalysisModelAbstractionCalculation table joins to these tables:

```text
"EntityAnalysisModelAbstractionCalculation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionCalculation"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelAbstractionCalculation table:

```text
"EntityAnalysisModelAbstractionCalculationVersion"."EntityAnalysisModelAbstractionCalculationId" = "EntityAnalysisModelAbstractionCalculation"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelAbstractionCalculation table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelAbstractionCalculation {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelAbstractionCalculationVersion {
        int EntityAnalysisModelAbstractionCalculationId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelAbstractionCalculation }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelAbstractionCalculation }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelAbstractionCalculationVersion }o--o| EntityAnalysisModelAbstractionCalculation : "EntityAnalysisModelAbstractionCalculationId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelAbstractionCalculation code

The EntityAnalysisModelAbstractionCalculation table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelAbstractionCalculation` in `Jube.Data/Poco/EntityAnalysisModelAbstractionCalculation.cs`.
