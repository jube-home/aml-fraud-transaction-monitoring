---
layout: default
title: CaseWorkflowChecklistVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowChecklistVersion

The earlier state of a CaseWorkflowChecklist recorded each time it is updated; the live row is in CaseWorkflowChecklist.

The CaseWorkflowChecklistVersion table is in the Case Workflows area of the database schema and has 17 columns.

Dynamic SQL may not read the CaseWorkflowChecklistVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowChecklistVersion columns

```sql
CREATE TABLE "CaseWorkflowChecklistVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowChecklistId" integer,
    -- The row this earlier state belongs to, matching CaseWorkflowChecklist.Id.
    "Guid" uuid,
    "CaseWorkflowStatusGuid" uuid,
    -- Guid of the Case Workflow Status that carries the checklist.
    "Name" text,
    "Priority" integer,
    -- Ordering of the checklist among the checklists of its status; a lower number is listed first, as for CaseWorkflowStatus. Ties are broken by Name.
    "Active" smallint,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "Version" integer,
    "ImportId" integer,
    -- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "Description" character varying(500),
    -- The Description the Case Workflow Checklist carried at the moment this superseded version was copied out of the live row in CaseWorkflowChecklist.
    CONSTRAINT "PK_CaseWorkflowChecklistVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowChecklistVersion" IS 'The earlier state of a CaseWorkflowChecklist recorded each time it is updated; the live row is in CaseWorkflowChecklist.';
```

## CaseWorkflowChecklistVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowChecklistVersion_CaseWorkflowChecklistId" ON "CaseWorkflowChecklistVersion" USING btree ("CaseWorkflowChecklistId");
```

## CaseWorkflowChecklistVersion relationships

The CaseWorkflowChecklistVersion table joins to these tables:

```text
"CaseWorkflowChecklistVersion"."CaseWorkflowChecklistId" = "CaseWorkflowChecklist"."Id" (by name, many to zero or one, "CaseWorkflowChecklistVersion" not readable by dynamic SQL, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklistVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistVersion" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowChecklistVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowChecklist["CaseWorkflowChecklist (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseWorkflowChecklistVersion["CaseWorkflowChecklistVersion (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseWorkflowChecklistId
        int ImportId
    }
    Import {
        int Id PK
    }
    CaseWorkflowChecklistVersion }o..o| CaseWorkflowChecklist : "CaseWorkflowChecklistId = Id, by name, not readable by dynamic SQL"
    CaseWorkflowChecklistVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowChecklist", "CaseWorkflowChecklistVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowChecklistVersion code

The CaseWorkflowChecklistVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowChecklistVersion` in `Jube.Data/Poco/CaseWorkflowChecklistVersion.cs`.
