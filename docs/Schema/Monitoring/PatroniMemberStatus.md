---
layout: default
title: PatroniMemberStatus
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PatroniMemberStatus

A sample of one Patroni member: its role and state, its timeline, its replication lag, and whether it is waiting on a restart.

The PatroniMemberStatus table is in the Monitoring area of the database schema and has 22 columns.

Dynamic SQL may not read the PatroniMemberStatus table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PatroniMemberStatus columns

```sql
CREATE TABLE "PatroniMemberStatus" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Name" character varying(255),
    "Host" character varying(255),
    "Port" integer,
    "ApiUrl" character varying(255),
    "Role" character varying(32),
    "State" character varying(32),
    "TimelineId" integer,
    "LagBytes" bigint,
    "PendingRestart" boolean,
    "PatroniVersion" character varying(32),
    "Scope" character varying(255),
    "PostgresServerVersion" integer,
    "DatabaseSystemIdentifier" character varying(32),
    "XlogLocationBytes" bigint,
    "ReceivedLocationBytes" bigint,
    "ReplayPaused" boolean,
    "ClusterUnlocked" boolean,
    "SyncStandby" boolean,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_PatroniMemberStatus" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PatroniMemberStatus" IS 'A sample of one Patroni member: its role and state, its timeline, its replication lag, and whether it is waiting on a restart.';
```

## PatroniMemberStatus indexes

```sql
CREATE INDEX "IX_PatroniMemberStatus_CreatedDate" ON "PatroniMemberStatus" USING btree ("CreatedDate");
CREATE INDEX "IX_PatroniMemberStatus_Host_Trgm" ON "PatroniMemberStatus" USING gin ((lower("Host")) gin_trgm_ops);
CREATE INDEX "IX_PatroniMemberStatus_Name_Trgm" ON "PatroniMemberStatus" USING gin ((lower("Name")) gin_trgm_ops);
CREATE INDEX "IX_PatroniMemberStatus_OccurredDate" ON "PatroniMemberStatus" USING btree ("OccurredDate");
CREATE INDEX "IX_PatroniMemberStatus_Role_Trgm" ON "PatroniMemberStatus" USING gin ((lower("Role")) gin_trgm_ops);
CREATE INDEX "IX_PatroniMemberStatus_Scope_Trgm" ON "PatroniMemberStatus" USING gin ((lower("Scope")) gin_trgm_ops);
CREATE INDEX "IX_PatroniMemberStatus_State_Trgm" ON "PatroniMemberStatus" USING gin ((lower("State")) gin_trgm_ops);
```

## PatroniMemberStatus relationships

The PatroniMemberStatus table has no declared, mapped or by name relationships.

## PatroniMemberStatus code

The PatroniMemberStatus table is mapped by the class `Jube.Data.Poco.PatroniMemberStatus` in `Jube.Data/Poco/PatroniMemberStatus.cs`.
