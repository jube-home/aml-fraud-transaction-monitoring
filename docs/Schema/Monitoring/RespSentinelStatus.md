---
layout: default
title: RespSentinelStatus
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespSentinelStatus

A sample of one entity known to Sentinel, whether master, replica or another sentinel, with its link status, quorum and lag.

The RespSentinelStatus table is in the Monitoring area of the database schema and has 19 columns.

Dynamic SQL may not read the RespSentinelStatus table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespSentinelStatus columns

```sql
CREATE TABLE "RespSentinelStatus" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "EntityTypeId" integer,
    "Name" character varying(255),
    "Ip" character varying(64),
    "Port" integer,
    "Flags" character varying(128),
    "MasterLinkStatus" character varying(32),
    "MasterHost" character varying(64),
    "MasterPort" integer,
    "SlaveReplOffset" bigint,
    "NumSlaves" integer,
    "NumOtherSentinels" integer,
    "Quorum" integer,
    "DownAfterMilliseconds" bigint,
    "RunId" character varying(64),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "ReplicationLagSeconds" double precision,
    CONSTRAINT "PK_RespSentinelStatus" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespSentinelStatus" IS 'A sample of one entity known to Sentinel, whether master, replica or another sentinel, with its link status, quorum and lag.';
```

## RespSentinelStatus indexes

```sql
CREATE INDEX "IX_RespSentinelStatus_EntityTypeId" ON "RespSentinelStatus" USING btree ("EntityTypeId");
CREATE INDEX "IX_RespSentinelStatus_Flags_Trgm" ON "RespSentinelStatus" USING gin ((lower("Flags")) gin_trgm_ops);
CREATE INDEX "IX_RespSentinelStatus_Ip_Trgm" ON "RespSentinelStatus" USING gin ((lower("Ip")) gin_trgm_ops);
CREATE INDEX "IX_RespSentinelStatus_MasterLinkStatus_Trgm" ON "RespSentinelStatus" USING gin ((lower("MasterLinkStatus")) gin_trgm_ops);
CREATE INDEX "IX_RespSentinelStatus_Name_Trgm" ON "RespSentinelStatus" USING gin ((lower("Name")) gin_trgm_ops);
CREATE INDEX "IX_RespSentinelStatus_OccurredDate" ON "RespSentinelStatus" USING btree ("OccurredDate");
```

## RespSentinelStatus relationships

The RespSentinelStatus table has no declared, mapped or by name relationships.

## RespSentinelStatus code

The RespSentinelStatus table is mapped by the class `Jube.Data.Poco.RespSentinelStatus` in `Jube.Data/Poco/RespSentinelStatus.cs`.
