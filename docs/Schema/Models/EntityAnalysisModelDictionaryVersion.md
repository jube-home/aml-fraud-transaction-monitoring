---
layout: default
title: EntityAnalysisModelDictionaryVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelDictionaryVersion

Audit history for EntityAnalysisModelDictionary. On update the superseded EntityAnalysisModelDictionary row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelDictionaryId points back at the live row. See EntityAnalysisModelDictionary for what the columns mean.

The EntityAnalysisModelDictionaryVersion table is in the Models area of the database schema and has 20 columns.

Dynamic SQL may read the EntityAnalysisModelDictionaryVersion table.

## EntityAnalysisModelDictionaryVersion columns

```sql
CREATE TABLE "EntityAnalysisModelDictionaryVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelDictionaryId" integer,
    "EntityAnalysisModelGuid" uuid,
    "EntityAnalysisModelId" integer,
    "Name" text,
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
    "DataName" text,
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "Guid" uuid,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Description" character varying(500),
    -- The Description the Dictionary carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelDictionary.
    CONSTRAINT "PK_EntityAnalysisModelDictionaryVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelDictionaryVersion_EntityAnalysisModelDict" FOREIGN KEY ("EntityAnalysisModelDictionaryId") REFERENCES "EntityAnalysisModelDictionary" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelDictionaryVersion" IS 'Audit history for EntityAnalysisModelDictionary. On update the superseded EntityAnalysisModelDictionary row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelDictionaryId points back at the live row. See EntityAnalysisModelDictionary for what the columns mean.';
```

## EntityAnalysisModelDictionaryVersion indexes

The EntityAnalysisModelDictionaryVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelDictionaryVersion relationships

The EntityAnalysisModelDictionaryVersion table joins to these tables:

```text
"EntityAnalysisModelDictionaryVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelDictionaryVersion"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelDictionaryVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelDictionary {
        int Id PK
    }
    EntityAnalysisModelDictionaryVersion {
        int Id PK
        int EntityAnalysisModelDictionaryId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelDictionaryVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelDictionaryVersion }o--o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelDictionaryVersion code

The EntityAnalysisModelDictionaryVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelDictionaryVersion` in `Jube.Data/Poco/EntityAnalysisModelDictionaryVersion.cs`.
