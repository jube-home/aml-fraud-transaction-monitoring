---
layout: default
title: RespCallCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespCallCounter

Timing of each kind of Redis call made by one instance per sampling period.

The RespCallCounter table is in the Monitoring area of the database schema and has 8 columns.

Dynamic SQL may not read the RespCallCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespCallCounter columns

```sql
CREATE TABLE "RespCallCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Call" character varying(255),
    "Count" bigint,
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_RespCallCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespCallCounter" IS 'Timing of each kind of Redis call made by one instance per sampling period.';
```

## RespCallCounter indexes

```sql
CREATE INDEX "IX_RespCallCounter_Call_Trgm" ON "RespCallCounter" USING gin ((lower("Call")) gin_trgm_ops);
CREATE INDEX "IX_RespCallCounter_CreatedDate" ON "RespCallCounter" USING btree ("CreatedDate");
```

## RespCallCounter relationships

The RespCallCounter table has no declared, mapped or by name relationships.

## RespCallCounter code

The RespCallCounter table is mapped by the class `Jube.Data.Poco.RespCallCounter` in `Jube.Data/Poco/RespCallCounter.cs`.
