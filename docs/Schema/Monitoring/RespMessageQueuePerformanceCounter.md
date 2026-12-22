---
layout: default
title: RespMessageQueuePerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespMessageQueuePerformanceCounter

One row per tenant, model and message queue held in RESP, per node per minute: how deep the queue was at sample time and how many messages this node put in, took off, returned and dead lettered since its last sample. A row whose figures would all be zero is not written. Depth is the whole queue, the same on every node; the other figures are this node's own.

The RespMessageQueuePerformanceCounter table is in the Monitoring area of the database schema and has 11 columns.

Dynamic SQL may not read the RespMessageQueuePerformanceCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespMessageQueuePerformanceCounter columns

```sql
CREATE TABLE "RespMessageQueuePerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    -- Tenant that owns the queue.
    "EntityAnalysisModelId" integer,
    -- Identity of the model of the queue; null for the tag queue, which is one per tenant.
    "QueueId" smallint,
    -- Enumeration (RespMessageQueueName): 1 Archive, 2 Case, 3 Activation watcher, 4 Notification, 5 Webhook, 6 Process, 7 Tag, 8 Asynchronous invocation, 9 Graph, 10 Hold leg.
    "Depth" bigint,
    -- Messages waiting in the queue at sample time, not counting those a node holds in hand.
    "Enqueued" bigint,
    -- Messages this node put into the queue since its last sample.
    "Processed" bigint,
    -- Messages this node acknowledged, and so took off the queue, since its last sample, those it dead lettered included.
    "Requeued" bigint,
    -- Messages this node returned to the head of the queue after a failure since its last sample.
    "DeadLettered" bigint,
    -- Messages this node wrote to the dead letter table since its last sample.
    "Instance" character varying(255),
    -- Hostname of the node that wrote this row.
    "CreatedDate" timestamp without time zone,
    -- UTC timestamp this row's sample was written.
    CONSTRAINT "PK_RespMessageQueuePerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespMessageQueuePerformanceCounter" IS 'One row per tenant, model and message queue held in RESP, per node per minute: how deep the queue was at sample time and how many messages this node put in, took off, returned and dead lettered since its last sample. A row whose figures would all be zero is not written. Depth is the whole queue, the same on every node; the other figures are this node''s own.';
```

## RespMessageQueuePerformanceCounter indexes

```sql
CREATE INDEX "IX_RespMessageQueuePerformanceCounter_CreatedDate" ON "RespMessageQueuePerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_RespMessageQueuePerformanceCounter_Tenant_CreatedDate" ON "RespMessageQueuePerformanceCounter" USING btree ("TenantRegistryId", "CreatedDate");
```

## RespMessageQueuePerformanceCounter relationships

The RespMessageQueuePerformanceCounter table joins to these tables:

```text
"RespMessageQueuePerformanceCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (mapped in code, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL)
"RespMessageQueuePerformanceCounter"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the RespMessageQueuePerformanceCounter table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    RespMessageQueuePerformanceCounter["RespMessageQueuePerformanceCounter (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    RespMessageQueuePerformanceCounter }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, mapped in code, not readable by dynamic SQL"
    RespMessageQueuePerformanceCounter }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RespMessageQueuePerformanceCounter", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RespMessageQueuePerformanceCounter code

The RespMessageQueuePerformanceCounter table is mapped by the class `Jube.Data.Poco.RespMessageQueuePerformanceCounter` in `Jube.Data/Poco/RespMessageQueuePerformanceCounter.cs`.
