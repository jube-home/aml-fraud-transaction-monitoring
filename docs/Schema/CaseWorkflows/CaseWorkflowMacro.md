---
layout: default
title: CaseWorkflowMacro
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowMacro

A macro a user may run against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it runs.

The CaseWorkflowMacro table is in the Case Workflows area of the database schema and has 30 columns.

Dynamic SQL may read the CaseWorkflowMacro table.

## CaseWorkflowMacro columns

CaseWorkflowMacro: columns 1 to 15 of 30.

```sql
CREATE TABLE "CaseWorkflowMacro" (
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
    "InheritedId" integer,
    "Version" integer,
    "Javascript" text
    -- Not used by the platform. A macro runs in the server and holds no script.
);
COMMENT ON TABLE "CaseWorkflowMacro" IS 'A macro a user may run against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it runs.';
```

CaseWorkflowMacro: columns 16 to 30 of 30.

```sql
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "ImageLocation" text;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "EnableHttpEndpoint" smallint;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "HttpEndpointTypeId" smallint;
-- HTTP verb used when calling the configured endpoint. 1=POST, 2=GET.
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "ImportId" integer;
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "Sql" text;
-- Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Case Workflow Macro is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "SuccessMessage" character varying(300);
-- Optional message shown to the analyst as a notice on the case page when the macro has run, up to 300 characters. NULL or empty means the case page shows its standard notice.
ALTER TABLE "CaseWorkflowMacro" ADD COLUMN "FailureMessage" character varying(300);
-- Optional message shown to the analyst as a notice on the case page when the macro could not be run, up to 300 characters. NULL or empty means the case page shows its standard notice.
```

CaseWorkflowMacro: constraints.

```sql
ALTER TABLE "CaseWorkflowMacro" ADD CONSTRAINT "PK_CaseWorkflowMacro" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowMacro" ADD CONSTRAINT "FK_CaseWorkflowMacro_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id");
ALTER TABLE "CaseWorkflowMacro" ADD CONSTRAINT "FK_CaseWorkflowMacro_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## CaseWorkflowMacro indexes

```sql
CREATE INDEX "IX_CaseWorkflowMacro_CaseWorkflowId_Deleted" ON "CaseWorkflowMacro" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowMacro_Guid" ON "CaseWorkflowMacro" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowMacro_ImportId" ON "CaseWorkflowMacro" USING btree ("ImportId");
```

## CaseWorkflowMacro relationships

The CaseWorkflowMacro table joins to these tables:

```text
"CaseWorkflowMacro"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowMacro"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the CaseWorkflowMacro table:

```text
"CaseWorkflowMacroVersion"."CaseWorkflowMacroId" = "CaseWorkflowMacro"."Id" (declared, many to zero or one)
```

The CaseWorkflowMacro table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowMacroRole"."CaseWorkflowMacroGuid" = "CaseWorkflowMacro"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflowMacro table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowMacro {
        int Id PK
        int CaseWorkflowId FK
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowMacroRole {
        uuid CaseWorkflowMacroGuid
    }
    CaseWorkflowMacroVersion {
        int CaseWorkflowMacroId FK
    }
    Import {
        int Id PK
    }
    CaseWorkflowMacro }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowMacro }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowMacroRole }o..o{ CaseWorkflowMacro : "CaseWorkflowMacroGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowMacroVersion }o--o| CaseWorkflowMacro : "CaseWorkflowMacroId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowMacro code

The CaseWorkflowMacro table is mapped by the class `Jube.Data.Poco.CaseWorkflowMacro` in `Jube.Data/Poco/CaseWorkflowMacro.cs`.
