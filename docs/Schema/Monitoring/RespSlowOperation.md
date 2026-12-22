---
layout: default
title: RespSlowOperation
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespSlowOperation

Entries from the Redis slow log, with the command, how long it took and which client issued it, broken out by command and key name so a slow pattern can be grouped.

The RespSlowOperation table is in the Monitoring area of the database schema and has 11 columns.

Dynamic SQL may not read the RespSlowOperation table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespSlowOperation columns

```sql
CREATE TABLE "RespSlowOperation" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "RespSlowLogId" bigint,
    "OccurredDate" timestamp without time zone,
    "DurationMicroseconds" bigint,
    "Command" character varying(1024),
    "ClientAddress" character varying(255),
    "ClientName" character varying(255),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "CommandName" character varying(64),
    "KeyName" character varying(1024),
    CONSTRAINT "PK_RespSlowOperation" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespSlowOperation" IS 'Entries from the Redis slow log, with the command, how long it took and which client issued it, broken out by command and key name so a slow pattern can be grouped.';
```

## RespSlowOperation indexes

```sql
CREATE INDEX "IX_RespSlowOperation_ClientAddress_Trgm" ON "RespSlowOperation" USING gin ((lower("ClientAddress")) gin_trgm_ops);
CREATE INDEX "IX_RespSlowOperation_ClientName_Trgm" ON "RespSlowOperation" USING gin ((lower("ClientName")) gin_trgm_ops);
CREATE INDEX "IX_RespSlowOperation_CommandName_Trgm" ON "RespSlowOperation" USING gin ((lower("CommandName")) gin_trgm_ops);
CREATE INDEX "IX_RespSlowOperation_Command_Trgm" ON "RespSlowOperation" USING gin ((lower("Command")) gin_trgm_ops);
CREATE INDEX "IX_RespSlowOperation_CreatedDate" ON "RespSlowOperation" USING btree ("CreatedDate");
CREATE INDEX "IX_RespSlowOperation_KeyName_Trgm" ON "RespSlowOperation" USING gin ((lower("KeyName")) gin_trgm_ops);
CREATE INDEX "IX_RespSlowOperation_OccurredDate" ON "RespSlowOperation" USING btree ("OccurredDate");
```

## RespSlowOperation relationships

The RespSlowOperation table has no declared, mapped or by name relationships.

## RespSlowOperation code

The RespSlowOperation table is mapped by the class `Jube.Data.Poco.RespSlowOperation` in `Jube.Data/Poco/RespSlowOperation.cs`.
