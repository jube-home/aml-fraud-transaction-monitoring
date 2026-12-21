---
layout: default
title: EntityAnalysisModelGatewayRule
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelGatewayRule

A gateway rule: evaluated before the model does any work, to decide whether this transaction is processed at all and at what maximum elevation. The cheapest place to stop traffic.

The EntityAnalysisModelGatewayRule table is in the Models area of the database schema and has 29 columns.

Dynamic SQL may read the EntityAnalysisModelGatewayRule table.

## EntityAnalysisModelGatewayRule columns

EntityAnalysisModelGatewayRule: columns 1 to 15 of 29.

```sql
CREATE TABLE "EntityAnalysisModelGatewayRule" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "Priority" double precision,
    "BuilderRuleScript" text,
    "Json" jsonb,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "MaxResponseElevation" double precision,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Version" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "InheritedId" integer,
    "DeletedDate" timestamp without time zone
);
COMMENT ON TABLE "EntityAnalysisModelGatewayRule" IS 'A gateway rule: evaluated before the model does any work, to decide whether this transaction is processed at all and at what maximum elevation. The cheapest place to stop traffic.';
```

EntityAnalysisModelGatewayRule: columns 16 to 29 of 29.

```sql
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "Locked" smallint;
-- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "ActivationCounter" bigint;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "ActivationCounterDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "CoderRuleScript" text;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "RuleScriptTypeId" smallint;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "GatewaySample" double precision;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "EvaluationCounter" bigint;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "Compiled" smallint;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "CompileError" text;
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Gateway Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

EntityAnalysisModelGatewayRule: constraints.

```sql
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD CONSTRAINT "PK_EntityAnalysisModelGatewayRule" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD CONSTRAINT "FK_EntityAnalysisModelGatewayRule_EntityAnalysisModelId_EntityA" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelGatewayRule" ADD CONSTRAINT "FK_EntityAnalysisModelGatewayRule_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelGatewayRule indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelGatewayRule_EntityAnalysisModelId_Deleted" ON "EntityAnalysisModelGatewayRule" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelGatewayRule_Guid" ON "EntityAnalysisModelGatewayRule" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelGatewayRule_ImportId" ON "EntityAnalysisModelGatewayRule" USING btree ("ImportId");
```

## EntityAnalysisModelGatewayRule relationships

The EntityAnalysisModelGatewayRule table joins to these tables:

```text
"EntityAnalysisModelGatewayRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelGatewayRule table:

```text
"EntityAnalysisModelGatewayRuleCounterHistory"."EntityAnalysisModelGatewayRuleId" = "EntityAnalysisModelGatewayRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRuleVersion"."EntityAnalysisModelGatewayRuleId" = "EntityAnalysisModelGatewayRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelGatewayRule table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelGatewayRule {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelGatewayRuleCounterHistory {
        int EntityAnalysisModelGatewayRuleId FK
    }
    EntityAnalysisModelGatewayRuleVersion {
        int EntityAnalysisModelGatewayRuleId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelGatewayRule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelGatewayRule }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelGatewayRuleCounterHistory }o--o| EntityAnalysisModelGatewayRule : "EntityAnalysisModelGatewayRuleId = Id, declared"
    EntityAnalysisModelGatewayRuleVersion }o--o| EntityAnalysisModelGatewayRule : "EntityAnalysisModelGatewayRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelGatewayRule code

The EntityAnalysisModelGatewayRule table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelGatewayRule` in `Jube.Data/Poco/EntityAnalysisModelGatewayRule.cs`.
