---
layout: default
title: CaseWorkflowDisplayVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowDisplayVersion

Audit history for CaseWorkflowDisplay. On update the superseded CaseWorkflowDisplay row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowDisplayId points back at the live row. See CaseWorkflowDisplay for what the columns mean.

The CaseWorkflowDisplayVersion table is in the Case Workflows area of the database schema and has 20 columns.

Dynamic SQL may read the CaseWorkflowDisplayVersion table.

## CaseWorkflowDisplayVersion columns

```sql
CREATE TABLE "CaseWorkflowDisplayVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowDisplayId" integer,
    "CaseWorkflowId" integer,
    "Name" text,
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
    "Html" text,
    "Version" integer,
    "Guid" uuid,
    "Sql" text,
    -- The value of Sql at the time the version was recorded.
    "Description" character varying(500),
    -- The Description the Case Workflow Display carried at the moment this superseded version was copied out of the live row in CaseWorkflowDisplay.
    "TemplateDialectId" smallint,
    -- The value of TemplateDialectId at the time the version was recorded. 1 = version 1 markup read by the version 1 reader; NULL = the current template language.
    CONSTRAINT "PK_CaseWorkflowDisplayVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseWorkflowDisplayVersion_CaseWorkflowDisplayId_CaseWorkflo" FOREIGN KEY ("CaseWorkflowDisplayId") REFERENCES "CaseWorkflowDisplay" ("Id")
);
COMMENT ON TABLE "CaseWorkflowDisplayVersion" IS 'Audit history for CaseWorkflowDisplay. On update the superseded CaseWorkflowDisplay row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowDisplayId points back at the live row. See CaseWorkflowDisplay for what the columns mean.';
```

## CaseWorkflowDisplayVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowDisplayVersion_CaseWorkflowDisplayId" ON "CaseWorkflowDisplayVersion" USING btree ("CaseWorkflowDisplayId");
```

## CaseWorkflowDisplayVersion relationships

The CaseWorkflowDisplayVersion table joins to these tables:

```text
"CaseWorkflowDisplayVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowDisplayVersion"."CaseWorkflowDisplayId" = "CaseWorkflowDisplay"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowDisplayVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowDisplay {
        bigint Id PK
    }
    CaseWorkflowDisplayVersion {
        bigint Id PK
        int CaseWorkflowDisplayId FK
        int CaseWorkflowId
    }
    CaseWorkflowDisplayVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowDisplayVersion }o--o| CaseWorkflowDisplay : "CaseWorkflowDisplayId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowDisplayVersion code

The CaseWorkflowDisplayVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowDisplayVersion` in `Jube.Data/Poco/CaseWorkflowDisplayVersion.cs`.
