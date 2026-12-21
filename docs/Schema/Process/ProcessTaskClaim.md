---
layout: default
title: ProcessTaskClaim
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessTaskClaim

Who claimed a process task and when, so a task held too long can be released and a supervisor can see how long it has been held. A row exists only while the task is claimed.

The ProcessTaskClaim table is in the Process area of the database schema and has 8 columns.

Dynamic SQL may not read the ProcessTaskClaim table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessTaskClaim columns

```sql
CREATE TABLE "ProcessTaskClaim" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EngineTaskId" character varying(100) NOT NULL,
    -- The id the process engine gave the user task.
    "ClaimedUser" character varying(200) NOT NULL,
    -- The user who holds the task.
    "ClaimedDate" timestamp without time zone NOT NULL,
    -- When the task was claimed (UTC).
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    CONSTRAINT "PK_ProcessTaskClaim" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessTaskClaim" IS 'Who claimed a process task and when, so a task held too long can be released and a supervisor can see how long it has been held. A row exists only while the task is claimed.';
```

## ProcessTaskClaim indexes

```sql
CREATE UNIQUE INDEX "UX_ProcessTaskClaim_Task" ON "ProcessTaskClaim" USING btree ("TenantRegistryId", "EngineTaskId") WHERE "Deleted" = 0;
```

## ProcessTaskClaim relationships

The ProcessTaskClaim table joins to these tables:

```text
"ProcessTaskClaim"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskClaim" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessTaskClaim table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ProcessTaskClaim["ProcessTaskClaim (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessTaskClaim }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessTaskClaim", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessTaskClaim code

The ProcessTaskClaim table is mapped by the class `Jube.Data.Poco.ProcessTaskClaim` in `Jube.Data/Poco/ProcessTaskClaim.cs`.
