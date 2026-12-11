---
layout: default
title: HAProxyServerStatus
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HAProxyServerStatus

A sample of one HAProxy backend server: its status, health check result, current sessions and queue, and its response code counts.

The HAProxyServerStatus table is in the Monitoring area of the database schema and has 21 columns.

Dynamic SQL may not read the HAProxyServerStatus table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HAProxyServerStatus columns

```sql
CREATE TABLE "HAProxyServerStatus" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "PxName" character varying(64),
    "SvName" character varying(64),
    "Status" character varying(16),
    "Addr" character varying(64),
    "CheckStatus" character varying(32),
    "CheckCode" integer,
    "ChkFail" integer,
    "ChkDown" integer,
    "LastChg" integer,
    "Scur" integer,
    "Qcur" integer,
    "Weight" integer,
    "Act" integer,
    "Bck" integer,
    "Hrsp2Xx" bigint,
    "Hrsp5Xx" bigint,
    "Mode" character varying(16),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_HAProxyServerStatus" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "HAProxyServerStatus" IS 'A sample of one HAProxy backend server: its status, health check result, current sessions and queue, and its response code counts.';
```

## HAProxyServerStatus indexes

```sql
CREATE INDEX "IX_HAProxyServerStatus_CreatedDate" ON "HAProxyServerStatus" USING btree ("CreatedDate");
CREATE INDEX "IX_HAProxyServerStatus_PxName_Trgm" ON "HAProxyServerStatus" USING gin ((lower("PxName")) gin_trgm_ops);
CREATE INDEX "IX_HAProxyServerStatus_Status_Trgm" ON "HAProxyServerStatus" USING gin ((lower("Status")) gin_trgm_ops);
CREATE INDEX "IX_HAProxyServerStatus_SvName_Trgm" ON "HAProxyServerStatus" USING gin ((lower("SvName")) gin_trgm_ops);
```

## HAProxyServerStatus relationships

The HAProxyServerStatus table has no declared, mapped or by name relationships.

## HAProxyServerStatus code

The HAProxyServerStatus table is mapped by the class `Jube.Data.Poco.HaProxyServerStatus` in `Jube.Data/Poco/HaProxyServerStatus.cs`.
