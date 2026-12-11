---
layout: default
title: PlatformHoldNode
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PlatformHoldNode

What each node of the platform reports about the platform hold: one row per instance (the host name of the node). A node writes its row when its report changes and refreshes its date every thirty seconds as a heartbeat. A landlord waits for Quiesced on every live node before migrating a store; a node that is marked Stopped, or whose date is older than two minutes, is ignored. Rows of an instance that has stopped remain, with the date it last reported. Nothing in this table is ever removed physically.

The PlatformHoldNode table is in the Platform area of the database schema and has 10 columns.

Dynamic SQL may not read the PlatformHoldNode table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PlatformHoldNode columns

```sql
CREATE TABLE "PlatformHoldNode" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" character varying(255) NOT NULL,
    -- The host name of the node that reports.
    "ReportedDate" timestamp without time zone NOT NULL,
    -- UTC. When the node last wrote this row. A node writes when its report changes and otherwise refreshes the date every thirty seconds, which is the heartbeat that tells a running node from one that crashed.
    "AppliedVersion" integer NOT NULL,
    -- The version of the platform hold switch the node has applied to itself.
    "Held" boolean NOT NULL,
    -- True when the node is itself holding, false when it is running as normal.
    "InvokeInFlight" integer NOT NULL,
    -- The number of transactions past the gate and being processed on the node.
    "JobsRunning" integer NOT NULL,
    -- The number of runs of background jobs in flight on the node, not counting the platform hold monitor and the environment settings refresh, which are exempt from the hold.
    "RequestsInFlight" integer NOT NULL,
    -- The number of interactive requests being served by the node.
    "Quiesced" boolean NOT NULL,
    -- True when the node is held and no transaction, background job run or interactive request is in flight on it, so it is safe to migrate a store underneath it.
    "Stopped" boolean DEFAULT (false) NOT NULL,
    -- True when the node was stopped in an orderly way and marked its own row on the way out, so it is ignored when deciding whether it is safe to migrate a store. Cleared again when the node starts. A node that crashed cannot mark its row: it is ignored instead once ReportedDate is older than the same two minutes the model synchronisation page allows a node.
    CONSTRAINT "PK_PlatformHoldNode" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PlatformHoldNode" IS 'What each node of the platform reports about the platform hold: one row per instance (the host name of the node). A node writes its row when its report changes and refreshes its date every thirty seconds as a heartbeat. A landlord waits for Quiesced on every live node before migrating a store; a node that is marked Stopped, or whose date is older than two minutes, is ignored. Rows of an instance that has stopped remain, with the date it last reported. Nothing in this table is ever removed physically.';
```

## PlatformHoldNode indexes

```sql
CREATE UNIQUE INDEX "UX_PlatformHoldNode_Instance" ON "PlatformHoldNode" USING btree ("Instance");
```

## PlatformHoldNode relationships

The PlatformHoldNode table has no declared, mapped or by name relationships.

## PlatformHoldNode code

The PlatformHoldNode table is mapped by the class `Jube.Data.Poco.PlatformHoldNode` in `Jube.Data/Poco/PlatformHoldNode.cs`.
