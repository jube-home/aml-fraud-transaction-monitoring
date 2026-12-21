---
layout: default
title: RespSentinelEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespSentinelEvent

Messages published by Redis Sentinel, which is where a failover announces itself.

The RespSentinelEvent table is in the Monitoring area of the database schema and has 6 columns.

Dynamic SQL may not read the RespSentinelEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespSentinelEvent columns

```sql
CREATE TABLE "RespSentinelEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Channel" character varying(128),
    "Message" character varying(2048),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_RespSentinelEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespSentinelEvent" IS 'Messages published by Redis Sentinel, which is where a failover announces itself.';
```

## RespSentinelEvent indexes

```sql
CREATE INDEX "IX_RespSentinelEvent_Channel_Trgm" ON "RespSentinelEvent" USING gin ((lower("Channel")) gin_trgm_ops);
CREATE INDEX "IX_RespSentinelEvent_Message_Trgm" ON "RespSentinelEvent" USING gin ((lower("Message")) gin_trgm_ops);
CREATE INDEX "IX_RespSentinelEvent_OccurredDate" ON "RespSentinelEvent" USING btree ("OccurredDate");
```

## RespSentinelEvent relationships

The RespSentinelEvent table has no declared, mapped or by name relationships.

## RespSentinelEvent code

The RespSentinelEvent table is mapped by the class `Jube.Data.Poco.RespSentinelEvent` in `Jube.Data/Poco/RespSentinelEvent.cs`.
