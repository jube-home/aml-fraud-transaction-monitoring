---
layout: default
title: EntityAnalysisModelDictionary
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelDictionary

A named lookup available to rules, whose entries are in EntityAnalysisModelDictionaryKvp. DataName says which payload element is looked up.

The EntityAnalysisModelDictionary table is in the Models area of the database schema and has 19 columns.

Dynamic SQL may read the EntityAnalysisModelDictionary table.

## EntityAnalysisModelDictionary columns

```sql
CREATE TABLE "EntityAnalysisModelDictionary" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "EntityAnalysisModelGuid" uuid,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Dictionary is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelDictionary" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelDictionary_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelDictionary" IS 'A named lookup available to rules, whose entries are in EntityAnalysisModelDictionaryKvp. DataName says which payload element is looked up.';
```

## EntityAnalysisModelDictionary indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelDictionary_EntityAnalysisModelGuid" ON "EntityAnalysisModelDictionary" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelDictionary_Guid" ON "EntityAnalysisModelDictionary" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelDictionary_ImportId" ON "EntityAnalysisModelDictionary" USING btree ("ImportId");
```

## EntityAnalysisModelDictionary relationships

The EntityAnalysisModelDictionary table joins to these tables:

```text
"EntityAnalysisModelDictionary"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelDictionary table:

```text
"EntityAnalysisModelDictionaryCsvFileUpload"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvp"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvpVersion"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (by name, many to zero or one)
"EntityAnalysisModelDictionaryVersion"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
```

The EntityAnalysisModelDictionary table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelDictionary"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelDictionary table shows it with 6 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelDictionary {
        int Id PK
        int ImportId FK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelDictionaryCsvFileUpload {
        int EntityAnalysisModelDictionaryId FK
    }
    EntityAnalysisModelDictionaryKvp {
        int EntityAnalysisModelDictionaryId FK
    }
    EntityAnalysisModelDictionaryKvpVersion {
        int EntityAnalysisModelDictionaryId
    }
    EntityAnalysisModelDictionaryVersion {
        int EntityAnalysisModelDictionaryId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelDictionary }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
    EntityAnalysisModelDictionary }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelDictionaryCsvFileUpload }o--o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, declared"
    EntityAnalysisModelDictionaryKvp }o--o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, declared"
    EntityAnalysisModelDictionaryKvpVersion }o..o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, by name"
    EntityAnalysisModelDictionaryVersion }o--o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelDictionary code

The EntityAnalysisModelDictionary table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelDictionary` in `Jube.Data/Poco/EntityAnalysisModelDictionary.cs`.
