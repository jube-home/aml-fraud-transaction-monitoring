---
layout: default
title: DockerHostMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DockerHostMetric

A sample of the Docker host as a whole: its version and capacity, how many containers are in each state, and how much disk the images, containers and volumes occupy.

The DockerHostMetric table is in the Monitoring area of the database schema and has 22 columns.

Dynamic SQL may not read the DockerHostMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DockerHostMetric columns

```sql
CREATE TABLE "DockerHostMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ContainersTotal" integer,
    "ContainersRunning" integer,
    "ContainersPaused" integer,
    "ContainersStopped" integer,
    "ImagesCount" integer,
    "NCpu" integer,
    "MemTotalBytes" bigint,
    "DockerVersion" character varying(32),
    "ApiVersion" character varying(32),
    "KernelVersion" character varying(64),
    "OperatingSystem" character varying(255),
    "OsType" character varying(32),
    "Architecture" character varying(32),
    "LayersSizeBytes" bigint,
    "ImagesSizeBytes" bigint,
    "ReclaimableImagesBytes" bigint,
    "ContainersDiskBytes" bigint,
    "VolumesSizeBytes" bigint,
    "BuildCacheSizeBytes" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_DockerHostMetric" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DockerHostMetric" IS 'A sample of the Docker host as a whole: its version and capacity, how many containers are in each state, and how much disk the images, containers and volumes occupy.';
```

## DockerHostMetric indexes

```sql
CREATE INDEX "IX_DockerHostMetric_CreatedDate" ON "DockerHostMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_DockerHostMetric_Instance_Trgm" ON "DockerHostMetric" USING gin ((lower("Instance")) gin_trgm_ops);
CREATE INDEX "IX_DockerHostMetric_OperatingSystem_Trgm" ON "DockerHostMetric" USING gin ((lower("OperatingSystem")) gin_trgm_ops);
```

## DockerHostMetric relationships

The DockerHostMetric table has no declared, mapped or by name relationships.

## DockerHostMetric code

The DockerHostMetric table is mapped by the class `Jube.Data.Poco.DockerHostMetric` in `Jube.Data/Poco/DockerHostMetric.cs`.
