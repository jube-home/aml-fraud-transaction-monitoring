---
layout: default
title: EntityAnalysisModelGatewayRuleVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelGatewayRuleVersion

Audit history for EntityAnalysisModelGatewayRule. On update the superseded EntityAnalysisModelGatewayRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelGatewayRuleId points back at the live row. See EntityAnalysisModelGatewayRule for what the columns mean.

The EntityAnalysisModelGatewayRuleVersion table is in the Models area of the database schema and has 27 columns.

Dynamic SQL may read the EntityAnalysisModelGatewayRuleVersion table.

## EntityAnalysisModelGatewayRuleVersion columns

EntityAnalysisModelGatewayRuleVersion: columns 1 to 14 of 27.

```sql
CREATE TABLE "EntityAnalysisModelGatewayRuleVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGatewayRuleId" integer,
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
    "DeletedUser" text
);
COMMENT ON TABLE "EntityAnalysisModelGatewayRuleVersion" IS 'Audit history for EntityAnalysisModelGatewayRule. On update the superseded EntityAnalysisModelGatewayRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelGatewayRuleId points back at the live row. See EntityAnalysisModelGatewayRule for what the columns mean.';
```

EntityAnalysisModelGatewayRuleVersion: columns 15 to 27 of 27.

```sql
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "InheritedId" integer;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "Locked" smallint;
-- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "ActivationCounter" bigint;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "ActivationCounterDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "CoderRuleScript" text;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "RuleScriptTypeId" smallint;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "GatewaySample" double precision;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "EvaluationCounter" bigint;
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Gateway Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelGatewayRule.
```

EntityAnalysisModelGatewayRuleVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD CONSTRAINT "PK_EntityAnalysisModelGatewayRuleVersion" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelGatewayRuleVersion" ADD CONSTRAINT "FK_EntityAnalysisModelGatewayRuleVersion_EntityAnalysisModelGat" FOREIGN KEY ("EntityAnalysisModelGatewayRuleId") REFERENCES "EntityAnalysisModelGatewayRule" ("Id");
```

## EntityAnalysisModelGatewayRuleVersion indexes

The EntityAnalysisModelGatewayRuleVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelGatewayRuleVersion relationships

The EntityAnalysisModelGatewayRuleVersion table joins to these tables:

```text
"EntityAnalysisModelGatewayRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelGatewayRuleVersion"."EntityAnalysisModelGatewayRuleId" = "EntityAnalysisModelGatewayRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelGatewayRuleVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelGatewayRule {
        int Id PK
    }
    EntityAnalysisModelGatewayRuleVersion {
        int Id PK
        int EntityAnalysisModelGatewayRuleId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelGatewayRuleVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelGatewayRuleVersion }o--o| EntityAnalysisModelGatewayRule : "EntityAnalysisModelGatewayRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelGatewayRuleVersion code

The EntityAnalysisModelGatewayRuleVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelGatewayRuleVersion` in `Jube.Data/Poco/EntityAnalysisModelGatewayRuleVersion.cs`.
