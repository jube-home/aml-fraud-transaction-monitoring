---
layout: default
title: SessionCaseJournal
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SessionCaseJournal

The case search a user last ran in a workflow, kept so the page can be returned to as it was left.

The SessionCaseJournal table is in the Cases area of the database schema and has 5 columns.

Dynamic SQL may read the SessionCaseJournal table.

## SessionCaseJournal columns

```sql
CREATE TABLE "SessionCaseJournal" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Json" jsonb,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "CaseWorkflowGuid" uuid,
    CONSTRAINT "PK_SessionCaseJournal" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SessionCaseJournal" IS 'The case search a user last ran in a workflow, kept so the page can be returned to as it was left.';
```

## SessionCaseJournal indexes

```sql
CREATE INDEX "IX_SessionCaseJournal_CaseWorkflowGuid" ON "SessionCaseJournal" USING btree ("CaseWorkflowGuid");
CREATE INDEX "IX_SessionCaseJournal_CaseWorkflowGuid_CreatedUser" ON "SessionCaseJournal" USING btree ("CaseWorkflowGuid", "CreatedUser");
```

## SessionCaseJournal relationships

The SessionCaseJournal table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflow"."Guid" = "SessionCaseJournal"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the SessionCaseJournal table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        uuid Guid
    }
    SessionCaseJournal {
        int Id PK
        uuid CaseWorkflowGuid
    }
    CaseWorkflow }o..o{ SessionCaseJournal : "Guid = CaseWorkflowGuid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## SessionCaseJournal code

The SessionCaseJournal table is mapped by the class `Jube.Data.Poco.SessionCaseJournal` in `Jube.Data/Poco/SessionCaseJournal.cs`.
