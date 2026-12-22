---
layout: default
title: EntityAnalysisModelListVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelListVersion

Audit history for EntityAnalysisModelList. On update the superseded EntityAnalysisModelList row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelListId points back at the live row. See EntityAnalysisModelList for what the columns mean.

The EntityAnalysisModelListVersion table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may read the EntityAnalysisModelListVersion table.

## EntityAnalysisModelListVersion columns

```sql
CREATE TABLE "EntityAnalysisModelListVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelListId" integer,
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
    "Guid" uuid,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Description" character varying(500),
    -- The Description the List carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelList.
    CONSTRAINT "PK_EntityAnalysisModelListVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelListVersion_EntityAnalysisModelListId_Ent" FOREIGN KEY ("EntityAnalysisModelListId") REFERENCES "EntityAnalysisModelList" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelListVersion" IS 'Audit history for EntityAnalysisModelList. On update the superseded EntityAnalysisModelList row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelListId points back at the live row. See EntityAnalysisModelList for what the columns mean.';
```

## EntityAnalysisModelListVersion indexes

The EntityAnalysisModelListVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelListVersion relationships

The EntityAnalysisModelListVersion table joins to these tables:

```text
"EntityAnalysisModelListVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelListVersion"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelListVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelList {
        int Id PK
    }
    EntityAnalysisModelListVersion {
        int Id PK
        int EntityAnalysisModelListId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelListVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelListVersion }o--o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelListVersion code

The EntityAnalysisModelListVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelListVersion` in `Jube.Data/Poco/EntityAnalysisModelListVersion.cs`.
