---
layout: default
title: DotNetRuntimeMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DotNetRuntimeMetric

A sample of one process's .NET runtime: garbage collection counts, heap and working set, thread pool availability and queue length, lock contention, and the container limits it is running under. This is where a thread pool starvation or a memory problem is seen.

The DotNetRuntimeMetric table is in the Monitoring area of the database schema and has 32 columns.

Dynamic SQL may not read the DotNetRuntimeMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DotNetRuntimeMetric columns

DotNetRuntimeMetric: columns 1 to 16 of 32.

```sql
CREATE TABLE "DotNetRuntimeMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    "ProcessorCount" integer,
    "Gen0CollectionCount" integer,
    "Gen1CollectionCount" integer,
    "Gen2CollectionCount" integer,
    "TotalAllocatedBytes" bigint,
    "HeapSizeBytes" bigint,
    "FragmentedBytes" bigint,
    "MemoryLoadBytes" bigint,
    "HighMemoryLoadThresholdBytes" bigint,
    "WorkingSetBytes" bigint,
    "PrivateMemoryBytes" bigint,
    "ThreadCount" integer,
    "ThreadPoolWorkerThreadsAvailable" integer
);
COMMENT ON TABLE "DotNetRuntimeMetric" IS 'A sample of one process''s .NET runtime: garbage collection counts, heap and working set, thread pool availability and queue length, lock contention, and the container limits it is running under. This is where a thread pool starvation or a memory problem is seen.';
```

DotNetRuntimeMetric: columns 17 to 32 of 32.

```sql
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ThreadPoolWorkerThreadsMax" integer;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ThreadPoolCompletionPortThreadsAvailable" integer;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ThreadPoolCompletionPortThreadsMax" integer;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ThreadPoolQueueLength" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "CpuTimeMicroseconds" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "RuntimeAvailableMemoryBytes" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "RuntimeCommittedMemoryBytes" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ContainerCpuLimitCores" double precision;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ContainerCpuUsageMicroseconds" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ContainerCpuThrottledPeriods" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ContainerCpuThrottledMicroseconds" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ContainerMemoryLimitBytes" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ContainerMemoryUsageBytes" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "GcPauseTimeMicroseconds" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "LockContentionCount" bigint;
ALTER TABLE "DotNetRuntimeMetric" ADD COLUMN "ThreadPoolWorkerThreadsBusy" integer;
-- ThreadPool worker threads busy at the moment of the sample: ThreadPoolWorkerThreadsMax less ThreadPoolWorkerThreadsAvailable. Read beside ThreadPoolQueueLength to spot thread pool starvation.
```

DotNetRuntimeMetric: constraints.

```sql
ALTER TABLE "DotNetRuntimeMetric" ADD CONSTRAINT "PK_DotNetRuntimeMetric" PRIMARY KEY ("Id");
```

## DotNetRuntimeMetric indexes

```sql
CREATE INDEX "IX_DotNetRuntimeMetric_CreatedDate" ON "DotNetRuntimeMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_DotNetRuntimeMetric_Instance_Trgm" ON "DotNetRuntimeMetric" USING gin ((lower("Instance")) gin_trgm_ops);
```

## DotNetRuntimeMetric relationships

The DotNetRuntimeMetric table has no declared, mapped or by name relationships.

## DotNetRuntimeMetric code

The DotNetRuntimeMetric table is mapped by the class `Jube.Data.Poco.DotNetRuntimeMetric` in `Jube.Data/Poco/DotNetRuntimeMetric.cs`.
