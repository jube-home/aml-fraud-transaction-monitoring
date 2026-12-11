---
layout: default
title: EntityAnalysisModelActivationRuleOverrideVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelActivationRuleOverrideVersion

Audit history for EntityAnalysisModelActivationRuleOverride. On update the superseded EntityAnalysisModelActivationRuleOverride row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelActivationRuleOverrideId points back at the live row. See EntityAnalysisModelActivationRuleOverride for what the columns mean.

The EntityAnalysisModelActivationRuleOverrideVersion table is in the Models area of the database schema and has 15 columns.

Dynamic SQL may read the EntityAnalysisModelActivationRuleOverrideVersion table.

## EntityAnalysisModelActivationRuleOverrideVersion columns

```sql
CREATE TABLE "EntityAnalysisModelActivationRuleOverrideVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelActivationRuleOverrideId" integer,
    "EntityAnalysisModelGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Version" integer,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "OverrideKey" text,
    "OverrideKeyValue" text,
    "EntityAnalysisModelActivationRuleName" text,
    "InheritedId" integer,
    "DeleteExpiryDate" timestamp without time zone,
    "OverrideKind" smallint,
    -- Direction of the override. 0=Suppress, preventing the rule from activating; 1=Force, activating it regardless. Force is only available on a rule that opted into it.
    CONSTRAINT "PK_EntityAnalysisModelActivationRuleSuppressionVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelActivationRuleSuppressionVersion_EntityAn" FOREIGN KEY ("EntityAnalysisModelActivationRuleOverrideId") REFERENCES "EntityAnalysisModelActivationRuleOverride" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelActivationRuleOverrideVersion" IS 'Audit history for EntityAnalysisModelActivationRuleOverride. On update the superseded EntityAnalysisModelActivationRuleOverride row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelActivationRuleOverrideId points back at the live row. See EntityAnalysisModelActivationRuleOverride for what the columns mean.';
```

## EntityAnalysisModelActivationRuleOverrideVersion indexes

The EntityAnalysisModelActivationRuleOverrideVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelActivationRuleOverrideVersion relationships

The EntityAnalysisModelActivationRuleOverrideVersion table joins to these tables:

```text
"EntityAnalysisModelActivationRuleOverrideVersion"."EntityAnalysisModelActivationRuleOverrideId" = "EntityAnalysisModelActivationRuleOverride"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelActivationRuleOverrideVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelActivationRuleOverride {
        int Id PK
    }
    EntityAnalysisModelActivationRuleOverrideVersion {
        int Id PK
        int EntityAnalysisModelActivationRuleOverrideId FK
    }
    EntityAnalysisModelActivationRuleOverrideVersion }o--o| EntityAnalysisModelActivationRuleOverride : "EntityAnalysisModelActivationRuleOverrideId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelActivationRuleOverrideVersion code

The EntityAnalysisModelActivationRuleOverrideVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelActivationRuleOverrideVersion` in `Jube.Data/Poco/EntityAnalysisModelActivationRuleOverrideVersion.cs`.
