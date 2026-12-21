---
layout: default
title: CaseWorkflowAction
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowAction

An action a user may record against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it is used.

The CaseWorkflowAction table is in the Case Workflows area of the database schema and has 26 columns.

Dynamic SQL may read the CaseWorkflowAction table.

## CaseWorkflowAction columns

CaseWorkflowAction: columns 1 to 13 of 26.

```sql
CREATE TABLE "CaseWorkflowAction" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Version" integer
);
COMMENT ON TABLE "CaseWorkflowAction" IS 'An action a user may record against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it is used.';
```

CaseWorkflowAction: columns 14 to 26 of 26.

```sql
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "EnableHttpEndpoint" smallint;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "HttpEndpointTypeId" smallint;
-- HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "InheritedId" integer;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "ImportId" integer;
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "Sql" text;
-- Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.
ALTER TABLE "CaseWorkflowAction" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Case Workflow Action is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

CaseWorkflowAction: constraints.

```sql
ALTER TABLE "CaseWorkflowAction" ADD CONSTRAINT "PK_CaseWorkflowAction" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowAction" ADD CONSTRAINT "FK_CaseWorkflowAction_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id");
ALTER TABLE "CaseWorkflowAction" ADD CONSTRAINT "FK_CaseWorkflowAction_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## CaseWorkflowAction indexes

```sql
CREATE INDEX "IX_CaseWorkflowAction_CaseWorkflowId_Deleted" ON "CaseWorkflowAction" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowAction_Guid" ON "CaseWorkflowAction" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowAction_ImportId" ON "CaseWorkflowAction" USING btree ("ImportId");
CREATE UNIQUE INDEX "UX_CaseWorkflowAction_CaseWorkflowId_Name" ON "CaseWorkflowAction" USING btree ("CaseWorkflowId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowAction relationships

The CaseWorkflowAction table joins to these tables:

```text
"CaseWorkflowAction"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowAction"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the CaseWorkflowAction table:

```text
"CaseWorkflowActionVersion"."CaseWorkflowActionId" = "CaseWorkflowAction"."Id" (declared, many to zero or one)
```

The CaseWorkflowAction table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowActionRole"."CaseWorkflowActionGuid" = "CaseWorkflowAction"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflowAction table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowAction {
        int Id PK
        int CaseWorkflowId FK
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowActionRole {
        uuid CaseWorkflowActionGuid
    }
    CaseWorkflowActionVersion {
        int CaseWorkflowActionId FK
    }
    Import {
        int Id PK
    }
    CaseWorkflowAction }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowAction }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowActionRole }o..o{ CaseWorkflowAction : "CaseWorkflowActionGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowActionVersion }o--o| CaseWorkflowAction : "CaseWorkflowActionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowAction code

The CaseWorkflowAction table is mapped by the class `Jube.Data.Poco.CaseWorkflowAction` in `Jube.Data/Poco/CaseWorkflowAction.cs`.
