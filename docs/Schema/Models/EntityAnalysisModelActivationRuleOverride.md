---
layout: default
title: EntityAnalysisModelActivationRuleOverride
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelActivationRuleOverride

An override of one named activation rule for one key value, suppressing or forcing it until DeleteExpiryDate. OverrideKind says which.

The EntityAnalysisModelActivationRuleOverride table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may read the EntityAnalysisModelActivationRuleOverride table.

## EntityAnalysisModelActivationRuleOverride columns

```sql
CREATE TABLE "EntityAnalysisModelActivationRuleOverride" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Guid" uuid,
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "EntityAnalysisModelGuid" uuid,
    "DeleteExpiryDate" timestamp without time zone,
    "OverrideKind" smallint,
    -- Direction of the override. 0=Suppress, preventing the rule from activating; 1=Force, activating it regardless. Force is only available on a rule that opted into it.
    CONSTRAINT "PK_EntityAnalysisModelActivationRuleSuppression" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelActivationRuleSuppression_ImportId_Import" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelActivationRuleOverride" IS 'An override of one named activation rule for one key value, suppressing or forcing it until DeleteExpiryDate. OverrideKind says which.';
```

## EntityAnalysisModelActivationRuleOverride indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelActivationRuleOverride_ImportId" ON "EntityAnalysisModelActivationRuleOverride" USING btree ("ImportId");
CREATE INDEX "IX_EntityAnalysisModelActivationRuleOverride_Key_Value_Model" ON "EntityAnalysisModelActivationRuleOverride" USING btree ("OverrideKey", "OverrideKeyValue", "EntityAnalysisModelGuid", "EntityAnalysisModelActivationRuleName");
CREATE INDEX "IX_EntityAnalysisModelActivationRuleSuppression_EntityAnalysisM" ON "EntityAnalysisModelActivationRuleOverride" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelActivationRuleSuppression_Guid" ON "EntityAnalysisModelActivationRuleOverride" USING btree ("Guid");
```

## EntityAnalysisModelActivationRuleOverride relationships

The EntityAnalysisModelActivationRuleOverride table joins to these tables:

```text
"EntityAnalysisModelActivationRuleOverride"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelActivationRuleOverride table:

```text
"EntityAnalysisModelActivationRuleOverrideVersion"."EntityAnalysisModelActivationRuleOverrideId" = "EntityAnalysisModelActivationRuleOverride"."Id" (declared, many to zero or one)
```

The EntityAnalysisModelActivationRuleOverride table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelActivationRuleOverride"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelActivationRuleOverride table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelActivationRuleOverride {
        int Id PK
        int ImportId FK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelActivationRuleOverrideVersion {
        int EntityAnalysisModelActivationRuleOverrideId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelActivationRuleOverride }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
    EntityAnalysisModelActivationRuleOverride }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelActivationRuleOverrideVersion }o--o| EntityAnalysisModelActivationRuleOverride : "EntityAnalysisModelActivationRuleOverrideId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelActivationRuleOverride code

The EntityAnalysisModelActivationRuleOverride table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelActivationRuleOverride` in `Jube.Data/Poco/EntityAnalysisModelActivationRuleOverride.cs`.
