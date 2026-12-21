---
layout: default
title: CaseWorkflowDisplay
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowDisplay

A block of HTML shown as part of a case in this workflow, which is how a workflow presents payload content in a shape of its own choosing.

The CaseWorkflowDisplay table is in the Case Workflows area of the database schema and has 20 columns.

Dynamic SQL may read the CaseWorkflowDisplay table.

## CaseWorkflowDisplay columns

```sql
CREATE TABLE "CaseWorkflowDisplay" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "Sql" text,
    -- Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Case Workflow Display is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "TemplateDialectId" smallint,
    -- Which template language Html is written in. 1 = version 1 markup, written before the current template language and read by the version 1 reader, which drops the tags and attributes the current language refuses and reads id as the field name where name is absent; such a row can be saved unchanged, and a change must be written in the current language. NULL = the current template language. The upgrade sets 1 on the rows whose Html the current language refuses.
    CONSTRAINT "PK_CaseWorkflowDisplay" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseWorkflowDisplay_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id"),
    CONSTRAINT "FK_CaseWorkflowDisplay_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "CaseWorkflowDisplay" IS 'A block of HTML shown as part of a case in this workflow, which is how a workflow presents payload content in a shape of its own choosing.';
```

## CaseWorkflowDisplay indexes

```sql
CREATE INDEX "IX_CaseWorkflowDisplay_CaseWorkflowId_Deleted" ON "CaseWorkflowDisplay" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowDisplay_Guid" ON "CaseWorkflowDisplay" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowDisplay_ImportId" ON "CaseWorkflowDisplay" USING btree ("ImportId");
CREATE UNIQUE INDEX "UX_CaseWorkflowDisplay_CaseWorkflowId_Name" ON "CaseWorkflowDisplay" USING btree ("CaseWorkflowId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowDisplay relationships

The CaseWorkflowDisplay table joins to these tables:

```text
"CaseWorkflowDisplay"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowDisplay"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the CaseWorkflowDisplay table:

```text
"CaseWorkflowDisplayVersion"."CaseWorkflowDisplayId" = "CaseWorkflowDisplay"."Id" (declared, many to zero or one)
```

The CaseWorkflowDisplay table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowDisplayRole"."CaseWorkflowDisplayGuid" = "CaseWorkflowDisplay"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflowDisplay table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowDisplay {
        bigint Id PK
        int CaseWorkflowId FK
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowDisplayRole {
        uuid CaseWorkflowDisplayGuid
    }
    CaseWorkflowDisplayVersion {
        int CaseWorkflowDisplayId FK
    }
    Import {
        int Id PK
    }
    CaseWorkflowDisplay }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowDisplay }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowDisplayRole }o..o{ CaseWorkflowDisplay : "CaseWorkflowDisplayGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowDisplayVersion }o--o| CaseWorkflowDisplay : "CaseWorkflowDisplayId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowDisplay code

The CaseWorkflowDisplay table is mapped by the class `Jube.Data.Poco.CaseWorkflowDisplay` in `Jube.Data/Poco/CaseWorkflowDisplay.cs`.
