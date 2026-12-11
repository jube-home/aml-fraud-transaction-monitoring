---
layout: default
title: HAProxyReachabilityProbe
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HAProxyReachabilityProbe

One probe of a target through HAProxy, with whether it connected, how long it took and the status it got back.

The HAProxyReachabilityProbe table is in the Monitoring area of the database schema and has 10 columns.

Dynamic SQL may not read the HAProxyReachabilityProbe table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HAProxyReachabilityProbe columns

```sql
CREATE TABLE "HAProxyReachabilityProbe" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Target" character varying(32),
    "HAProxyAddress" character varying(64),
    "Success" boolean,
    "ConnectMicroseconds" bigint,
    "HttpStatusCode" integer,
    "ErrorMessage" character varying(1024),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_HAProxyReachabilityProbe" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "HAProxyReachabilityProbe" IS 'One probe of a target through HAProxy, with whether it connected, how long it took and the status it got back.';
```

## HAProxyReachabilityProbe indexes

```sql
CREATE INDEX "IX_HAProxyReachabilityProbe_CreatedDate" ON "HAProxyReachabilityProbe" USING btree ("CreatedDate");
CREATE INDEX "IX_HAProxyReachabilityProbe_HAProxyAddress_Trgm" ON "HAProxyReachabilityProbe" USING gin ((lower("HAProxyAddress")) gin_trgm_ops);
CREATE INDEX "IX_HAProxyReachabilityProbe_Success" ON "HAProxyReachabilityProbe" USING btree ("Success");
CREATE INDEX "IX_HAProxyReachabilityProbe_Target_Trgm" ON "HAProxyReachabilityProbe" USING gin ((lower("Target")) gin_trgm_ops);
```

## HAProxyReachabilityProbe relationships

The HAProxyReachabilityProbe table has no declared, mapped or by name relationships.

## HAProxyReachabilityProbe code

The HAProxyReachabilityProbe table is mapped by the class `Jube.Data.Poco.HaProxyReachabilityProbe` in `Jube.Data/Poco/HaProxyReachabilityProbe.cs`.
