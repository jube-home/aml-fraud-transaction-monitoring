---
layout: default
title: EntityAnalysisModelTagVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelTagVersion

Audit history for EntityAnalysisModelTag. On update the superseded EntityAnalysisModelTag row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelTagId points back at the live row. See EntityAnalysisModelTag for what the columns mean.

The EntityAnalysisModelTagVersion table is in the Models area of the database schema and has 19 columns.

Dynamic SQL may read the EntityAnalysisModelTagVersion table.

## EntityAnalysisModelTagVersion columns

```sql
CREATE TABLE "EntityAnalysisModelTagVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelTagId" integer,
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
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Description" character varying(500),
    -- The Description the Tag carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelTag.
    CONSTRAINT "PK_EntityAnalysisModelTagVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelTagVersion_EntityAnalysisModelTagId_Entit" FOREIGN KEY ("EntityAnalysisModelTagId") REFERENCES "EntityAnalysisModelTag" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelTagVersion" IS 'Audit history for EntityAnalysisModelTag. On update the superseded EntityAnalysisModelTag row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelTagId points back at the live row. See EntityAnalysisModelTag for what the columns mean.';
```

## EntityAnalysisModelTagVersion indexes

The EntityAnalysisModelTagVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelTagVersion relationships

The EntityAnalysisModelTagVersion table joins to these tables:

```text
"EntityAnalysisModelTagVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelTagVersion"."EntityAnalysisModelTagId" = "EntityAnalysisModelTag"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelTagVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelTag {
        int Id PK
    }
    EntityAnalysisModelTagVersion {
        int Id PK
        int EntityAnalysisModelTagId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelTagVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelTagVersion }o--o| EntityAnalysisModelTag : "EntityAnalysisModelTagId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelTagVersion code

The EntityAnalysisModelTagVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelTagVersion` in `Jube.Data/Poco/EntityAnalysisModelTagVersion.cs`.
