---
layout: default
title: OpenTelemetryLogCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# OpenTelemetryLogCounter

A named regular expression counted against log output, which is how an arbitrary log pattern becomes a metric.

The OpenTelemetryLogCounter table is in the Monitoring area of the database schema and has 14 columns.

Dynamic SQL may not read the OpenTelemetryLogCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## OpenTelemetryLogCounter columns

```sql
CREATE TABLE "OpenTelemetryLogCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" character varying(255),
    "Regex" character varying(2000),
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" character varying(255),
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" character varying(255),
    "Version" integer,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Open Telemetry Log Counter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_OpenTelemetryLogCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "OpenTelemetryLogCounter" IS 'A named regular expression counted against log output, which is how an arbitrary log pattern becomes a metric.';
```

## OpenTelemetryLogCounter indexes

```sql
CREATE INDEX "IX_OpenTelemetryLogCounter_Name" ON "OpenTelemetryLogCounter" USING btree ("Name");
```

## OpenTelemetryLogCounter relationships

The OpenTelemetryLogCounter table has no declared, mapped or by name relationships.

## OpenTelemetryLogCounter code

The OpenTelemetryLogCounter table is mapped by the class `Jube.Data.Poco.OpenTelemetryLogCounter` in `Jube.Data/Poco/OpenTelemetryLogCounter.cs`.
