---
layout: default
title: CaseWorkflowFormVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFormVersion

Audit history for CaseWorkflowForm. On update the superseded CaseWorkflowForm row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowFormId points back at the live row. See CaseWorkflowForm for what the columns mean.

The CaseWorkflowFormVersion table is in the Case Workflows area of the database schema and has 28 columns.

Dynamic SQL may read the CaseWorkflowFormVersion table.

## CaseWorkflowFormVersion columns

CaseWorkflowFormVersion: columns 1 to 14 of 28.

```sql
CREATE TABLE "CaseWorkflowFormVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowFormId" integer,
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
    "InheritedId" integer
);
COMMENT ON TABLE "CaseWorkflowFormVersion" IS 'Audit history for CaseWorkflowForm. On update the superseded CaseWorkflowForm row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowFormId points back at the live row. See CaseWorkflowForm for what the columns mean.';
```

CaseWorkflowFormVersion: columns 15 to 28 of 28.

```sql
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "Html" text;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "Version" integer;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "EnableHttpEndpoint" smallint;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "HttpEndpointTypeId" smallint;
-- HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "Sql" text;
-- The value of Sql at the time the version was recorded.
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Case Workflow Form carried at the moment this superseded version was copied out of the live row in CaseWorkflowForm.
ALTER TABLE "CaseWorkflowFormVersion" ADD COLUMN "TemplateDialectId" smallint;
-- The value of TemplateDialectId at the time the version was recorded. 1 = version 1 markup read by the version 1 reader; NULL = the current template language.
```

CaseWorkflowFormVersion: constraints.

```sql
ALTER TABLE "CaseWorkflowFormVersion" ADD CONSTRAINT "PK_CaseWorkflowFormVersion" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowFormVersion" ADD CONSTRAINT "FK_CaseWorkflowFormVersion_CaseWorkflowFormId_CaseWorkflowForm_" FOREIGN KEY ("CaseWorkflowFormId") REFERENCES "CaseWorkflowForm" ("Id");
```

## CaseWorkflowFormVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowFormVersion_CaseWorkflowFormId" ON "CaseWorkflowFormVersion" USING btree ("CaseWorkflowFormId");
```

## CaseWorkflowFormVersion relationships

The CaseWorkflowFormVersion table joins to these tables:

```text
"CaseWorkflowFormVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowFormVersion"."CaseWorkflowFormId" = "CaseWorkflowForm"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowFormVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowForm {
        bigint Id PK
    }
    CaseWorkflowFormVersion {
        bigint Id PK
        int CaseWorkflowFormId FK
        int CaseWorkflowId
    }
    CaseWorkflowFormVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowFormVersion }o--o| CaseWorkflowForm : "CaseWorkflowFormId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowFormVersion code

The CaseWorkflowFormVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowFormVersion` in `Jube.Data/Poco/CaseWorkflowFormVersion.cs`.
