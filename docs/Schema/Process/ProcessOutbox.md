---
layout: default
title: ProcessOutbox
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessOutbox

Durable queue of platform events waiting to be matched to hooks. A host writes a row in the same database transaction as the change that caused it, so the event is never lost, and a background starter drains the table with retry and back-off. Dead rows are visible with a reason code.

The ProcessOutbox table is in the Process area of the database schema and has 18 columns.

Dynamic SQL may not read the ProcessOutbox table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessOutbox columns

```sql
CREATE TABLE "ProcessOutbox" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EventKindId" smallint NOT NULL,
    -- The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.
    "ScopeId" integer,
    -- The scope of the event that hooks can be narrowed to, such as the case workflow id. Null when the event has none.
    "BusinessKey" character varying(100) NOT NULL,
    -- The business key of the event, such as the case id.
    "VariablesJson" text,
    -- JSON of the values of the event offered to hooks as process variables.
    "Actor" character varying(255),
    -- The user whose action caused the event.
    "OriginProcessInstanceId" character varying(100),
    -- Set when the event was caused by a step of a running process. Hooks that are not re-entrant ignore such events.
    "CorrelationId" uuid NOT NULL,
    -- Identifier that ties the event to the instances and emissions that follow from it.
    "CreatedDate" timestamp without time zone NOT NULL,
    "StatusId" smallint NOT NULL,
    -- 1 pending, 2 processing, 3 done, 4 dead after repeated failure.
    "Attempts" integer DEFAULT (0) NOT NULL,
    -- How many times handling has been attempted.
    "NextAttemptDate" timestamp without time zone NOT NULL,
    -- When the event will next be tried (UTC).
    "LockedUntilDate" timestamp without time zone,
    -- Until when the starter that picked the event up holds it (UTC), after which another may take it. Null when it is not held.
    "ReasonCode" character varying(64),
    -- Why the row is dead or last failed, as a short code rather than error text.
    "HooksMatched" integer,
    -- How many hooks matched the event, once handled.
    "HooksFired" integer,
    -- How many of the matched hooks started or correlated a process.
    "CompletedDate" timestamp without time zone,
    -- When handling finished (UTC). Null until then.
    CONSTRAINT "PK_ProcessOutbox" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessOutbox" IS 'Durable queue of platform events waiting to be matched to hooks. A host writes a row in the same database transaction as the change that caused it, so the event is never lost, and a background starter drains the table with retry and back-off. Dead rows are visible with a reason code.';
```

## ProcessOutbox indexes

```sql
CREATE INDEX "IX_ProcessOutbox_CreatedDate" ON "ProcessOutbox" USING btree ("CreatedDate") WHERE "StatusId" = 3;
CREATE INDEX "IX_ProcessOutbox_StatusId_NextAttemptDate" ON "ProcessOutbox" USING btree ("StatusId", "NextAttemptDate");
```

## ProcessOutbox relationships

The ProcessOutbox table joins to these tables:

```text
"ProcessOutbox"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessOutbox" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessOutbox table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ProcessOutbox["ProcessOutbox (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessOutbox }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessOutbox", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessOutbox code

The ProcessOutbox table is mapped by the class `Jube.Data.Poco.ProcessOutbox` in `Jube.Data/Poco/ProcessOutbox.cs`.
