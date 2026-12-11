---
layout: default
title: HttpProcessingCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HttpProcessingCounter

Request counts by endpoint family for one instance per sampling period, which is the front door view of load.

The HttpProcessingCounter table is in the Monitoring area of the database schema and has 12 columns.

Dynamic SQL may not read the HttpProcessingCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HttpProcessingCounter columns

```sql
CREATE TABLE "HttpProcessingCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" text,
    "CreatedDate" timestamp without time zone,
    "All" integer,
    "Model" integer,
    "AsynchronousModel" integer,
    "Tag" integer,
    "Error" integer,
    "Sanction" integer,
    "Callback" integer,
    "Exhaustive" integer,
    "CallbackTimeout" integer,
    CONSTRAINT "PK_HttpProcessingCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "HttpProcessingCounter" IS 'Request counts by endpoint family for one instance per sampling period, which is the front door view of load.';
```

## HttpProcessingCounter indexes

```sql
CREATE INDEX "IX_HttpProcessingCounter_CreatedDate" ON "HttpProcessingCounter" USING btree ("CreatedDate");
```

## HttpProcessingCounter relationships

The HttpProcessingCounter table has no declared, mapped or by name relationships.

## HttpProcessingCounter code

The HttpProcessingCounter table is mapped by the class `Jube.Data.Poco.HttpProcessingCounter` in `Jube.Data/Poco/HttpProcessingCounter.cs`.
