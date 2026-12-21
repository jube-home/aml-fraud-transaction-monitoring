---
layout: default
title: RespConnectionMultiplexerMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespConnectionMultiplexerMetric

A detailed sample of one StackExchange.Redis multiplexer: outstanding work, completion counts and socket state on both the interactive and subscription connections. This is where a Redis timeout is diagnosed rather than merely observed.

The RespConnectionMultiplexerMetric table is in the Monitoring area of the database schema and has 36 columns.

Dynamic SQL may not read the RespConnectionMultiplexerMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespConnectionMultiplexerMetric columns

RespConnectionMultiplexerMetric: columns 1 to 18 of 36.

```sql
CREATE TABLE "RespConnectionMultiplexerMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "ClientName" character varying(255),
    "TimeoutMilliseconds" integer,
    "IsConnected" boolean,
    "IsConnecting" boolean,
    "EndPointCount" integer,
    "ConnectedEndPointCount" integer,
    "TotalOperationCount" bigint,
    "TotalOutstanding" integer,
    "InteractivePendingUnsentItems" integer,
    "InteractiveSentItemsAwaitingResponse" integer,
    "InteractiveResponsesAwaitingAsyncCompletion" integer,
    "InteractiveTotalOutstanding" integer,
    "InteractiveCompletedAsynchronously" bigint,
    "InteractiveCompletedSynchronously" bigint,
    "InteractiveFailedAsynchronously" bigint
);
COMMENT ON TABLE "RespConnectionMultiplexerMetric" IS 'A detailed sample of one StackExchange.Redis multiplexer: outstanding work, completion counts and socket state on both the interactive and subscription connections. This is where a Redis timeout is diagnosed rather than merely observed.';
```

RespConnectionMultiplexerMetric: columns 19 to 36 of 36.

```sql
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "InteractiveNonPreferredEndpointCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "InteractiveSocketCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "InteractiveWriterCount" integer;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionPendingUnsentItems" integer;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionSentItemsAwaitingResponse" integer;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionResponsesAwaitingAsyncCompletion" integer;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionTotalOutstanding" integer;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionCompletedAsynchronously" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionCompletedSynchronously" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionFailedAsynchronously" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionSocketCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "SubscriptionCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "ConnectionFailedCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "ConnectionRestoredCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "ErrorMessageCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "InternalErrorCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "ConfigurationChangedCount" bigint;
ALTER TABLE "RespConnectionMultiplexerMetric" ADD COLUMN "ConfigurationChangedBroadcastCount" bigint;
```

RespConnectionMultiplexerMetric: constraints.

```sql
ALTER TABLE "RespConnectionMultiplexerMetric" ADD CONSTRAINT "PK_RespConnectionMultiplexerMetric" PRIMARY KEY ("Id");
```

## RespConnectionMultiplexerMetric indexes

```sql
CREATE INDEX "IX_RespConnectionMultiplexerMetric_ClientName_Trgm" ON "RespConnectionMultiplexerMetric" USING gin ((lower("ClientName")) gin_trgm_ops);
CREATE INDEX "IX_RespConnectionMultiplexerMetric_CreatedDate" ON "RespConnectionMultiplexerMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_RespConnectionMultiplexerMetric_Instance_Trgm" ON "RespConnectionMultiplexerMetric" USING gin ((lower("Instance")) gin_trgm_ops);
```

## RespConnectionMultiplexerMetric relationships

The RespConnectionMultiplexerMetric table has no declared, mapped or by name relationships.

## RespConnectionMultiplexerMetric code

The RespConnectionMultiplexerMetric table is mapped by the class `Jube.Data.Poco.RespConnectionMultiplexerMetric` in `Jube.Data/Poco/RespConnectionMultiplexerMetric.cs`.
