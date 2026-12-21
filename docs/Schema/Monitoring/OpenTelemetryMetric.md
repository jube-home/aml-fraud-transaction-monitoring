---
layout: default
title: OpenTelemetryMetric
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# OpenTelemetryMetric

Metrics received over OpenTelemetry, one row per instrument and tag set per sampling period, with count, sum, minimum and maximum.

The OpenTelemetryMetric table is in the Monitoring area of the database schema and has 11 columns.

Dynamic SQL may not read the OpenTelemetryMetric table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## OpenTelemetryMetric columns

```sql
CREATE TABLE "OpenTelemetryMetric" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "MetricName" character varying(255),
    "InstrumentType" character varying(32),
    "Tags" character varying(1024),
    "Count" bigint,
    "Sum" double precision,
    "Min" double precision,
    "Max" double precision,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_OpenTelemetryMetric" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "OpenTelemetryMetric" IS 'Metrics received over OpenTelemetry, one row per instrument and tag set per sampling period, with count, sum, minimum and maximum.';
```

## OpenTelemetryMetric indexes

```sql
CREATE INDEX "IX_OpenTelemetryMetric_CreatedDate" ON "OpenTelemetryMetric" USING btree ("CreatedDate");
CREATE INDEX "IX_OpenTelemetryMetric_MetricName_Trgm" ON "OpenTelemetryMetric" USING gin ((lower("MetricName")) gin_trgm_ops);
CREATE INDEX "IX_OpenTelemetryMetric_OccurredDate" ON "OpenTelemetryMetric" USING btree ("OccurredDate");
CREATE INDEX "IX_OpenTelemetryMetric_Tags_Trgm" ON "OpenTelemetryMetric" USING gin ((lower("Tags")) gin_trgm_ops);
```

## OpenTelemetryMetric relationships

The OpenTelemetryMetric table has no declared, mapped or by name relationships.

## OpenTelemetryMetric code

The OpenTelemetryMetric table is mapped by the class `Jube.Data.Poco.OpenTelemetryMetric` in `Jube.Data/Poco/OpenTelemetryMetric.cs`.
