---
layout: default
title: CaseWorkflowFilter
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFilter

A saved filter over the cases of one workflow, held both as the builder's JSON and as the SQL compiled from it, optionally with a visualisation attached.

The CaseWorkflowFilter table is in the Case Workflows area of the database schema and has 22 columns.

Dynamic SQL may read the CaseWorkflowFilter table.

## CaseWorkflowFilter columns

```sql
CREATE TABLE "CaseWorkflowFilter" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowId" integer,
    "Name" text,
    "FilterSql" text,
    "FilterJson" jsonb,
    "SelectJson" jsonb,
    "FilterTokens" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "InheritedId" integer,
    "Version" integer,
    "VisualisationRegistryId" integer,
    "Guid" uuid,
    "ImportId" integer,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Case Workflow Filter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_CaseWorkflowFilter" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseWorkflowFilter_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id"),
    CONSTRAINT "FK_CaseWorkflowFilter_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "CaseWorkflowFilter" IS 'A saved filter over the cases of one workflow, held both as the builder''s JSON and as the SQL compiled from it, optionally with a visualisation attached.';
```

## CaseWorkflowFilter indexes

```sql
CREATE INDEX "IX_CaseWorkflowFilter_CaseWorkflowId_Deleted" ON "CaseWorkflowFilter" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowFilter_Guid" ON "CaseWorkflowFilter" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowFilter_ImportId" ON "CaseWorkflowFilter" USING btree ("ImportId");
CREATE UNIQUE INDEX "UX_CaseWorkflowFilter_CaseWorkflowId_Name" ON "CaseWorkflowFilter" USING btree ("CaseWorkflowId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowFilter relationships

The CaseWorkflowFilter table joins to these tables:

```text
"CaseWorkflowFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowFilter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowFilter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
```

These tables join to the CaseWorkflowFilter table:

```text
"CaseWorkflowFilterVersion"."CaseWorkflowFilterId" = "CaseWorkflowFilter"."Id" (declared, many to zero or one)
```

The CaseWorkflowFilter table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowFilterRole"."CaseWorkflowFilterGuid" = "CaseWorkflowFilter"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflowFilter table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowFilter {
        bigint Id PK
        int CaseWorkflowId FK
        int VisualisationRegistryId
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowFilterRole {
        uuid CaseWorkflowFilterGuid
    }
    CaseWorkflowFilterVersion {
        int CaseWorkflowFilterId FK
    }
    Import {
        int Id PK
    }
    VisualisationRegistry {
        int Id PK
    }
    CaseWorkflowFilter }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowFilter }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowFilter }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
    CaseWorkflowFilterRole }o..o{ CaseWorkflowFilter : "CaseWorkflowFilterGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowFilterVersion }o--o| CaseWorkflowFilter : "CaseWorkflowFilterId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowFilter code

The CaseWorkflowFilter table is mapped by the class `Jube.Data.Poco.CaseWorkflowFilter` in `Jube.Data/Poco/CaseWorkflowFilter.cs`.
