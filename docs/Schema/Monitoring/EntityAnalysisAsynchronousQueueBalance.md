---
layout: default
title: EntityAnalysisAsynchronousQueueBalance
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisAsynchronousQueueBalance

Depth of each asynchronous engine queue on one instance at a point in time, which is how a backlog in callbacks, case creation, tagging or notification is seen before it becomes a timeout.

The EntityAnalysisAsynchronousQueueBalance table is in the Monitoring area of the database schema and has 12 columns.

Dynamic SQL may not read the EntityAnalysisAsynchronousQueueBalance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisAsynchronousQueueBalance columns

```sql
CREATE TABLE "EntityAnalysisAsynchronousQueueBalance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "AsynchronousInvoke" integer,
    "AsynchronousCallback" integer,
    "AsynchronousCallbackTimeout" integer,
    "Instance" text,
    "CaseCreation" integer,
    "Tagging" integer,
    "Notification" integer,
    "AsynchronousImplicitAsyncOverdue" integer,
    "Webhook" integer,
    -- The number of web hook calls waiting in the engine queue when the interval was written, raised by a response elevation range that has a web hook.
    "Process" integer,
    -- The number of process starts waiting in the engine queue when the interval was written, raised by an activation rule that starts a process.
    CONSTRAINT "PK_EntityAnalysisAsynchronousQueueBalance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisAsynchronousQueueBalance" IS 'Depth of each asynchronous engine queue on one instance at a point in time, which is how a backlog in callbacks, case creation, tagging or notification is seen before it becomes a timeout.';
```

## EntityAnalysisAsynchronousQueueBalance indexes

```sql
CREATE INDEX "IX_EntityAnalysisAsynchronousQueueBalance_CreatedDate" ON "EntityAnalysisAsynchronousQueueBalance" USING btree ("CreatedDate");
```

## EntityAnalysisAsynchronousQueueBalance relationships

The EntityAnalysisAsynchronousQueueBalance table has no declared, mapped or by name relationships.

## EntityAnalysisAsynchronousQueueBalance code

The EntityAnalysisAsynchronousQueueBalance table is mapped by the class `Jube.Data.Poco.EntityAnalysisAsynchronousQueueBalance` in `Jube.Data/Poco/EntityAnalysisAsynchronousQueueBalance.cs`.
