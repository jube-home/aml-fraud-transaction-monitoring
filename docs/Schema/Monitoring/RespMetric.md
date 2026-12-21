---
layout: default
title: RespMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespMetric

A sample of the Redis server as a whole: clients, memory against its limit, operations per second, keyspace hits and misses, evictions and expiries, replication offset and persistence state.

The RespMetric table is in the Monitoring area of the database schema and has 25 columns.

Dynamic SQL may not read the RespMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespMetric columns

```sql
CREATE TABLE "RespMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "ConnectedClients" integer,
    "BlockedClients" integer,
    "UsedMemoryBytes" bigint,
    "UsedMemoryRssBytes" bigint,
    "MaxMemoryBytes" bigint,
    "InstantaneousOpsPerSecond" integer,
    "TotalCommandsProcessed" bigint,
    "TotalConnectionsReceived" bigint,
    "KeyspaceHits" bigint,
    "KeyspaceMisses" bigint,
    "HitRatePercent" double precision,
    "EvictedKeys" bigint,
    "ExpiredKeys" bigint,
    "ConnectedReplicas" integer,
    "MasterReplicationOffset" bigint,
    "UptimeSeconds" bigint,
    "TotalKeys" bigint,
    "MemoryFragmentationRatio" double precision,
    "RdbLastSaveAgeSeconds" bigint,
    "AofEnabled" boolean,
    "LastAofRewriteDate" timestamp without time zone,
    "LastBgSaveDate" timestamp without time zone,
    CONSTRAINT "PK_RespMetric" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespMetric" IS 'A sample of the Redis server as a whole: clients, memory against its limit, operations per second, keyspace hits and misses, evictions and expiries, replication offset and persistence state.';
```

## RespMetric indexes

```sql
CREATE INDEX "IX_RespMetric_CreatedDate" ON "RespMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_RespMetric_Instance_Trgm" ON "RespMetric" USING gin ((lower("Instance")) gin_trgm_ops);
```

## RespMetric relationships

The RespMetric table has no declared, mapped or by name relationships.

## RespMetric code

The RespMetric table is mapped by the class `Jube.Data.Poco.RespMetric` in `Jube.Data/Poco/RespMetric.cs`.
