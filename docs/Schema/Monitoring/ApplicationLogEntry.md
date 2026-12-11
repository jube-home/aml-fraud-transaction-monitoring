---
layout: default
title: ApplicationLogEntry
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ApplicationLogEntry

Application log lines captured from log4net into the database for the observability pages. One row per log event, with the level, the logger that raised it, the message and any exception. High volume and purged on a schedule, so it is a recent window rather than the whole history.

The ApplicationLogEntry table is in the Monitoring area of the database schema and has 9 columns.

Dynamic SQL may not read the ApplicationLogEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ApplicationLogEntry columns

```sql
CREATE TABLE "ApplicationLogEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Level" character varying(16),
    "LoggerName" character varying(1024),
    "ThreadContext" character varying(255),
    "Message" character varying(4096),
    "Exception" text,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_ApplicationLogEntry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ApplicationLogEntry" IS 'Application log lines captured from log4net into the database for the observability pages. One row per log event, with the level, the logger that raised it, the message and any exception. High volume and purged on a schedule, so it is a recent window rather than the whole history.';
```

## ApplicationLogEntry indexes

```sql
CREATE INDEX "IX_ApplicationLogEntry_CreatedDate" ON "ApplicationLogEntry" USING btree ("CreatedDate");
CREATE INDEX "IX_ApplicationLogEntry_Exception_Trgm" ON "ApplicationLogEntry" USING gin ((lower("Exception")) gin_trgm_ops);
CREATE INDEX "IX_ApplicationLogEntry_LoggerName_Trgm" ON "ApplicationLogEntry" USING gin ((lower("LoggerName")) gin_trgm_ops);
CREATE INDEX "IX_ApplicationLogEntry_Message_Trgm" ON "ApplicationLogEntry" USING gin ((lower("Message")) gin_trgm_ops);
CREATE INDEX "IX_ApplicationLogEntry_OccurredDate" ON "ApplicationLogEntry" USING btree ("OccurredDate");
```

## ApplicationLogEntry relationships

The ApplicationLogEntry table has no declared, mapped or by name relationships.

## ApplicationLogEntry code

The ApplicationLogEntry table is mapped by the class `Jube.Data.Poco.ApplicationLogEntry` in `Jube.Data/Poco/ApplicationLogEntry.cs`.
