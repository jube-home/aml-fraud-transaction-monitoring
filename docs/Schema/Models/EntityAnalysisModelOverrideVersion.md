---
layout: default
title: EntityAnalysisModelOverrideVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelOverrideVersion

Audit history for EntityAnalysisModelOverride. On update the superseded EntityAnalysisModelOverride row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelOverrideId points back at the live row. See EntityAnalysisModelOverride for what the columns mean.

The EntityAnalysisModelOverrideVersion table is in the Models area of the database schema and has 14 columns.

Dynamic SQL may read the EntityAnalysisModelOverrideVersion table.

## EntityAnalysisModelOverrideVersion columns

```sql
CREATE TABLE "EntityAnalysisModelOverrideVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelOverrideId" integer,
    "EntityAnalysisModelGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Version" integer,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "OverrideKeyValue" text,
    "OverrideKey" text,
    "InheritedId" integer,
    "DeleteExpiryDate" timestamp without time zone,
    "OverrideKind" smallint,
    -- Direction of the override. 0=Suppress, preventing the rule from activating; 1=Force, activating it regardless. Force is only available on a rule that opted into it.
    CONSTRAINT "PK_EntityAnalysisModelSuppressionVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelSuppressionVersion_EntityAnalysisModelSup" FOREIGN KEY ("EntityAnalysisModelOverrideId") REFERENCES "EntityAnalysisModelOverride" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelOverrideVersion" IS 'Audit history for EntityAnalysisModelOverride. On update the superseded EntityAnalysisModelOverride row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelOverrideId points back at the live row. See EntityAnalysisModelOverride for what the columns mean.';
```

## EntityAnalysisModelOverrideVersion indexes

The EntityAnalysisModelOverrideVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelOverrideVersion relationships

The EntityAnalysisModelOverrideVersion table joins to these tables:

```text
"EntityAnalysisModelOverrideVersion"."EntityAnalysisModelOverrideId" = "EntityAnalysisModelOverride"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelOverrideVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelOverride {
        int Id PK
    }
    EntityAnalysisModelOverrideVersion {
        int Id PK
        int EntityAnalysisModelOverrideId FK
    }
    EntityAnalysisModelOverrideVersion }o--o| EntityAnalysisModelOverride : "EntityAnalysisModelOverrideId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelOverrideVersion code

The EntityAnalysisModelOverrideVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelOverrideVersion` in `Jube.Data/Poco/EntityAnalysisModelOverrideVersion.cs`.
