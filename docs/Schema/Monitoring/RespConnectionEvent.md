---
layout: default
title: RespConnectionEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespConnectionEvent

Connection level Redis events, such as a failure or a restoration, with the endpoint, the retry count and backoff, and how many transactions were affected.

The RespConnectionEvent table is in the Monitoring area of the database schema and has 14 columns.

Dynamic SQL may not read the RespConnectionEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespConnectionEvent columns

```sql
CREATE TABLE "RespConnectionEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "EventTypeId" integer,
    "EndPoint" character varying(255),
    "ConnectionTypeId" integer,
    "FailureTypeId" integer,
    "Origin" character varying(255),
    "Message" character varying(2048),
    "Exception" character varying(4000),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "RetryCount" integer,
    "BackoffMilliseconds" integer,
    "TransactionsImpacted" integer,
    CONSTRAINT "PK_RespConnectionEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespConnectionEvent" IS 'Connection level Redis events, such as a failure or a restoration, with the endpoint, the retry count and backoff, and how many transactions were affected.';
```

## RespConnectionEvent indexes

```sql
CREATE INDEX "IX_RespConnectionEvent_ConnectionTypeId" ON "RespConnectionEvent" USING btree ("ConnectionTypeId");
CREATE INDEX "IX_RespConnectionEvent_CreatedDate" ON "RespConnectionEvent" USING btree ("CreatedDate");
CREATE INDEX "IX_RespConnectionEvent_EndPoint_Trgm" ON "RespConnectionEvent" USING gin ((lower("EndPoint")) gin_trgm_ops);
CREATE INDEX "IX_RespConnectionEvent_EventTypeId" ON "RespConnectionEvent" USING btree ("EventTypeId");
CREATE INDEX "IX_RespConnectionEvent_Exception_Trgm" ON "RespConnectionEvent" USING gin ((lower("Exception")) gin_trgm_ops);
CREATE INDEX "IX_RespConnectionEvent_FailureTypeId" ON "RespConnectionEvent" USING btree ("FailureTypeId");
CREATE INDEX "IX_RespConnectionEvent_Message_Trgm" ON "RespConnectionEvent" USING gin ((lower("Message")) gin_trgm_ops);
CREATE INDEX "IX_RespConnectionEvent_OccurredDate" ON "RespConnectionEvent" USING btree ("OccurredDate");
```

## RespConnectionEvent relationships

The RespConnectionEvent table has no declared, mapped or by name relationships.

## RespConnectionEvent code

The RespConnectionEvent table is mapped by the class `Jube.Data.Poco.RespConnectionEvent` in `Jube.Data/Poco/RespConnectionEvent.cs`.
