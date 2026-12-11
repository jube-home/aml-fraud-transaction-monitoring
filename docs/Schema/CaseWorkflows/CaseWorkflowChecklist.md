---
layout: default
title: CaseWorkflowChecklist
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowChecklist

A named checklist carried by one CaseWorkflowStatus; different statuses carry different checklists. Every item that is shown on a case in that status must be ticked before the case can leave the status or be closed. Joins CaseWorkflowStatus by CaseWorkflowStatusGuid on Guid rather than on Id so that a configuration export carries the checklist with the status.

The CaseWorkflowChecklist table is in the Case Workflows area of the database schema and has 16 columns.

Dynamic SQL may not read the CaseWorkflowChecklist table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowChecklist columns

```sql
CREATE TABLE "CaseWorkflowChecklist" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    -- Optional free text the user enters to describe what this Case Workflow Checklist is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_CaseWorkflowChecklist" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowChecklist" IS 'A named checklist carried by one CaseWorkflowStatus; different statuses carry different checklists. Every item that is shown on a case in that status must be ticked before the case can leave the status or be closed. Joins CaseWorkflowStatus by CaseWorkflowStatusGuid on Guid rather than on Id so that a configuration export carries the checklist with the status.';
```

## CaseWorkflowChecklist indexes

```sql
CREATE INDEX "IX_CaseWorkflowChecklist_CaseWorkflowStatusGuid_Deleted" ON "CaseWorkflowChecklist" USING btree ("CaseWorkflowStatusGuid", "Deleted");
CREATE INDEX "IX_CaseWorkflowChecklist_Guid" ON "CaseWorkflowChecklist" USING btree ("Guid");
```

## CaseWorkflowChecklist relationships

The CaseWorkflowChecklist table joins to these tables:

```text
"CaseWorkflowChecklist"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklist" not readable by dynamic SQL)
```

These tables join to the CaseWorkflowChecklist table:

```text
"CaseWorkflowChecklistVersion"."CaseWorkflowChecklistId" = "CaseWorkflowChecklist"."Id" (by name, many to zero or one, "CaseWorkflowChecklistVersion" not readable by dynamic SQL, "CaseWorkflowChecklist" not readable by dynamic SQL)
```

The CaseWorkflowChecklist table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowChecklist"."CaseWorkflowStatusGuid" = "CaseWorkflowStatus"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklistItem"."CaseWorkflowChecklistGuid" = "CaseWorkflowChecklist"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowChecklistItem" not readable by dynamic SQL, "CaseWorkflowChecklist" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowChecklist table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowChecklist["CaseWorkflowChecklist (not readable by dynamic SQL)"] {
        bigint Id PK
        uuid Guid
        uuid CaseWorkflowStatusGuid
        int ImportId
    }
    CaseWorkflowChecklistItem["CaseWorkflowChecklistItem (not readable by dynamic SQL)"] {
        uuid CaseWorkflowChecklistGuid
    }
    CaseWorkflowChecklistVersion["CaseWorkflowChecklistVersion (not readable by dynamic SQL)"] {
        int CaseWorkflowChecklistId
    }
    CaseWorkflowStatus {
        uuid Guid
    }
    Import {
        int Id PK
    }
    CaseWorkflowChecklist }o..o{ CaseWorkflowStatus : "CaseWorkflowStatusGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowChecklist }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    CaseWorkflowChecklistItem }o..o{ CaseWorkflowChecklist : "CaseWorkflowChecklistGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowChecklistVersion }o..o| CaseWorkflowChecklist : "CaseWorkflowChecklistId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowChecklist", "CaseWorkflowChecklistItem", "CaseWorkflowChecklistVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowChecklist code

The CaseWorkflowChecklist table is mapped by the class `Jube.Data.Poco.CaseWorkflowChecklist` in `Jube.Data/Poco/CaseWorkflowChecklist.cs`.
