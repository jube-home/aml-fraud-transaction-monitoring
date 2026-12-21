---
layout: default
title: OpenTelemetryExclude
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# OpenTelemetryExclude

Names excluded from OpenTelemetry collection, which is how a noisy instrument is silenced without changing code.

The OpenTelemetryExclude table is in the Monitoring area of the database schema and has 13 columns.

Dynamic SQL may not read the OpenTelemetryExclude table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## OpenTelemetryExclude columns

```sql
CREATE TABLE "OpenTelemetryExclude" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" character varying(255),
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
    -- Optional free text the user enters to describe what this Open Telemetry Exclude is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_OpenTelemetryExclude" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "OpenTelemetryExclude" IS 'Names excluded from OpenTelemetry collection, which is how a noisy instrument is silenced without changing code.';
```

## OpenTelemetryExclude indexes

```sql
CREATE INDEX "IX_OpenTelemetryExclude_Name" ON "OpenTelemetryExclude" USING btree ("Name");
```

## OpenTelemetryExclude relationships

The OpenTelemetryExclude table has no declared, mapped or by name relationships.

## OpenTelemetryExclude code

The OpenTelemetryExclude table is mapped by the class `Jube.Data.Poco.OpenTelemetryExclude` in `Jube.Data/Poco/OpenTelemetryExclude.cs`.
