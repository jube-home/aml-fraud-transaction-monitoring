---
layout: default
title: BackgroundQueuePerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# BackgroundQueuePerformanceCounter

One row per queue, buffer, backlog or pool gauge per node per minute: how deep it was at sample time, how deep it got, what went in, what came out and what was dropped. Read Depth against MaximumDepth and Dropped first: a queue that is deep, or that is dropping, is losing or delaying work. Queue names are stable, for example CaseNarrativeRefreshQueue, WafAttackCapture, ApplicationLogCapture, ProcessOutbox:Pending, ProcessOutbox:Dead, AMQP:jubeProcesses and ConnectionPool:Busy.

The BackgroundQueuePerformanceCounter table is in the Monitoring area of the database schema and has 10 columns.

Dynamic SQL may not read the BackgroundQueuePerformanceCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## BackgroundQueuePerformanceCounter columns

```sql
CREATE TABLE "BackgroundQueuePerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" character varying(255),
    -- Hostname of the node that wrote this row.
    "CreatedDate" timestamp without time zone,
    -- UTC timestamp this row's one minute sample was written.
    "Queue" character varying(255),
    -- Stable name of the queue, buffer, backlog or gauge, for example ProcessOutbox:Dead, AMQP:jubeWebhooks, AMQP:jubeWebhooks:Consumers or ConnectionPool:Busy.
    "Depth" bigint,
    -- Items waiting at sample time (rows for the ProcessOutbox queues, messages for the AMQP queues). For the :Consumers and ConnectionPool gauges it is the gauge value itself.
    "MaximumDepth" bigint,
    -- The highest depth seen in the minute where the queue tracks it cheaply; otherwise equal to Depth.
    "Enqueued" bigint,
    -- Items added in the minute, where the queue already counts them; otherwise 0.
    "Dequeued" bigint,
    -- Items taken out in the minute, where the queue already counts them; otherwise 0.
    "Dropped" bigint,
    -- Items refused or discarded in the minute because the queue was full, where the queue already counts them; otherwise 0.
    "OldestMilliseconds" bigint,
    -- Age of the oldest waiting item at sample time, in milliseconds, where known; null where the queue cannot say.
    CONSTRAINT "PK_BackgroundQueuePerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "BackgroundQueuePerformanceCounter" IS 'One row per queue, buffer, backlog or pool gauge per node per minute: how deep it was at sample time, how deep it got, what went in, what came out and what was dropped. Read Depth against MaximumDepth and Dropped first: a queue that is deep, or that is dropping, is losing or delaying work. Queue names are stable, for example CaseNarrativeRefreshQueue, WafAttackCapture, ApplicationLogCapture, ProcessOutbox:Pending, ProcessOutbox:Dead, AMQP:jubeProcesses and ConnectionPool:Busy.';
```

## BackgroundQueuePerformanceCounter indexes

```sql
CREATE INDEX "IX_BackgroundQueuePerformanceCounter_CreatedDate" ON "BackgroundQueuePerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_BackgroundQueuePerformanceCounter_Instance_Trgm" ON "BackgroundQueuePerformanceCounter" USING gin ((lower("Instance")) gin_trgm_ops);
CREATE INDEX "IX_BackgroundQueuePerformanceCounter_Queue_CreatedDate" ON "BackgroundQueuePerformanceCounter" USING btree ("Queue", "CreatedDate");
CREATE INDEX "IX_BackgroundQueuePerformanceCounter_Queue_Trgm" ON "BackgroundQueuePerformanceCounter" USING gin ((lower("Queue")) gin_trgm_ops);
```

## BackgroundQueuePerformanceCounter relationships

The BackgroundQueuePerformanceCounter table has no declared, mapped or by name relationships.

## BackgroundQueuePerformanceCounter code

The BackgroundQueuePerformanceCounter table is mapped by the class `Jube.Data.Poco.BackgroundQueuePerformanceCounter` in `Jube.Data/Poco/BackgroundQueuePerformanceCounter.cs`.
