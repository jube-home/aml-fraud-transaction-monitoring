---
layout: default
title: CaseWorkflowChecklistItem
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowChecklistItem

One item of a CaseWorkflowChecklist. ShowSql, ValidateSql and SlaMinutes are each optional. Joins CaseWorkflowChecklist by CaseWorkflowChecklistGuid on Guid.

The CaseWorkflowChecklistItem table is in the Case Workflows area of the database schema and has 24 columns.

Dynamic SQL may not read the CaseWorkflowChecklistItem table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowChecklistItem columns

```sql
CREATE TABLE "CaseWorkflowChecklistItem" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowChecklistGuid" uuid,
    -- Guid of the checklist that carries the item.
    "Name" text,
    "Priority" integer,
    -- Ordering of the item within its checklist; a lower number is listed first. Ties are broken by Name.
    "ShowSql" text,
    -- A single SELECT that returns one boolean; the item is shown on the case only while it is true. It applies only while EnableShow is 1 and is retained when EnableShow is 0. It may use the bound parameters @Id, the case id, and @CaseKeyValue. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as not shown.
    "ValidateSql" text,
    -- A single SELECT that returns one boolean; the item can be ticked only while it is true. It applies only while EnableValidation is 1 and is retained when EnableValidation is 0. Same parameters and limits as ShowSql; any failure counts as a failed validation.
    "ValidateMessage" text,
    -- Optional text shown to the investigator when ValidateSql fails, in place of the standard message. Applies only while EnableValidation is 1 and is retained when it is 0.
    "SlaMinutes" integer,
    -- Calculated by the application from SlaInterval and SlaValue on every write; kept for queries. Optional. Minutes allowed from the moment the item is shown on a case to its being ticked; the item is shown in red once breached. Blank means no SLA.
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
    "EnableShow" smallint,
    -- Switch for the show condition: 1 evaluates ShowSql to decide whether the item is shown on a case, 0 means the item is always shown and ShowSql is not run. Turning it off retains ShowSql so it can be switched back on.
    "EnableValidation" smallint,
    -- Switch for the validation condition: 1 runs ValidateSql when the item is ticked, 0 means the item can always be ticked and ValidateSql is not run. Turning it off retains ValidateSql and ValidateMessage so they can be switched back on.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Case Workflow Checklist Item is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "SlaInterval" text,
    -- Unit of the checklist item SLA: n minutes, h hours, d days. Read with SlaValue.
    "SlaValue" integer,
    -- How many SlaInterval units the checklist item SLA lasts. Null means no SLA.
    CONSTRAINT "PK_CaseWorkflowChecklistItem" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowChecklistItem" IS 'One item of a CaseWorkflowChecklist. ShowSql, ValidateSql and SlaMinutes are each optional. Joins CaseWorkflowChecklist by CaseWorkflowChecklistGuid on Guid.';
```

## CaseWorkflowChecklistItem indexes

```sql
CREATE INDEX "IX_CaseWorkflowChecklistItem_CaseWorkflowChecklistGuid_Deleted" ON "CaseWorkflowChecklistItem" USING btree ("CaseWorkflowChecklistGuid", "Deleted");
CREATE INDEX "IX_CaseWorkflowChecklistItem_Guid" ON "CaseWorkflowChecklistItem" USING btree ("Guid");
```

## CaseWorkflowChecklistItem relationships

The CaseWorkflowChecklistItem table joins to these tables:

```text
"CaseWorkflowChecklistItem"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItem" not readable by dynamic SQL)
```

These tables join to the CaseWorkflowChecklistItem table:

```text
"CaseWorkflowChecklistItemVersion"."CaseWorkflowChecklistItemId" = "CaseWorkflowChecklistItem"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItemVersion" not readable by dynamic SQL, "CaseWorkflowChecklistItem" not readable by dynamic SQL)
```

The CaseWorkflowChecklistItem table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowChecklistItem"."CaseWorkflowChecklistGuid" = "CaseWorkflowChecklist"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowChecklistItem" not readable by dynamic SQL, "CaseWorkflowChecklist" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowChecklistItem table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowChecklist["CaseWorkflowChecklist (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowChecklistItem["CaseWorkflowChecklistItem (not readable by dynamic SQL)"] {
        bigint Id PK
        uuid CaseWorkflowChecklistGuid
        int ImportId
    }
    CaseWorkflowChecklistItemVersion["CaseWorkflowChecklistItemVersion (not readable by dynamic SQL)"] {
        int CaseWorkflowChecklistItemId
    }
    Import {
        int Id PK
    }
    CaseWorkflowChecklistItem }o..o{ CaseWorkflowChecklist : "CaseWorkflowChecklistGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowChecklistItem }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    CaseWorkflowChecklistItemVersion }o..o| CaseWorkflowChecklistItem : "CaseWorkflowChecklistItemId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowChecklist", "CaseWorkflowChecklistItem", "CaseWorkflowChecklistItemVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowChecklistItem code

The CaseWorkflowChecklistItem table is mapped by the class `Jube.Data.Poco.CaseWorkflowChecklistItem` in `Jube.Data/Poco/CaseWorkflowChecklistItem.cs`.
