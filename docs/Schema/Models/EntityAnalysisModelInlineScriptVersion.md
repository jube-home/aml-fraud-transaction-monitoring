---
layout: default
title: EntityAnalysisModelInlineScriptVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelInlineScriptVersion

Audit history for EntityAnalysisModelInlineScript. On update the superseded EntityAnalysisModelInlineScript row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelInlineScriptId points back at the live row. See EntityAnalysisModelInlineScript for what the columns mean.

The EntityAnalysisModelInlineScriptVersion table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may read the EntityAnalysisModelInlineScriptVersion table.

## EntityAnalysisModelInlineScriptVersion columns

```sql
CREATE TABLE "EntityAnalysisModelInlineScriptVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelInlineScriptId" integer,
    "EntityAnalysisModelId" integer,
    "EntityAnalysisInlineScriptId" integer,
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
    -- The Description the Inline Script carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelInlineScript.
    CONSTRAINT "PK_EntityAnalysisModelInlineScriptVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineScriptVersion_EntityAnalysisModelIn" FOREIGN KEY ("EntityAnalysisModelInlineScriptId") REFERENCES "EntityAnalysisModelInlineScript" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelInlineScriptVersion" IS 'Audit history for EntityAnalysisModelInlineScript. On update the superseded EntityAnalysisModelInlineScript row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelInlineScriptId points back at the live row. See EntityAnalysisModelInlineScript for what the columns mean.';
```

## EntityAnalysisModelInlineScriptVersion indexes

The EntityAnalysisModelInlineScriptVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelInlineScriptVersion relationships

The EntityAnalysisModelInlineScriptVersion table joins to these tables:

```text
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisInlineScriptId" = "EntityAnalysisInlineScript"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisModelInlineScriptId" = "EntityAnalysisModelInlineScript"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelInlineScriptVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisInlineScript {
        int Id PK
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelInlineScript {
        int Id PK
    }
    EntityAnalysisModelInlineScriptVersion {
        int Id PK
        int EntityAnalysisModelInlineScriptId FK
        int EntityAnalysisModelId
        int EntityAnalysisInlineScriptId
    }
    EntityAnalysisModelInlineScriptVersion }o..o| EntityAnalysisInlineScript : "EntityAnalysisInlineScriptId = Id, by name"
    EntityAnalysisModelInlineScriptVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelInlineScriptVersion }o--o| EntityAnalysisModelInlineScript : "EntityAnalysisModelInlineScriptId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelInlineScriptVersion code

The EntityAnalysisModelInlineScriptVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelInlineScriptVersion` in `Jube.Data/Poco/EntityAnalysisModelInlineScriptVersion.cs`.
