---
layout: default
title: PostgresLogEntry
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PostgresLogEntry

Postgres server log lines captured for the database observability pages.

The PostgresLogEntry table is in the Monitoring area of the database schema and has 7 columns.

Dynamic SQL may not read the PostgresLogEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PostgresLogEntry columns

```sql
CREATE TABLE "PostgresLogEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Level" character varying(16),
    "Pid" integer,
    "Message" character varying(4096),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_PostgresLogEntry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PostgresLogEntry" IS 'Postgres server log lines captured for the database observability pages.';
```

## PostgresLogEntry indexes

```sql
CREATE INDEX "IX_PostgresLogEntry_CreatedDate" ON "PostgresLogEntry" USING btree ("CreatedDate");
CREATE INDEX "IX_PostgresLogEntry_Level_Trgm" ON "PostgresLogEntry" USING gin ((lower("Level")) gin_trgm_ops);
CREATE INDEX "IX_PostgresLogEntry_Message_Trgm" ON "PostgresLogEntry" USING gin ((lower("Message")) gin_trgm_ops);
CREATE INDEX "IX_PostgresLogEntry_OccurredDate" ON "PostgresLogEntry" USING btree ("OccurredDate");
```

## PostgresLogEntry relationships

The PostgresLogEntry table has no declared, mapped or by name relationships.

## PostgresLogEntry code

The PostgresLogEntry table is mapped by the class `Jube.Data.Poco.PostgresLogEntry` in `Jube.Data/Poco/PostgresLogEntry.cs`.
