---
layout: default
title: EntityAnalysisModelList
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelList

A named list available to rules, whose values are in EntityAnalysisModelListValue.

The EntityAnalysisModelList table is in the Models area of the database schema and has 17 columns.

Dynamic SQL may read the EntityAnalysisModelList table.

## EntityAnalysisModelList columns

```sql
CREATE TABLE "EntityAnalysisModelList" (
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
    "Guid" uuid,
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "EntityAnalysisModelGuid" uuid,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this List is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelList" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelList_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelList" IS 'A named list available to rules, whose values are in EntityAnalysisModelListValue.';
```

## EntityAnalysisModelList indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelList_EntityAnalysisModelGuid" ON "EntityAnalysisModelList" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelList_Guid" ON "EntityAnalysisModelList" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelList_ImportId" ON "EntityAnalysisModelList" USING btree ("ImportId");
```

## EntityAnalysisModelList relationships

The EntityAnalysisModelList table joins to these tables:

```text
"EntityAnalysisModelList"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelList table:

```text
"EntityAnalysisModelListCsvFileUpload"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValue"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValueVersion"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (by name, many to zero or one)
"EntityAnalysisModelListVersion"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
```

The EntityAnalysisModelList table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelList"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelList table shows it with 6 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelList {
        int Id PK
        int ImportId FK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelListCsvFileUpload {
        int EntityAnalysisModelListId FK
    }
    EntityAnalysisModelListValue {
        int EntityAnalysisModelListId FK
    }
    EntityAnalysisModelListValueVersion {
        int EntityAnalysisModelListId
    }
    EntityAnalysisModelListVersion {
        int EntityAnalysisModelListId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelList }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
    EntityAnalysisModelList }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelListCsvFileUpload }o--o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, declared"
    EntityAnalysisModelListValue }o--o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, declared"
    EntityAnalysisModelListValueVersion }o..o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, by name"
    EntityAnalysisModelListVersion }o--o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelList code

The EntityAnalysisModelList table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelList` in `Jube.Data/Poco/EntityAnalysisModelList.cs`.
