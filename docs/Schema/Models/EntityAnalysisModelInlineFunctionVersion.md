---
layout: default
title: EntityAnalysisModelInlineFunctionVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelInlineFunctionVersion

Audit history for EntityAnalysisModelInlineFunction. On update the superseded EntityAnalysisModelInlineFunction row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelInlineFunctionId points back at the live row. See EntityAnalysisModelInlineFunction for what the columns mean.

The EntityAnalysisModelInlineFunctionVersion table is in the Models area of the database schema and has 22 columns.

Dynamic SQL may read the EntityAnalysisModelInlineFunctionVersion table.

## EntityAnalysisModelInlineFunctionVersion columns

```sql
CREATE TABLE "EntityAnalysisModelInlineFunctionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelInlineFunctionId" integer,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "FunctionScript" text,
    "ReturnDataTypeId" integer,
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
    "Guid" uuid,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "EncryptionId" smallint,
    -- Field level encryption applied before the value is stored and archived. 0=None, 1=Deterministic (equal plaintexts encrypt alike, so the value stays searchable and groupable), 2=Random (not searchable). NULL behaves as 0.
    "Description" character varying(500),
    -- The Description the Inline Function carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelInlineFunction.
    CONSTRAINT "PK_EntityAnalysisModelInlineFunctionVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineFunctionVersion_EntityAnalysisModel" FOREIGN KEY ("EntityAnalysisModelInlineFunctionId") REFERENCES "EntityAnalysisModelInlineFunction" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelInlineFunctionVersion" IS 'Audit history for EntityAnalysisModelInlineFunction. On update the superseded EntityAnalysisModelInlineFunction row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelInlineFunctionId points back at the live row. See EntityAnalysisModelInlineFunction for what the columns mean.';
```

## EntityAnalysisModelInlineFunctionVersion indexes

The EntityAnalysisModelInlineFunctionVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelInlineFunctionVersion relationships

The EntityAnalysisModelInlineFunctionVersion table joins to these tables:

```text
"EntityAnalysisModelInlineFunctionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineFunctionVersion"."EntityAnalysisModelInlineFunctionId" = "EntityAnalysisModelInlineFunction"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelInlineFunctionVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelInlineFunction {
        int Id PK
    }
    EntityAnalysisModelInlineFunctionVersion {
        int Id PK
        int EntityAnalysisModelInlineFunctionId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelInlineFunctionVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelInlineFunctionVersion }o--o| EntityAnalysisModelInlineFunction : "EntityAnalysisModelInlineFunctionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelInlineFunctionVersion code

The EntityAnalysisModelInlineFunctionVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelInlineFunctionVersion` in `Jube.Data/Poco/EntityAnalysisModelInlineFunctionVersion.cs`.
