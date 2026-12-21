---
layout: default
title: EntityAnalysisModelInlineFunction
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelInlineFunction

A function script evaluated during invocation, producing a named, typed value rules may predicate on, optionally encrypted at rest.

The EntityAnalysisModelInlineFunction table is in the Models area of the database schema and has 24 columns.

Dynamic SQL may read the EntityAnalysisModelInlineFunction table.

## EntityAnalysisModelInlineFunction columns

```sql
CREATE TABLE "EntityAnalysisModelInlineFunction" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Compiled" smallint,
    "CompileError" text,
    "EncryptionId" smallint,
    -- Field level encryption applied before the value is stored and archived. 0=None, 1=Deterministic (equal plaintexts encrypt alike, so the value stays searchable and groupable), 2=Random (not searchable). NULL behaves as 0.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Inline Function is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelInlineFunction" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineFunction_EntityAnalysisModelId_Enti" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineFunction_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelInlineFunction" IS 'A function script evaluated during invocation, producing a named, typed value rules may predicate on, optionally encrypted at rest.';
```

## EntityAnalysisModelInlineFunction indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelInlineFunction_EntityAnalysisModelId_Dele" ON "EntityAnalysisModelInlineFunction" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelInlineFunction_Guid" ON "EntityAnalysisModelInlineFunction" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelInlineFunction_ImportId" ON "EntityAnalysisModelInlineFunction" USING btree ("ImportId");
```

## EntityAnalysisModelInlineFunction relationships

The EntityAnalysisModelInlineFunction table joins to these tables:

```text
"EntityAnalysisModelInlineFunction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineFunction"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelInlineFunction table:

```text
"EntityAnalysisModelInlineFunctionVersion"."EntityAnalysisModelInlineFunctionId" = "EntityAnalysisModelInlineFunction"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelInlineFunction table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelInlineFunction {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelInlineFunctionVersion {
        int EntityAnalysisModelInlineFunctionId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelInlineFunction }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelInlineFunction }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelInlineFunctionVersion }o--o| EntityAnalysisModelInlineFunction : "EntityAnalysisModelInlineFunctionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelInlineFunction code

The EntityAnalysisModelInlineFunction table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelInlineFunction` in `Jube.Data/Poco/EntityAnalysisModelInlineFunction.cs`.
