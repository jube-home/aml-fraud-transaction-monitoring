---
layout: default
title: CaptureQueueHealth
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaptureQueueHealth

Depth and dropped count for each in memory capture queue feeding the observability tables, sampled per instance. A rising DroppedCount means samples are being discarded because the writer cannot keep up, so the observability tables are incomplete for that period.

The CaptureQueueHealth table is in the Monitoring area of the database schema and has 6 columns.

Dynamic SQL may not read the CaptureQueueHealth table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaptureQueueHealth columns

```sql
CREATE TABLE "CaptureQueueHealth" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "QueueId" integer,
    -- Which capture queue the health sample is for. 1=Model invoke warning, 2=Case creation warning, 3=Archiver warning, 4=Redis sentinel event, 5=Redis connection event, 6=OpenTelemetry metric.
    "QueueDepth" integer,
    "DroppedCount" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_CaptureQueueHealth" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaptureQueueHealth" IS 'Depth and dropped count for each in memory capture queue feeding the observability tables, sampled per instance. A rising DroppedCount means samples are being discarded because the writer cannot keep up, so the observability tables are incomplete for that period.';
```

## CaptureQueueHealth indexes

```sql
CREATE INDEX "IX_CaptureQueueHealth_CreatedDate" ON "CaptureQueueHealth" USING btree ("CreatedDate");
CREATE INDEX "IX_CaptureQueueHealth_QueueId" ON "CaptureQueueHealth" USING btree ("QueueId");
```

## CaptureQueueHealth relationships

The CaptureQueueHealth table has no declared, mapped or by name relationships.

## CaptureQueueHealth code

The CaptureQueueHealth table is mapped by the class `Jube.Data.Poco.CaptureQueueHealth` in `Jube.Data/Poco/CaptureQueueHealth.cs`.
