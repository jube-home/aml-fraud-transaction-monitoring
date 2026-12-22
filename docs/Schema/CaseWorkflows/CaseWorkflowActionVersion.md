---
layout: default
title: CaseWorkflowActionVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowActionVersion

Audit history for CaseWorkflowAction. On update the superseded CaseWorkflowAction row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowActionId points back at the live row. See CaseWorkflowAction for what the columns mean.

The CaseWorkflowActionVersion table is in the Case Workflows area of the database schema and has 26 columns.

Dynamic SQL may read the CaseWorkflowActionVersion table.

## CaseWorkflowActionVersion columns

CaseWorkflowActionVersion: columns 1 to 13 of 26.

```sql
CREATE TABLE "CaseWorkflowActionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowActionId" integer,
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
    "DeletedDate" timestamp without time zone
);
COMMENT ON TABLE "CaseWorkflowActionVersion" IS 'Audit history for CaseWorkflowAction. On update the superseded CaseWorkflowAction row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowActionId points back at the live row. See CaseWorkflowAction for what the columns mean.';
```

CaseWorkflowActionVersion: columns 14 to 26 of 26.

```sql
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "Version" integer;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "EnableHttpEndpoint" smallint;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "HttpEndpointTypeId" smallint;
-- HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "InheritedId" integer;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "Sql" text;
-- The value of Sql at the time the version was recorded.
ALTER TABLE "CaseWorkflowActionVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Case Workflow Action carried at the moment this superseded version was copied out of the live row in CaseWorkflowAction.
```

CaseWorkflowActionVersion: constraints.

```sql
ALTER TABLE "CaseWorkflowActionVersion" ADD CONSTRAINT "PK_CaseWorkflowActionVersion" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowActionVersion" ADD CONSTRAINT "FK_CaseWorkflowActionVersion_CaseWorkflowActionId_CaseWorkflowA" FOREIGN KEY ("CaseWorkflowActionId") REFERENCES "CaseWorkflowAction" ("Id");
```

## CaseWorkflowActionVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowActionVersion_CaseWorkflowActionId" ON "CaseWorkflowActionVersion" USING btree ("CaseWorkflowActionId");
```

## CaseWorkflowActionVersion relationships

The CaseWorkflowActionVersion table joins to these tables:

```text
"CaseWorkflowActionVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowActionVersion"."CaseWorkflowActionId" = "CaseWorkflowAction"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowActionVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowAction {
        int Id PK
    }
    CaseWorkflowActionVersion {
        int Id PK
        int CaseWorkflowActionId FK
        int CaseWorkflowId
    }
    CaseWorkflowActionVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowActionVersion }o--o| CaseWorkflowAction : "CaseWorkflowActionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowActionVersion code

The CaseWorkflowActionVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowActionVersion` in `Jube.Data/Poco/CaseWorkflowActionVersion.cs`.
