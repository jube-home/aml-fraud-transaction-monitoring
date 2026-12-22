---
layout: default
title: DockerContainerMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DockerContainerMetric

A sample of one container's state and resource use at a point in time, for the infrastructure observability pages.

The DockerContainerMetric table is in the Monitoring area of the database schema and has 25 columns.

Dynamic SQL may not read the DockerContainerMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DockerContainerMetric columns

```sql
CREATE TABLE "DockerContainerMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "ContainerId" character varying(64),
    "Name" character varying(255),
    "Image" character varying(255),
    "State" character varying(32),
    "Status" character varying(255),
    "RestartCount" integer,
    "OomKilled" boolean,
    "ExitCode" integer,
    "StartedAt" timestamp without time zone,
    "HealthStatus" character varying(32),
    "CpuUsagePercent" double precision,
    "OnlineCpus" integer,
    "MemoryUsageBytes" bigint,
    "MemoryLimitBytes" bigint,
    "MemoryPercent" double precision,
    "NetworkRxBytes" bigint,
    "NetworkTxBytes" bigint,
    "BlockReadBytes" bigint,
    "BlockWriteBytes" bigint,
    "PidsCurrent" integer,
    "PidsLimit" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_DockerContainerMetric" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DockerContainerMetric" IS 'A sample of one container''s state and resource use at a point in time, for the infrastructure observability pages.';
```

## DockerContainerMetric indexes

```sql
CREATE INDEX "IX_DockerContainerMetric_CreatedDate" ON "DockerContainerMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_DockerContainerMetric_Image_Trgm" ON "DockerContainerMetric" USING gin ((lower("Image")) gin_trgm_ops);
CREATE INDEX "IX_DockerContainerMetric_Name_Trgm" ON "DockerContainerMetric" USING gin ((lower("Name")) gin_trgm_ops);
CREATE INDEX "IX_DockerContainerMetric_OccurredDate" ON "DockerContainerMetric" USING btree ("OccurredDate");
CREATE INDEX "IX_DockerContainerMetric_State_Trgm" ON "DockerContainerMetric" USING gin ((lower("State")) gin_trgm_ops);
CREATE INDEX "IX_DockerContainerMetric_Status_Trgm" ON "DockerContainerMetric" USING gin ((lower("Status")) gin_trgm_ops);
```

## DockerContainerMetric relationships

The DockerContainerMetric table has no declared, mapped or by name relationships.

## DockerContainerMetric code

The DockerContainerMetric table is mapped by the class `Jube.Data.Poco.DockerContainerMetric` in `Jube.Data/Poco/DockerContainerMetric.cs`.
