---
layout: default
title: OverlayNetworkTaskDrift
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# OverlayNetworkTaskDrift

Comparison of what DNS resolves a service to against what Swarm says its tasks are, which is how a stale overlay network entry is caught before it causes intermittent failures.

The OverlayNetworkTaskDrift table is in the Monitoring area of the database schema and has 10 columns.

Dynamic SQL may not read the OverlayNetworkTaskDrift table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## OverlayNetworkTaskDrift columns

```sql
CREATE TABLE "OverlayNetworkTaskDrift" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "ServiceName" character varying(64),
    "DnsResolvedAddresses" character varying(1024),
    "SwarmTaskAddresses" character varying(1024),
    "AddressesOnlyInDns" character varying(1024),
    "AddressesOnlyInSwarm" character varying(1024),
    "IsConsistent" boolean,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_OverlayNetworkTaskDrift" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "OverlayNetworkTaskDrift" IS 'Comparison of what DNS resolves a service to against what Swarm says its tasks are, which is how a stale overlay network entry is caught before it causes intermittent failures.';
```

## OverlayNetworkTaskDrift indexes

```sql
CREATE INDEX "IX_OverlayNetworkTaskDrift_CreatedDate" ON "OverlayNetworkTaskDrift" USING btree ("CreatedDate");
CREATE INDEX "IX_OverlayNetworkTaskDrift_IsConsistent" ON "OverlayNetworkTaskDrift" USING btree ("IsConsistent");
CREATE INDEX "IX_OverlayNetworkTaskDrift_ServiceName_Trgm" ON "OverlayNetworkTaskDrift" USING gin ((lower("ServiceName")) gin_trgm_ops);
```

## OverlayNetworkTaskDrift relationships

The OverlayNetworkTaskDrift table has no declared, mapped or by name relationships.

## OverlayNetworkTaskDrift code

The OverlayNetworkTaskDrift table is mapped by the class `Jube.Data.Poco.OverlayNetworkTaskDrift` in `Jube.Data/Poco/OverlayNetworkTaskDrift.cs`.
