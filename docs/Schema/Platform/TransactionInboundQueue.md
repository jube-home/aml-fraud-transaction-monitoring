---
layout: default
title: TransactionInboundQueue
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# TransactionInboundQueue

The default way to hand transactions to the engine without waiting for the answer: a durable queue in the same database, so no extra infrastructure is needed. A producer inserts a row (through the API or directly); an engine node claims a batch with FOR UPDATE SKIP LOCKED, runs each payload through the model, and deletes the row on success. A node that dies mid-batch simply stops renewing the claim and the rows become available again, so delivery is at least once.

The TransactionInboundQueue table is in the Platform area of the database schema and has 11 columns.

Dynamic SQL may not read the TransactionInboundQueue table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## TransactionInboundQueue columns

```sql
CREATE TABLE "TransactionInboundQueue" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid NOT NULL,
    -- The model that should process the payload. Joins EntityAnalysisModel on Guid.
    "Payload" bytea NOT NULL,
    -- The transaction exactly as the producer sent it, normally JSON bytes.
    "StatusId" smallint NOT NULL,
    -- Enumeration (TransactionInboundQueueStatus): 1 Pending, 2 Processing (claimed by a node), 3 Dead (gave up; kept for an operator to requeue or delete), 4 Completed and 5 Deleted (logical removals with the payload emptied; the retention purge removes them physically under the purge role).
    "Attempts" integer DEFAULT (0) NOT NULL,
    -- How many times a node has claimed the row.
    "AvailableDate" timestamp without time zone NOT NULL,
    -- UTC. Not claimed before this instant; pushed forward with a growing delay after each failure.
    "LockedUntil" timestamp without time zone,
    -- UTC. While a node holds the row, until when; after this another node may take it.
    "LockedBy" character varying(100),
    -- The node that claimed the row.
    "LastError" character varying(500),
    -- A short plain reason for the last failure or for dead-lettering; never database text.
    "EnqueuedBy" text NOT NULL,
    -- The user whose API key enqueued the row.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the row was enqueued.
    CONSTRAINT "PK_TransactionInboundQueue" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "TransactionInboundQueue" IS 'The default way to hand transactions to the engine without waiting for the answer: a durable queue in the same database, so no extra infrastructure is needed. A producer inserts a row (through the API or directly); an engine node claims a batch with FOR UPDATE SKIP LOCKED, runs each payload through the model, and deletes the row on success. A node that dies mid-batch simply stops renewing the claim and the rows become available again, so delivery is at least once.';
```

## TransactionInboundQueue indexes

```sql
CREATE INDEX "IX_TransactionInboundQueue_Claim" ON "TransactionInboundQueue" USING btree ("StatusId", "AvailableDate", "Id");
```

## TransactionInboundQueue relationships

The TransactionInboundQueue table has no declared, mapped or by name relationships.

## TransactionInboundQueue code

The TransactionInboundQueue table is mapped by the class `Jube.Data.Poco.TransactionInboundQueue` in `Jube.Data/Poco/TransactionInboundQueue.cs`.
