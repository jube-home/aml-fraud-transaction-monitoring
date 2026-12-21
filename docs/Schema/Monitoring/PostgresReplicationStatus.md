---
layout: default
title: PostgresReplicationStatus
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PostgresReplicationStatus

A sample of one replication connection: where the replica has got to, how far behind it is at each stage, and whether it is synchronous.

The PostgresReplicationStatus table is in the Monitoring area of the database schema and has 18 columns.

Dynamic SQL may not read the PostgresReplicationStatus table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PostgresReplicationStatus columns

```sql
CREATE TABLE "PostgresReplicationStatus" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Pid" integer,
    "UserName" character varying(255),
    "ApplicationName" character varying(255),
    "ClientAddress" character varying(64),
    "State" character varying(32),
    "SentLsn" character varying(32),
    "WriteLsn" character varying(32),
    "FlushLsn" character varying(32),
    "ReplayLsn" character varying(32),
    "WriteLagSeconds" double precision,
    "FlushLagSeconds" double precision,
    "ReplayLagSeconds" double precision,
    "SyncState" character varying(32),
    "SyncPriority" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_PostgresReplicationStatus" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PostgresReplicationStatus" IS 'A sample of one replication connection: where the replica has got to, how far behind it is at each stage, and whether it is synchronous.';
```

## PostgresReplicationStatus indexes

```sql
CREATE INDEX "IX_PostgresReplicationStatus_ApplicationName_Trgm" ON "PostgresReplicationStatus" USING gin ((lower("ApplicationName")) gin_trgm_ops);
CREATE INDEX "IX_PostgresReplicationStatus_ClientAddress_Trgm" ON "PostgresReplicationStatus" USING gin ((lower("ClientAddress")) gin_trgm_ops);
CREATE INDEX "IX_PostgresReplicationStatus_CreatedDate" ON "PostgresReplicationStatus" USING btree ("CreatedDate");
CREATE INDEX "IX_PostgresReplicationStatus_OccurredDate" ON "PostgresReplicationStatus" USING btree ("OccurredDate");
CREATE INDEX "IX_PostgresReplicationStatus_State_Trgm" ON "PostgresReplicationStatus" USING gin ((lower("State")) gin_trgm_ops);
CREATE INDEX "IX_PostgresReplicationStatus_SyncState_Trgm" ON "PostgresReplicationStatus" USING gin ((lower("SyncState")) gin_trgm_ops);
CREATE INDEX "IX_PostgresReplicationStatus_UserName_Trgm" ON "PostgresReplicationStatus" USING gin ((lower("UserName")) gin_trgm_ops);
```

## PostgresReplicationStatus relationships

The PostgresReplicationStatus table has no declared, mapped or by name relationships.

## PostgresReplicationStatus code

The PostgresReplicationStatus table is mapped by the class `Jube.Data.Poco.PostgresReplicationStatus` in `Jube.Data/Poco/PostgresReplicationStatus.cs`.
