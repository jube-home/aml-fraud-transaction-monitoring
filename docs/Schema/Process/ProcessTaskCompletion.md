---
layout: default
title: ProcessTaskCompletion
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessTaskCompletion

One row for each process user task a person has completed through Jube, keyed by the engine's task id. It is what makes completing a task safe to retry: the form entry is saved once and its id is recorded here, so a retry after the engine call failed completes the task without saving the entry again.

The ProcessTaskCompletion table is in the Process area of the database schema and has 12 columns.

Dynamic SQL may not read the ProcessTaskCompletion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessTaskCompletion columns

```sql
CREATE TABLE "ProcessTaskCompletion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EngineTaskId" character varying(100) NOT NULL,
    -- The id the process engine gave the user task.
    "ProcessInstanceId" character varying(100) NOT NULL,
    -- The id the process engine gave the instance the task belongs to.
    "FormEntryId" integer,
    -- The case form entry the person submitted for the task, once saved. Null for a task with no form or before the entry was saved.
    "CompletedUser" character varying(255) NOT NULL,
    -- The user who completed the task.
    "StartedDate" timestamp without time zone NOT NULL,
    -- When the completion was first attempted (UTC).
    "AcknowledgedDate" timestamp without time zone,
    -- When the engine accepted the completion. Null means the engine has not yet been told, and the next attempt reports it.
    "TaskDefinitionKey" character varying(255),
    -- The id of the step in the process diagram that the person completed. A step that requires a different person refuses someone who completed any other step of the instance, but not someone who completed this same step on an earlier turn of a rework loop. Null on rows written before the column existed, which are treated as other steps.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    CONSTRAINT "PK_ProcessTaskCompletion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessTaskCompletion" IS 'One row for each process user task a person has completed through Jube, keyed by the engine''s task id. It is what makes completing a task safe to retry: the form entry is saved once and its id is recorded here, so a retry after the engine call failed completes the task without saving the entry again.';
```

## ProcessTaskCompletion indexes

```sql
CREATE INDEX "IX_ProcessTaskCompletion_AcknowledgedDate" ON "ProcessTaskCompletion" USING btree ("AcknowledgedDate") WHERE "AcknowledgedDate" IS NOT NULL;
CREATE UNIQUE INDEX "UX_ProcessTaskCompletion_Tenant_EngineTask" ON "ProcessTaskCompletion" USING btree ("TenantRegistryId", "EngineTaskId") WHERE "Deleted" = 0;
```

## ProcessTaskCompletion relationships

The ProcessTaskCompletion table joins to these tables:

```text
"ProcessTaskCompletion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskCompletion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessTaskCompletion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ProcessTaskCompletion["ProcessTaskCompletion (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessTaskCompletion }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessTaskCompletion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessTaskCompletion code

The ProcessTaskCompletion table is mapped by the class `Jube.Data.Poco.ProcessTaskCompletion` in `Jube.Data/Poco/ProcessTaskCompletion.cs`.
