---
layout: default
title: CaseWorkflowFilterVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFilterVersion

Audit history for CaseWorkflowFilter. On update the superseded CaseWorkflowFilter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowFilterId points back at the live row. See CaseWorkflowFilter for what the columns mean.

The CaseWorkflowFilterVersion table is in the Case Workflows area of the database schema and has 22 columns.

Dynamic SQL may read the CaseWorkflowFilterVersion table.

## CaseWorkflowFilterVersion columns

```sql
CREATE TABLE "CaseWorkflowFilterVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowFilterId" integer,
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
    "Description" character varying(500),
    -- The Description the Case Workflow Filter carried at the moment this superseded version was copied out of the live row in CaseWorkflowFilter.
    CONSTRAINT "PK_CaseWorkflowFilterVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseWorkflowFilterVersion_CaseWorkflowFilterId_CaseWorkflowF" FOREIGN KEY ("CaseWorkflowFilterId") REFERENCES "CaseWorkflowFilter" ("Id")
);
COMMENT ON TABLE "CaseWorkflowFilterVersion" IS 'Audit history for CaseWorkflowFilter. On update the superseded CaseWorkflowFilter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowFilterId points back at the live row. See CaseWorkflowFilter for what the columns mean.';
```

## CaseWorkflowFilterVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowFilterVersion_CaseWorkflowFilterId" ON "CaseWorkflowFilterVersion" USING btree ("CaseWorkflowFilterId");
```

## CaseWorkflowFilterVersion relationships

The CaseWorkflowFilterVersion table joins to these tables:

```text
"CaseWorkflowFilterVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowFilterVersion"."CaseWorkflowFilterId" = "CaseWorkflowFilter"."Id" (declared, many to zero or one)
"CaseWorkflowFilterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
```

The diagram of the CaseWorkflowFilterVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowFilter {
        bigint Id PK
    }
    CaseWorkflowFilterVersion {
        bigint Id PK
        int CaseWorkflowFilterId FK
        int CaseWorkflowId
        int VisualisationRegistryId
    }
    VisualisationRegistry {
        int Id PK
    }
    CaseWorkflowFilterVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowFilterVersion }o--o| CaseWorkflowFilter : "CaseWorkflowFilterId = Id, declared"
    CaseWorkflowFilterVersion }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowFilterVersion code

The CaseWorkflowFilterVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowFilterVersion` in `Jube.Data/Poco/CaseWorkflowFilterVersion.cs`.
