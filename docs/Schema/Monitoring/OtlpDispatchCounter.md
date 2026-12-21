---
layout: default
title: OtlpDispatchCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# OtlpDispatchCounter

How the OpenTelemetry exporter itself is faring per signal: how many dispatches succeeded, failed or were dropped, and how long they took. A rising DroppedCount means telemetry is being lost in transit.

The OtlpDispatchCounter table is in the Monitoring area of the database schema and has 12 columns.

Dynamic SQL may not read the OtlpDispatchCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## OtlpDispatchCounter columns

```sql
CREATE TABLE "OtlpDispatchCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SignalId" integer,
    "Count" bigint,
    "SuccessCount" bigint,
    "FailureCount" bigint,
    "ItemCount" bigint,
    "DroppedCount" bigint,
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_OtlpDispatchCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "OtlpDispatchCounter" IS 'How the OpenTelemetry exporter itself is faring per signal: how many dispatches succeeded, failed or were dropped, and how long they took. A rising DroppedCount means telemetry is being lost in transit.';
```

## OtlpDispatchCounter indexes

```sql
CREATE INDEX "IX_OtlpDispatchCounter_CreatedDate" ON "OtlpDispatchCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_OtlpDispatchCounter_SignalId" ON "OtlpDispatchCounter" USING btree ("SignalId");
```

## OtlpDispatchCounter relationships

The OtlpDispatchCounter table has no declared, mapped or by name relationships.

## OtlpDispatchCounter code

The OtlpDispatchCounter table is mapped by the class `Jube.Data.Poco.OtlpDispatchCounter` in `Jube.Data/Poco/OtlpDispatchCounter.cs`.
