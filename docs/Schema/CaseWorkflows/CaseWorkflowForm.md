---
layout: default
title: CaseWorkflowForm
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowForm

A form a user may complete against a case in this workflow, defined as HTML, optionally calling an HTTP endpoint and sending a notification on submission.

The CaseWorkflowForm table is in the Case Workflows area of the database schema and has 28 columns.

Dynamic SQL may read the CaseWorkflowForm table.

## CaseWorkflowForm columns

CaseWorkflowForm: columns 1 to 14 of 28.

```sql
CREATE TABLE "CaseWorkflowForm" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Html" text
);
COMMENT ON TABLE "CaseWorkflowForm" IS 'A form a user may complete against a case in this workflow, defined as HTML, optionally calling an HTTP endpoint and sending a notification on submission.';
```

CaseWorkflowForm: columns 15 to 28 of 28.

```sql
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "Version" integer;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "EnableHttpEndpoint" smallint;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "HttpEndpointTypeId" smallint;
-- HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "ImportId" integer;
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "Sql" text;
-- Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Case Workflow Form is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "CaseWorkflowForm" ADD COLUMN "TemplateDialectId" smallint;
-- Which template language Html is written in. 1 = version 1 markup, written before the current template language and read by the version 1 reader, which drops the tags and attributes the current language refuses and reads id as the field name where name is absent; such a row can be saved unchanged, and a change must be written in the current language. NULL = the current template language. The upgrade sets 1 on the rows whose Html the current language refuses.
```

CaseWorkflowForm: constraints.

```sql
ALTER TABLE "CaseWorkflowForm" ADD CONSTRAINT "PK_CaseWorkflowForm" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowForm" ADD CONSTRAINT "FK_CaseWorkflowForm_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id");
ALTER TABLE "CaseWorkflowForm" ADD CONSTRAINT "FK_CaseWorkflowForm_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## CaseWorkflowForm indexes

```sql
CREATE INDEX "IX_CaseWorkflowForm_CaseWorkflowId_Deleted" ON "CaseWorkflowForm" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowForm_Guid" ON "CaseWorkflowForm" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowForm_ImportId" ON "CaseWorkflowForm" USING btree ("ImportId");
```

## CaseWorkflowForm relationships

The CaseWorkflowForm table joins to these tables:

```text
"CaseWorkflowForm"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowForm"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the CaseWorkflowForm table:

```text
"CaseWorkflowFormEntry"."CaseWorkflowFormId" = "CaseWorkflowForm"."Id" (by name, many to zero or one)
"CaseWorkflowFormVersion"."CaseWorkflowFormId" = "CaseWorkflowForm"."Id" (declared, many to zero or one)
```

The CaseWorkflowForm table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowFormRole"."CaseWorkflowFormGuid" = "CaseWorkflowForm"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowFormValidator"."CaseWorkflowFormGuid" = "CaseWorkflowForm"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowFormValidator" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowForm table shows it with 6 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowForm {
        bigint Id PK
        int CaseWorkflowId FK
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowFormEntry {
        int CaseWorkflowFormId
    }
    CaseWorkflowFormRole {
        uuid CaseWorkflowFormGuid
    }
    CaseWorkflowFormValidator["CaseWorkflowFormValidator (not readable by dynamic SQL)"] {
        uuid CaseWorkflowFormGuid
    }
    CaseWorkflowFormVersion {
        int CaseWorkflowFormId FK
    }
    Import {
        int Id PK
    }
    CaseWorkflowForm }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowForm }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowFormEntry }o..o| CaseWorkflowForm : "CaseWorkflowFormId = Id, by name"
    CaseWorkflowFormRole }o..o{ CaseWorkflowForm : "CaseWorkflowFormGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowFormValidator }o..o{ CaseWorkflowForm : "CaseWorkflowFormGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFormVersion }o--o| CaseWorkflowForm : "CaseWorkflowFormId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowFormValidator". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowForm code

The CaseWorkflowForm table is mapped by the class `Jube.Data.Poco.CaseWorkflowForm` in `Jube.Data/Poco/CaseWorkflowForm.cs`.
