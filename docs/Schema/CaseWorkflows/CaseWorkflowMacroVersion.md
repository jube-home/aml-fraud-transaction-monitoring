---
layout: default
title: CaseWorkflowMacroVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowMacroVersion

Audit history for CaseWorkflowMacro. On update the superseded CaseWorkflowMacro row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowMacroId points back at the live row. See CaseWorkflowMacro for what the columns mean.

The CaseWorkflowMacroVersion table is in the Case Workflows area of the database schema and has 30 columns.

Dynamic SQL may read the CaseWorkflowMacroVersion table.

## CaseWorkflowMacroVersion columns

CaseWorkflowMacroVersion: columns 1 to 15 of 30.

```sql
CREATE TABLE "CaseWorkflowMacroVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowMacroId" integer,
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
    "Version" integer
);
COMMENT ON TABLE "CaseWorkflowMacroVersion" IS 'Audit history for CaseWorkflowMacro. On update the superseded CaseWorkflowMacro row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowMacroId points back at the live row. See CaseWorkflowMacro for what the columns mean.';
```

CaseWorkflowMacroVersion: columns 16 to 30 of 30.

```sql
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "Javascript" text;
-- Not used by the platform. A macro runs in the server and holds no script.
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "ImageLocation" text;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "EnableHttpEndpoint" smallint;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "HttpEndpointTypeId" smallint;
-- HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "Sql" text;
-- The value of Sql at the time the version was recorded.
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Case Workflow Macro carried at the moment this superseded version was copied out of the live row in CaseWorkflowMacro.
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "SuccessMessage" character varying(300);
-- The value of SuccessMessage at the time the version was recorded.
ALTER TABLE "CaseWorkflowMacroVersion" ADD COLUMN "FailureMessage" character varying(300);
-- The value of FailureMessage at the time the version was recorded.
```

CaseWorkflowMacroVersion: constraints.

```sql
ALTER TABLE "CaseWorkflowMacroVersion" ADD CONSTRAINT "PK_CaseWorkflowMacroVersion" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowMacroVersion" ADD CONSTRAINT "FK_CaseWorkflowMacroVersion_CaseWorkflowMacroId_CaseWorkflowMac" FOREIGN KEY ("CaseWorkflowMacroId") REFERENCES "CaseWorkflowMacro" ("Id");
```

## CaseWorkflowMacroVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowMacroVersion_CaseWorkflowMacroId" ON "CaseWorkflowMacroVersion" USING btree ("CaseWorkflowMacroId");
```

## CaseWorkflowMacroVersion relationships

The CaseWorkflowMacroVersion table joins to these tables:

```text
"CaseWorkflowMacroVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowMacroVersion"."CaseWorkflowMacroId" = "CaseWorkflowMacro"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowMacroVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowMacro {
        int Id PK
    }
    CaseWorkflowMacroVersion {
        int Id PK
        int CaseWorkflowMacroId FK
        int CaseWorkflowId
    }
    CaseWorkflowMacroVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowMacroVersion }o--o| CaseWorkflowMacro : "CaseWorkflowMacroId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowMacroVersion code

The CaseWorkflowMacroVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowMacroVersion` in `Jube.Data/Poco/CaseWorkflowMacroVersion.cs`.
