---
layout: default
title: ProcessEmission
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessEmission

A record of every attempt to hand a platform event to the process machinery, kept so that nothing that was meant to start or advance a process can go missing without a trace. One row is written for each event that reaches the outbox, and one for each event that could not be recorded or that was dropped before reaching it, with a reason code. The full event is kept as jsonb so it can be searched by any field.

The ProcessEmission table is in the Process area of the database schema and has 9 columns.

Dynamic SQL may not read the ProcessEmission table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessEmission columns

```sql
CREATE TABLE "ProcessEmission" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "EventKindId" smallint NOT NULL,
    -- The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.
    "BusinessKey" character varying(100),
    -- The business key of the event, such as the case id.
    "StatusId" smallint NOT NULL,
    -- 1 recorded in the process outbox, 2 failed to be recorded, 3 skipped because the case could not be tied to a tenant or was not found.
    "OutboxId" bigint,
    -- The process outbox row the event became, when it was recorded.
    "ReasonCode" character varying(64),
    -- Why an emission failed or was skipped, as a short code such as the failure's type name; never error text.
    "EventJson" jsonb NOT NULL,
    -- The event: kind, case id, business key, actor, originating process instance and the declared variables, or what was known when it could not be completed.
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_ProcessEmission" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessEmission" IS 'A record of every attempt to hand a platform event to the process machinery, kept so that nothing that was meant to start or advance a process can go missing without a trace. One row is written for each event that reaches the outbox, and one for each event that could not be recorded or that was dropped before reaching it, with a reason code. The full event is kept as jsonb so it can be searched by any field.';
```

## ProcessEmission indexes

```sql
CREATE INDEX "IX_ProcessEmission_CreatedDate" ON "ProcessEmission" USING btree ("CreatedDate");
CREATE INDEX "IX_ProcessEmission_EventJson" ON "ProcessEmission" USING gin ("EventJson" jsonb_path_ops);
CREATE INDEX "IX_ProcessEmission_TenantRegistryId_BusinessKey" ON "ProcessEmission" USING btree ("TenantRegistryId", "BusinessKey");
CREATE INDEX "IX_ProcessEmission_TenantRegistryId_StatusId_Id" ON "ProcessEmission" USING btree ("TenantRegistryId", "StatusId", "Id" DESC);
```

## ProcessEmission relationships

The ProcessEmission table joins to these tables:

```text
"ProcessEmission"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "ProcessEmission" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessEmission table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ProcessEmission["ProcessEmission (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessEmission }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessEmission", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessEmission code

The ProcessEmission table is mapped by the class `Jube.Data.Poco.ProcessEmission` in `Jube.Data/Poco/ProcessEmission.cs`.
