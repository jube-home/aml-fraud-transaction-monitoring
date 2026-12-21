---
layout: default
title: CaseWorkflowChecklistItemVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowChecklistItemVersion

The earlier state of a CaseWorkflowChecklistItem recorded each time it is updated; the live row is in CaseWorkflowChecklistItem.

The CaseWorkflowChecklistItemVersion table is in the Case Workflows area of the database schema and has 25 columns.

Dynamic SQL may not read the CaseWorkflowChecklistItemVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowChecklistItemVersion columns

```sql
CREATE TABLE "CaseWorkflowChecklistItemVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowChecklistItemId" integer,
    -- The row this earlier state belongs to, matching CaseWorkflowChecklistItem.Id.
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
    -- Optional. Minutes allowed from the moment the item is shown on a case to its being ticked; the item is shown in red once breached. Blank means no SLA.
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
    -- The EnableShow switch of the earlier version of the item.
    "EnableValidation" smallint,
    -- The EnableValidation switch of the earlier version of the item.
    "Description" character varying(500),
    -- The Description the Case Workflow Checklist Item carried at the moment this superseded version was copied out of the live row in CaseWorkflowChecklistItem.
    "SlaInterval" text,
    -- Version history copy of CaseWorkflowChecklistItem.SlaInterval.
    "SlaValue" integer,
    -- Version history copy of CaseWorkflowChecklistItem.SlaValue.
    CONSTRAINT "PK_CaseWorkflowChecklistItemVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowChecklistItemVersion" IS 'The earlier state of a CaseWorkflowChecklistItem recorded each time it is updated; the live row is in CaseWorkflowChecklistItem.';
```

## CaseWorkflowChecklistItemVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowChecklistItemVersion_CaseWorkflowChecklistItemId" ON "CaseWorkflowChecklistItemVersion" USING btree ("CaseWorkflowChecklistItemId");
```

## CaseWorkflowChecklistItemVersion relationships

The CaseWorkflowChecklistItemVersion table joins to these tables:

```text
"CaseWorkflowChecklistItemVersion"."CaseWorkflowChecklistItemId" = "CaseWorkflowChecklistItem"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItemVersion" not readable by dynamic SQL, "CaseWorkflowChecklistItem" not readable by dynamic SQL)
"CaseWorkflowChecklistItemVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItemVersion" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowChecklistItemVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowChecklistItem["CaseWorkflowChecklistItem (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseWorkflowChecklistItemVersion["CaseWorkflowChecklistItemVersion (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseWorkflowChecklistItemId
        int ImportId
    }
    Import {
        int Id PK
    }
    CaseWorkflowChecklistItemVersion }o..o| CaseWorkflowChecklistItem : "CaseWorkflowChecklistItemId = Id, by name, not readable by dynamic SQL"
    CaseWorkflowChecklistItemVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowChecklistItem", "CaseWorkflowChecklistItemVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowChecklistItemVersion code

The CaseWorkflowChecklistItemVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowChecklistItemVersion` in `Jube.Data/Poco/CaseWorkflowChecklistItemVersion.cs`.
