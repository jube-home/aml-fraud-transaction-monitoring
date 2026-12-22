---
layout: default
title: EntityAnalysisModelInlineScript
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelInlineScript

The attachment of a reusable EntityAnalysisInlineScript to one model, which is what makes that script's public properties available as payload values.

The EntityAnalysisModelInlineScript table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may read the EntityAnalysisModelInlineScript table.

## EntityAnalysisModelInlineScript columns

```sql
CREATE TABLE "EntityAnalysisModelInlineScript" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Inline Script is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelInlineScript" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineScript_EntityAnalysisInlineScriptId" FOREIGN KEY ("EntityAnalysisInlineScriptId") REFERENCES "EntityAnalysisInlineScript" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineScript_EntityAnalysisModelId_Entity" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInlineScript_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelInlineScript" IS 'The attachment of a reusable EntityAnalysisInlineScript to one model, which is what makes that script''s public properties available as payload values.';
```

## EntityAnalysisModelInlineScript indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelInlineScript_EntityAnalysisModelId_Delete" ON "EntityAnalysisModelInlineScript" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelInlineScript_Guid" ON "EntityAnalysisModelInlineScript" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelInlineScript_ImportId" ON "EntityAnalysisModelInlineScript" USING btree ("ImportId");
```

## EntityAnalysisModelInlineScript relationships

The EntityAnalysisModelInlineScript table joins to these tables:

```text
"EntityAnalysisModelInlineScript"."EntityAnalysisInlineScriptId" = "EntityAnalysisInlineScript"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScript"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScript"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelInlineScript table:

```text
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisModelInlineScriptId" = "EntityAnalysisModelInlineScript"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelInlineScript table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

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
        int EntityAnalysisModelId FK
        int EntityAnalysisInlineScriptId FK
        int ImportId FK
    }
    EntityAnalysisModelInlineScriptVersion {
        int EntityAnalysisModelInlineScriptId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelInlineScript }o--o| EntityAnalysisInlineScript : "EntityAnalysisInlineScriptId = Id, declared"
    EntityAnalysisModelInlineScript }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelInlineScript }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelInlineScriptVersion }o--o| EntityAnalysisModelInlineScript : "EntityAnalysisModelInlineScriptId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelInlineScript code

The EntityAnalysisModelInlineScript table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelInlineScript` in `Jube.Data/Poco/EntityAnalysisModelInlineScript.cs`.
