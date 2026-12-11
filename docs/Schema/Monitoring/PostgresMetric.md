---
layout: default
title: PostgresMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PostgresMetric

A sample of the Postgres instance as a whole: connections, transaction and row throughput, cache hit ratio, deadlocks, temporary file use, replication lag and database size. This is the starting point for a database health question.

The PostgresMetric table is in the Monitoring area of the database schema and has 25 columns.

Dynamic SQL may not read the PostgresMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PostgresMetric columns

```sql
CREATE TABLE "PostgresMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "ActiveConnections" integer,
    "TransactionsCommitted" bigint,
    "TransactionsRolledBack" bigint,
    "BlocksRead" bigint,
    "BlocksHit" bigint,
    "CacheHitRatioPercent" double precision,
    "RowsReturned" bigint,
    "RowsFetched" bigint,
    "RowsInserted" bigint,
    "RowsUpdated" bigint,
    "RowsDeleted" bigint,
    "Deadlocks" bigint,
    "TempFilesCreated" bigint,
    "TempBytesWritten" bigint,
    "Conflicts" bigint,
    "IsInRecovery" boolean,
    "ReplicationLagSeconds" double precision,
    "ReplicaCount" integer,
    "DatabaseSizeBytes" bigint,
    "LongestRunningQuerySeconds" double precision,
    "WaitingBackends" integer,
    "WalBytesGenerated" bigint,
    CONSTRAINT "PK_PostgresMetric" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PostgresMetric" IS 'A sample of the Postgres instance as a whole: connections, transaction and row throughput, cache hit ratio, deadlocks, temporary file use, replication lag and database size. This is the starting point for a database health question.';
```

## PostgresMetric indexes

```sql
CREATE INDEX "IX_PostgresMetric_CreatedDate" ON "PostgresMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_PostgresMetric_Instance_Trgm" ON "PostgresMetric" USING gin ((lower("Instance")) gin_trgm_ops);
```

## PostgresMetric relationships

The PostgresMetric table has no declared, mapped or by name relationships.

## PostgresMetric code

The PostgresMetric table is mapped by the class `Jube.Data.Poco.PostgresMetric` in `Jube.Data/Poco/PostgresMetric.cs`.
