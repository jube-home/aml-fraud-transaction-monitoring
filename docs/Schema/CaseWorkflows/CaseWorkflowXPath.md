---
layout: default
title: CaseWorkflowXPath
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowXPath

One element lifted out of the case payload for display in this workflow's case list and case page, with the conditional formatting rules that colour it.

The CaseWorkflowXPath table is in the Case Workflows area of the database schema and has 35 columns.

Dynamic SQL may read the CaseWorkflowXPath table.

## CaseWorkflowXPath columns

CaseWorkflowXPath: columns 1 to 18 of 35.

```sql
CREATE TABLE "CaseWorkflowXPath" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowId" integer,
    "Name" text,
    "XPath" text,
    -- Deprecated: the free text JSON path the extraction used before SourceKindId and SourceGuid named the field. Migrated by name, never read; rows whose XPath matched no field were deactivated.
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
    "ConditionalFormatForeColor" text,
    "ConditionalFormatBackColor" text
);
COMMENT ON TABLE "CaseWorkflowXPath" IS 'One element lifted out of the case payload for display in this workflow''s case list and case page, with the conditional formatting rules that colour it.';
```

CaseWorkflowXPath: columns 19 to 35 of 35.

```sql
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "RegularExpression" text;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "ForeRowColorScope" text;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "BackRowColorScope" text;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "Drill" smallint;
-- Deprecated: drill is no longer a flag. An extraction can be drilled exactly when its source field is flagged Archive Key.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "BoldLineFormatForeColor" text;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "BoldLineFormatBackColor" text;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "BoldLineMatched" smallint;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "ImportId" integer;
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "RoleId" smallint DEFAULT (0) NOT NULL;
-- What kind of field this is to the Case Key Journal analytics and to network mapping. 0 Inferred from sampled values, 1 Measure (a number that is compared with its own history, such as an amount), 2 Category (a small set of values such as a channel), 3 Counterparty (the other party to a transaction), 4 Identifier (a key that links transactions, such as a device), 5 Time, 6 Geography. Anything other than 0 overrides the inference.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "Segment" smallint DEFAULT (0) NOT NULL;
-- When 1 the field splits the tenant peer distributions of the Case Key Journal, so that a value is compared with peers in the same segment, such as the customer tier. Null or 0 compares with all peers of the workflow.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "SourceKindId" smallint;
-- The kind of model entity the extraction reads, by the EntityApprovalKind numbering: 1 the model (entry key or a model fact), 4 dictionary, 6 request XPath, 7 inline script property, 8 inline function, 10 sanction, 11 abstraction rule, 12 abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 15 exhaustive adaptation, 16 activation rule, 17 tag, 20 graph member, 21 IP intelligence member, 100 threshold breach. With SourceGuid it replaces the free text XPath: the JSON path, the archive key and the data type all derive from the entity.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "SourceGuid" uuid;
-- The Guid of the model entity the extraction reads (the model Guid for the entry key). The extraction is drillable exactly when that entity is flagged Archive Key.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "SourceMemberId" smallint DEFAULT (0) NOT NULL;
-- Which value of the source is read. 0 the value itself; for an activation rule 1 visible, 2 forced, 3 shadow; for an HTTP adaptation 4 error, 5 label; for the model itself 10 model name, 11 response elevation value, 12 response elevation name, 13 response elevation outcome, 14 prevailing activation rule, 15 activation rule count, 18 reference date, 19 created date.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "CompositionKindId" smallint DEFAULT (0) NOT NULL;
-- How the extraction composes its value. 0 a single source field named by SourceGuid and SourceMemberId, 1 the first of the inputs that is present, 2 the present inputs joined as text, 3 a calculation of one input through steps, 4 the label of the first case whose condition holds, 5 the number of inputs present, 6 a list of the inputs present. A composed extraction is never drillable.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "Composition" jsonb;
-- The composition of a composed extraction as JSON with the keys inputs, steps, cases, otherwise and separator, naming fields by their catalogue id such as Payload.AccountId. NULL for a single source field.
ALTER TABLE "CaseWorkflowXPath" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Case Workflow X Path is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

CaseWorkflowXPath: constraints.

```sql
ALTER TABLE "CaseWorkflowXPath" ADD CONSTRAINT "PK_CaseWorkflowXPath" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowXPath" ADD CONSTRAINT "FK_CaseWorkflowXPath_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id");
ALTER TABLE "CaseWorkflowXPath" ADD CONSTRAINT "FK_CaseWorkflowXPath_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## CaseWorkflowXPath indexes

```sql
CREATE INDEX "IX_CaseWorkflowXPath_CaseWorkflowId_Deleted" ON "CaseWorkflowXPath" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowXPath_Guid" ON "CaseWorkflowXPath" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowXPath_ImportId" ON "CaseWorkflowXPath" USING btree ("ImportId");
```

## CaseWorkflowXPath relationships

The CaseWorkflowXPath table joins to these tables:

```text
"CaseWorkflowXPath"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowXPath"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the CaseWorkflowXPath table:

```text
"CaseWorkflowXPathVersion"."CaseWorkflowXPathId" = "CaseWorkflowXPath"."Id" (declared, many to zero or one)
```

The CaseWorkflowXPath table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowXPathRole"."CaseWorkflowXPathGuid" = "CaseWorkflowXPath"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflowXPath table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowXPath {
        int Id PK
        int CaseWorkflowId FK
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowXPathRole {
        uuid CaseWorkflowXPathGuid
    }
    CaseWorkflowXPathVersion {
        int CaseWorkflowXPathId FK
    }
    Import {
        int Id PK
    }
    CaseWorkflowXPath }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowXPath }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowXPathRole }o..o{ CaseWorkflowXPath : "CaseWorkflowXPathGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowXPathVersion }o--o| CaseWorkflowXPath : "CaseWorkflowXPathId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowXPath code

The CaseWorkflowXPath table is mapped by the class `Jube.Data.Poco.CaseWorkflowXPath` in `Jube.Data/Poco/CaseWorkflowXPath.cs`.
