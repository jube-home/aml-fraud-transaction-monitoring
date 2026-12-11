---
layout: default
title: RespMessageQueueDeadLetter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespMessageQueueDeadLetter

Queued messages the database rejected for a reason that can never succeed, or that could not be read, kept with the error so an operator can replay them. Normally empty.

The RespMessageQueueDeadLetter table is in the Monitoring area of the database schema and has 12 columns.

Dynamic SQL may not read the RespMessageQueueDeadLetter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespMessageQueueDeadLetter columns

```sql
CREATE TABLE "RespMessageQueueDeadLetter" (
    "DeadLetterGuid" uuid,
    -- Identity of the dead letter, used to mark it once an operator has replayed it.
    "TenantRegistryId" integer,
    -- Tenant that owns the queue the message was taken from.
    "EntityAnalysisModelGuid" uuid,
    -- Model of the queue the message was taken from.
    "EntityAnalysisModelId" integer,
    -- Identity of the model of the queue the message was taken from.
    "QueueId" smallint,
    -- Enumeration (RespMessageQueueName): 1 Archive, 2 Case, 3 Activation watcher, 4 Notification, 5 Webhook, 6 Process, 7 Tag, 8 Asynchronous invocation, 9 Graph, 10 Hold leg.
    "ReasonId" smallint,
    -- Enumeration (RespMessageQueueDeadLetterReason): 1 Integrity violation, 2 Data rejected, 3 Undeserialisable, 4 Set aside by operator, 5 Model removed, 6 Archive row not found, 7 Destination rejected, 8 Processing failed.
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    -- Transaction the message belongs to, null where the message could not be read.
    "SqlState" character varying(255),
    -- Postgres error code of the rejection, null where the database was not the cause.
    "Error" text,
    -- Error text of the rejection, for operators with database access only.
    "Body" bytea,
    -- The message exactly as queued, in MessagePack, kept so it can be replayed.
    "CreatedDate" timestamp without time zone,
    -- When the message was set aside, in UTC.
    "ReplayedDate" timestamp without time zone
    -- When a replay command dealt with this message, in UTC. Null while it is waiting; a row with a value is no longer replayed and is removed by the retention purge.
);
COMMENT ON TABLE "RespMessageQueueDeadLetter" IS 'Queued messages the database rejected for a reason that can never succeed, or that could not be read, kept with the error so an operator can replay them. Normally empty.';
```

## RespMessageQueueDeadLetter indexes

```sql
CREATE INDEX "IX_RespMessageQueueDeadLetter_CreatedDate" ON "RespMessageQueueDeadLetter" USING btree ("CreatedDate");
```

## RespMessageQueueDeadLetter relationships

The RespMessageQueueDeadLetter table joins to these tables:

```text
"RespMessageQueueDeadLetter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL)
"RespMessageQueueDeadLetter"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the RespMessageQueueDeadLetter table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    RespMessageQueueDeadLetter["RespMessageQueueDeadLetter (not readable by dynamic SQL)"] {
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    RespMessageQueueDeadLetter }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    RespMessageQueueDeadLetter }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RespMessageQueueDeadLetter", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RespMessageQueueDeadLetter code

The RespMessageQueueDeadLetter table is mapped by the class `Jube.Data.Poco.RespMessageQueueDeadLetter` in `Jube.Data/Poco/RespMessageQueueDeadLetter.cs`.
