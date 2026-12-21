---
layout: default
title: BackgroundJobPerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# BackgroundJobPerformanceCounter

One row per background job per node per minute, written even when the job did nothing so that a dead or stuck job is visible instead of absent. Read Alive and RunningMilliseconds first: Alive 0 means the loop or service has ended or faulted, and a large RunningMilliseconds means the cycle in flight has been running that long.

The BackgroundJobPerformanceCounter table is in the Monitoring area of the database schema and has 18 columns.

Dynamic SQL may not read the BackgroundJobPerformanceCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## BackgroundJobPerformanceCounter columns

```sql
CREATE TABLE "BackgroundJobPerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" character varying(255),
    -- Hostname of the node that wrote this row.
    "Job" character varying(255),
    -- Stable name of the background job, for example CachePruneTask, GraphJobs:Build or Purge:OpenTelemetryMetric.
    "CreatedDate" timestamp without time zone,
    -- UTC timestamp this row's one minute sample was written.
    "Alive" integer,
    -- 1 while the job's loop or service is running, 0 once it has ended or faulted. A 0 on a job that should run forever is a dead job; see LastError.
    "Workers" integer,
    -- How many loops or tasks sharing this job name are still running at sample time.
    "Runs" bigint,
    -- Cycles or items completed in this minute, successful or not.
    "Failures" bigint,
    -- Runs in this minute that failed.
    "Skipped" bigint,
    -- Runs in this minute that had nothing to do or deferred their work.
    "Items" bigint,
    -- Things processed in this minute, for example rows purged, events drained or messages relayed.
    "TotalMilliseconds" bigint,
    -- Total milliseconds spent in runs that completed in this minute; divide by Runs for the average.
    "MaximumMilliseconds" bigint,
    -- The slowest single run that completed in this minute, in milliseconds.
    "RunningMilliseconds" bigint,
    -- How long the oldest run still in flight has been running at sample time, in milliseconds; 0 when none is in flight. This is the stuck detector.
    "ConsecutiveFailures" integer,
    -- How many runs in a row have failed up to sample time; resets on the next success.
    "LastStartedDate" timestamp without time zone,
    -- UTC time the most recent run started, if any since the node started.
    "LastCompletedDate" timestamp without time zone,
    -- UTC time the most recent run finished, if any since the node started.
    "LastFailedDate" timestamp without time zone,
    -- UTC time of the most recent failure or unexpected end, if any since the node started.
    "LastError" character varying(500),
    -- Category of the most recent failure followed by a reference to the application log line that carries the full exception, for example DatabaseTimeout (ref 1a2b3c4d). Never the exception text.
    CONSTRAINT "PK_BackgroundJobPerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "BackgroundJobPerformanceCounter" IS 'One row per background job per node per minute, written even when the job did nothing so that a dead or stuck job is visible instead of absent. Read Alive and RunningMilliseconds first: Alive 0 means the loop or service has ended or faulted, and a large RunningMilliseconds means the cycle in flight has been running that long.';
```

## BackgroundJobPerformanceCounter indexes

```sql
CREATE INDEX "IX_BackgroundJobPerformanceCounter_CreatedDate" ON "BackgroundJobPerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_BackgroundJobPerformanceCounter_Instance_Trgm" ON "BackgroundJobPerformanceCounter" USING gin ((lower("Instance")) gin_trgm_ops);
CREATE INDEX "IX_BackgroundJobPerformanceCounter_Job_CreatedDate" ON "BackgroundJobPerformanceCounter" USING btree ("Job", "CreatedDate");
CREATE INDEX "IX_BackgroundJobPerformanceCounter_Job_Trgm" ON "BackgroundJobPerformanceCounter" USING gin ((lower("Job")) gin_trgm_ops);
```

## BackgroundJobPerformanceCounter relationships

The BackgroundJobPerformanceCounter table has no declared, mapped or by name relationships.

## BackgroundJobPerformanceCounter code

The BackgroundJobPerformanceCounter table is mapped by the class `Jube.Data.Poco.BackgroundJobPerformanceCounter` in `Jube.Data/Poco/BackgroundJobPerformanceCounter.cs`.
