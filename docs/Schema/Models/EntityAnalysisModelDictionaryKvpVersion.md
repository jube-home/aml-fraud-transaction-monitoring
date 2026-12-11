---
layout: default
title: EntityAnalysisModelDictionaryKvpVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelDictionaryKvpVersion

Audit history for EntityAnalysisModelDictionaryKvp. On update the superseded EntityAnalysisModelDictionaryKvp row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelDictionaryKvpId points back at the live row. See EntityAnalysisModelDictionaryKvp for what the columns mean.

The EntityAnalysisModelDictionaryKvpVersion table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may read the EntityAnalysisModelDictionaryKvpVersion table.

## EntityAnalysisModelDictionaryKvpVersion columns

```sql
CREATE TABLE "EntityAnalysisModelDictionaryKvpVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelDictionaryKvpId" integer,
    "EntityAnalysisModelDictionaryId" integer,
    "KvpKey" text,
    "KvpValue" double precision,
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
    "Guid" uuid,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeleteExpiryDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelDictionaryKvpVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelDictionaryKvpVersion_EntityAnalysisModelD" FOREIGN KEY ("EntityAnalysisModelDictionaryKvpId") REFERENCES "EntityAnalysisModelDictionaryKvp" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelDictionaryKvpVersion" IS 'Audit history for EntityAnalysisModelDictionaryKvp. On update the superseded EntityAnalysisModelDictionaryKvp row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelDictionaryKvpId points back at the live row. See EntityAnalysisModelDictionaryKvp for what the columns mean.';
```

## EntityAnalysisModelDictionaryKvpVersion indexes

The EntityAnalysisModelDictionaryKvpVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelDictionaryKvpVersion relationships

The EntityAnalysisModelDictionaryKvpVersion table joins to these tables:

```text
"EntityAnalysisModelDictionaryKvpVersion"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (by name, many to zero or one)
"EntityAnalysisModelDictionaryKvpVersion"."EntityAnalysisModelDictionaryKvpId" = "EntityAnalysisModelDictionaryKvp"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelDictionaryKvpVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelDictionary {
        int Id PK
    }
    EntityAnalysisModelDictionaryKvp {
        int Id PK
    }
    EntityAnalysisModelDictionaryKvpVersion {
        int Id PK
        int EntityAnalysisModelDictionaryKvpId FK
        int EntityAnalysisModelDictionaryId
    }
    EntityAnalysisModelDictionaryKvpVersion }o..o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, by name"
    EntityAnalysisModelDictionaryKvpVersion }o--o| EntityAnalysisModelDictionaryKvp : "EntityAnalysisModelDictionaryKvpId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelDictionaryKvpVersion code

The EntityAnalysisModelDictionaryKvpVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelDictionaryKvpVersion` in `Jube.Data/Poco/EntityAnalysisModelDictionaryKvpVersion.cs`.
