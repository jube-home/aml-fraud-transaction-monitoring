---
layout: default
title: EntityAnalysisModelOverride
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelOverride

An override of a whole model for one key value, suppressing or forcing processing until DeleteExpiryDate. OverrideKind says which.

The EntityAnalysisModelOverride table is in the Models area of the database schema and has 17 columns.

Dynamic SQL may read the EntityAnalysisModelOverride table.

## EntityAnalysisModelOverride columns

```sql
CREATE TABLE "EntityAnalysisModelOverride" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Guid" uuid,
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "EntityAnalysisModelGuid" uuid,
    "DeleteExpiryDate" timestamp without time zone,
    "OverrideKind" smallint,
    -- Direction of the override. 0=Suppress, preventing the rule from activating; 1=Force, activating it regardless. Force is only available on a rule that opted into it.
    CONSTRAINT "PK_EntityAnalysisModelSuppression" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelSuppression_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelOverride" IS 'An override of a whole model for one key value, suppressing or forcing processing until DeleteExpiryDate. OverrideKind says which.';
```

## EntityAnalysisModelOverride indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelOverride_ImportId" ON "EntityAnalysisModelOverride" USING btree ("ImportId");
CREATE INDEX "IX_EntityAnalysisModelOverride_Key_Value_Model" ON "EntityAnalysisModelOverride" USING btree ("OverrideKey", "OverrideKeyValue", "EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelSuppression_EntityAnalysisModelGuid" ON "EntityAnalysisModelOverride" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelSuppression_Guid" ON "EntityAnalysisModelOverride" USING btree ("Guid");
```

## EntityAnalysisModelOverride relationships

The EntityAnalysisModelOverride table joins to these tables:

```text
"EntityAnalysisModelOverride"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelOverride table:

```text
"EntityAnalysisModelOverrideVersion"."EntityAnalysisModelOverrideId" = "EntityAnalysisModelOverride"."Id" (declared, many to zero or one)
```

The EntityAnalysisModelOverride table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelOverride"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelOverride table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelOverride {
        int Id PK
        int ImportId FK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelOverrideVersion {
        int EntityAnalysisModelOverrideId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelOverride }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
    EntityAnalysisModelOverride }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelOverrideVersion }o--o| EntityAnalysisModelOverride : "EntityAnalysisModelOverrideId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelOverride code

The EntityAnalysisModelOverride table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelOverride` in `Jube.Data/Poco/EntityAnalysisModelOverride.cs`.
