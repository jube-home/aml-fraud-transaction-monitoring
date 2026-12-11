---
layout: default
title: EntityAnalysisModelReprocessingRule
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelReprocessingRule

A rule selecting archived transactions to be put back through the model, with the sample and the interval it reaches over.

The EntityAnalysisModelReprocessingRule table is in the Models area of the database schema and has 21 columns.

Dynamic SQL may read the EntityAnalysisModelReprocessingRule table.

## EntityAnalysisModelReprocessingRule columns

```sql
CREATE TABLE "EntityAnalysisModelReprocessingRule" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Priority" double precision,
    "BuilderRuleScript" text,
    "Json" jsonb,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "Version" smallint,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "InheritedId" integer,
    "DeletedDate" timestamp without time zone,
    "ReprocessingSample" double precision,
    "CoderRuleScript" text,
    "RuleScriptTypeId" smallint,
    "ReprocessingValue" integer,
    "ReprocessingInterval" text,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Reprocessing Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelReprocessingRule" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelReprocessingRule_EntityAnalysisModelId_En" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelReprocessingRule" IS 'A rule selecting archived transactions to be put back through the model, with the sample and the interval it reaches over.';
```

## EntityAnalysisModelReprocessingRule indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelReprocessingRule_EntityAnalysisModelId_De" ON "EntityAnalysisModelReprocessingRule" USING btree ("EntityAnalysisModelId", "Deleted");
```

## EntityAnalysisModelReprocessingRule relationships

The EntityAnalysisModelReprocessingRule table joins to these tables:

```text
"EntityAnalysisModelReprocessingRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelReprocessingRule table:

```text
"EntityAnalysisModelReprocessingRuleInstance"."EntityAnalysisModelReprocessingRuleId" = "EntityAnalysisModelReprocessingRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelReprocessingRule table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelReprocessingRule {
        int Id PK
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModelReprocessingRuleInstance {
        int EntityAnalysisModelReprocessingRuleId FK
    }
    EntityAnalysisModelReprocessingRule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelReprocessingRuleInstance }o--o| EntityAnalysisModelReprocessingRule : "EntityAnalysisModelReprocessingRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelReprocessingRule code

The EntityAnalysisModelReprocessingRule table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelReprocessingRule` in `Jube.Data/Poco/EntityAnalysisModelReprocessingRule.cs`.
