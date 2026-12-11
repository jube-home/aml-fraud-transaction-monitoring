---
layout: default
title: CaseWorkflowXPathVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowXPathVersion

Audit history for CaseWorkflowXPath. On update the superseded CaseWorkflowXPath row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowXPathId points back at the live row. See CaseWorkflowXPath for what the columns mean.

The CaseWorkflowXPathVersion table is in the Case Workflows area of the database schema and has 35 columns.

Dynamic SQL may read the CaseWorkflowXPathVersion table.

## CaseWorkflowXPathVersion columns

CaseWorkflowXPathVersion: columns 1 to 18 of 35.

```sql
CREATE TABLE "CaseWorkflowXPathVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowXPathId" integer,
    "CaseWorkflowId" integer,
    "Name" text,
    "XPath" text,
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
    "ConditionalRegularExpressionFormatting" smallint,
    "ConditionalFormatForeColor" text
);
COMMENT ON TABLE "CaseWorkflowXPathVersion" IS 'Audit history for CaseWorkflowXPath. On update the superseded CaseWorkflowXPath row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowXPathId points back at the live row. See CaseWorkflowXPath for what the columns mean.';
```

CaseWorkflowXPathVersion: columns 19 to 35 of 35.

```sql
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "ConditionalFormatBackColor" text;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "RegularExpression" text;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "ForeRowColorScope" text;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "BackRowColorScope" text;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "Drill" smallint;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "BoldLineFormatForeColor" text;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "BoldLineFormatBackColor" text;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "BoldLineMatched" smallint;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "RoleId" smallint DEFAULT (0) NOT NULL;
-- Version history copy of CaseWorkflowXPath.RoleId.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "Segment" smallint DEFAULT (0) NOT NULL;
-- Version history copy of CaseWorkflowXPath.Segment.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "SourceKindId" smallint;
-- The SourceKindId of the earlier version.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "SourceGuid" uuid;
-- The SourceGuid of the earlier version.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "SourceMemberId" smallint DEFAULT (0) NOT NULL;
-- The SourceMemberId of the earlier version.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "CompositionKindId" smallint DEFAULT (0) NOT NULL;
-- The CompositionKindId of the earlier version.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "Composition" jsonb;
-- The Composition of the earlier version.
ALTER TABLE "CaseWorkflowXPathVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Case Workflow X Path carried at the moment this superseded version was copied out of the live row in CaseWorkflowXPath.
```

CaseWorkflowXPathVersion: constraints.

```sql
ALTER TABLE "CaseWorkflowXPathVersion" ADD CONSTRAINT "PK_CaseWorkflowXPathVersion" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowXPathVersion" ADD CONSTRAINT "FK_CaseWorkflowXPathVersion_CaseWorkflowXPathId_CaseWorkflowXPa" FOREIGN KEY ("CaseWorkflowXPathId") REFERENCES "CaseWorkflowXPath" ("Id");
```

## CaseWorkflowXPathVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowXPathVersion_CaseWorkflowXPathId" ON "CaseWorkflowXPathVersion" USING btree ("CaseWorkflowXPathId");
```

## CaseWorkflowXPathVersion relationships

The CaseWorkflowXPathVersion table joins to these tables:

```text
"CaseWorkflowXPathVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowXPathVersion"."CaseWorkflowXPathId" = "CaseWorkflowXPath"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowXPathVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowXPath {
        int Id PK
    }
    CaseWorkflowXPathVersion {
        int Id PK
        int CaseWorkflowXPathId FK
        int CaseWorkflowId
    }
    CaseWorkflowXPathVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowXPathVersion }o--o| CaseWorkflowXPath : "CaseWorkflowXPathId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowXPathVersion code

The CaseWorkflowXPathVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowXPathVersion` in `Jube.Data/Poco/CaseWorkflowXPathVersion.cs`.
