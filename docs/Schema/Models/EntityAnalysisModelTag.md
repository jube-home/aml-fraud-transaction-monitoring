---
layout: default
title: EntityAnalysisModelTag
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelTag

A tag that may be applied to an archived invocation of this model.

The EntityAnalysisModelTag table is in the Models area of the database schema and has 19 columns.

Dynamic SQL may read the EntityAnalysisModelTag table.

## EntityAnalysisModelTag columns

```sql
CREATE TABLE "EntityAnalysisModelTag" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "ReportTable" smallint,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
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
    -- Optional free text the user enters to describe what this Tag is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_EntityAnalysisModelTag" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelTag_EntityAnalysisModelId_EntityAnalysisM" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelTag_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelTag" IS 'A tag that may be applied to an archived invocation of this model.';
```

## EntityAnalysisModelTag indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelTag_EntityAnalysisModelId_Deleted" ON "EntityAnalysisModelTag" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelTag_Guid" ON "EntityAnalysisModelTag" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelTag_ImportId" ON "EntityAnalysisModelTag" USING btree ("ImportId");
```

## EntityAnalysisModelTag relationships

The EntityAnalysisModelTag table joins to these tables:

```text
"EntityAnalysisModelTag"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTag"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelTag table:

```text
"EntityAnalysisModelTagVersion"."EntityAnalysisModelTagId" = "EntityAnalysisModelTag"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelTag table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelTag {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelTagVersion {
        int EntityAnalysisModelTagId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelTag }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelTag }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelTagVersion }o--o| EntityAnalysisModelTag : "EntityAnalysisModelTagId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelTag code

The EntityAnalysisModelTag table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelTag` in `Jube.Data/Poco/EntityAnalysisModelTag.cs`.
