---
layout: default
title: DynamicSqlPerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DynamicSqlPerformanceCounter

Per consumer per node per minute, written only when there was activity: how many dynamic SQL statements (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) ran through the guarded read only executor, how many failed, timed out, were cancelled or hit a row cap, and how long they took. Never holds SQL text or parameter values.

The DynamicSqlPerformanceCounter table is in the Monitoring area of the database schema and has 12 columns.

Dynamic SQL may not read the DynamicSqlPerformanceCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DynamicSqlPerformanceCounter columns

```sql
CREATE TABLE "DynamicSqlPerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" character varying(255),
    -- Hostname of the node that wrote this row.
    "Consumer" character varying(255),
    -- Stable name of the caller that ran the statements, for example AskJooby, DashboardCard, CaseForm or Other.
    "CreatedDate" timestamp without time zone,
    -- UTC timestamp this row's one minute interval was written.
    "Executions" bigint,
    -- Statements executed in this interval, whatever the outcome.
    "Failures" bigint,
    -- Statements that failed for any reason other than a timeout or cancellation.
    "Timeouts" bigint,
    -- Statements stopped by the statement timeout (SQLSTATE 57014) or the client command timeout.
    "Cancellations" bigint,
    -- Statements cancelled by the caller, for example a closed browser tab or a shutdown.
    "RowLimitHits" bigint,
    -- Statements whose result was truncated or rejected by a row cap.
    "Rows" bigint,
    -- Rows returned across the statements in this interval.
    "TotalMilliseconds" bigint,
    -- Total milliseconds spent executing the statements; divide by Executions for the average.
    "MaximumMilliseconds" bigint,
    -- The slowest single statement in this interval, in milliseconds.
    CONSTRAINT "PK_DynamicSqlPerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DynamicSqlPerformanceCounter" IS 'Per consumer per node per minute, written only when there was activity: how many dynamic SQL statements (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) ran through the guarded read only executor, how many failed, timed out, were cancelled or hit a row cap, and how long they took. Never holds SQL text or parameter values.';
```

## DynamicSqlPerformanceCounter indexes

```sql
CREATE INDEX "IX_DynamicSqlPerformanceCounter_Consumer_CreatedDate" ON "DynamicSqlPerformanceCounter" USING btree ("Consumer", "CreatedDate");
CREATE INDEX "IX_DynamicSqlPerformanceCounter_Consumer_Trgm" ON "DynamicSqlPerformanceCounter" USING gin ((lower("Consumer")) gin_trgm_ops);
CREATE INDEX "IX_DynamicSqlPerformanceCounter_CreatedDate" ON "DynamicSqlPerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_DynamicSqlPerformanceCounter_Instance_Trgm" ON "DynamicSqlPerformanceCounter" USING gin ((lower("Instance")) gin_trgm_ops);
```

## DynamicSqlPerformanceCounter relationships

The DynamicSqlPerformanceCounter table has no declared, mapped or by name relationships.

## DynamicSqlPerformanceCounter code

The DynamicSqlPerformanceCounter table is mapped by the class `Jube.Data.Poco.DynamicSqlPerformanceCounter` in `Jube.Data/Poco/DynamicSqlPerformanceCounter.cs`.
