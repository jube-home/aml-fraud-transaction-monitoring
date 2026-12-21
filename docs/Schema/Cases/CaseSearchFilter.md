---
layout: default
title: CaseSearchFilter
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSearchFilter

A search saved by one user for the Cases page: the query-builder selection and filter they composed against one Case Workflow. It is private to its owner unless shared with a role, is never versioned or put through maker-checker (unlike a Case Workflow Filter, which an administrator defines for everyone), and holds only the builder JSON: the SQL is compiled again from it on every run, so it can never reach more cases than the user and the Case Workflow roles already allow.

The CaseSearchFilter table is in the Cases area of the database schema and has 15 columns.

Dynamic SQL may not read the CaseSearchFilter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseSearchFilter columns

```sql
CREATE TABLE "CaseSearchFilter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the saved search.
    "Guid" uuid NOT NULL,
    -- Public identifier of the saved search, used in the address and by the agent tools.
    "CaseWorkflowId" integer NOT NULL,
    -- The Case Workflow the search is composed against; the search is removed with the workflow.
    "Name" character varying(256) NOT NULL,
    -- The owner's name for the search, unique for that owner within the Case Workflow ignoring case.
    "FilterJson" jsonb,
    -- The query-builder condition tree, as the Case Filter Builder emits it. The SQL is compiled from this on every run and is never stored.
    "SelectJson" jsonb,
    -- The query-builder column selection and ordering, as the Case Filter Builder emits it. This is what lets a saved search work as a report.
    "SharedRoleRegistryGuid" uuid,
    -- When set, every user holding that role can also run the search; only the owner can change or delete it. Null means private to the owner.
    "CreatedUser" text NOT NULL,
    -- The user that owns the saved search.
    "CreatedDate" timestamp without time zone,
    -- When the saved search was created (UTC).
    "UpdatedUser" text,
    -- The user that last changed the saved search.
    "UpdatedDate" timestamp without time zone,
    -- When the saved search was last changed (UTC).
    "Version" integer DEFAULT (1) NOT NULL,
    -- Optimistic-concurrency version, raised by one on every change.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_CaseSearchFilter" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseSearchFilter_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseSearchFilter" IS 'A search saved by one user for the Cases page: the query-builder selection and filter they composed against one Case Workflow. It is private to its owner unless shared with a role, is never versioned or put through maker-checker (unlike a Case Workflow Filter, which an administrator defines for everyone), and holds only the builder JSON: the SQL is compiled again from it on every run, so it can never reach more cases than the user and the Case Workflow roles already allow.';
```

## CaseSearchFilter indexes

```sql
CREATE INDEX "IX_CaseSearchFilter_CaseWorkflowId" ON "CaseSearchFilter" USING btree ("CaseWorkflowId");
CREATE INDEX "IX_CaseSearchFilter_CreatedUser" ON "CaseSearchFilter" USING btree ("CreatedUser");
CREATE UNIQUE INDEX "IX_CaseSearchFilter_Guid" ON "CaseSearchFilter" USING btree ("Guid");
CREATE UNIQUE INDEX "IX_CaseSearchFilter_Owner_Workflow_Name" ON "CaseSearchFilter" USING btree ("CreatedUser", "CaseWorkflowId", (lower("Name"::text))) WHERE "Deleted" = 0;
```

## CaseSearchFilter relationships

The CaseSearchFilter table joins to these tables:

```text
"CaseSearchFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to one, "CaseSearchFilter" not readable by dynamic SQL)
```

The diagram of the CaseSearchFilter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseSearchFilter["CaseSearchFilter (not readable by dynamic SQL)"] {
        int Id PK
        int CaseWorkflowId FK
    }
    CaseWorkflow {
        int Id PK
    }
    CaseSearchFilter }o--|| CaseWorkflow : "CaseWorkflowId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseSearchFilter". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseSearchFilter code

The CaseSearchFilter table is mapped by the class `Jube.Data.Poco.CaseSearchFilter` in `Jube.Data/Poco/CaseSearchFilter.cs`.
