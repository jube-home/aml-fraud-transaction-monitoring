---
layout: default
title: ContainerLogEntry
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ContainerLogEntry

Log lines captured from container standard output and standard error for the observability pages, one row per line, with the container it came from.

The ContainerLogEntry table is in the Monitoring area of the database schema and has 7 columns.

Dynamic SQL may not read the ContainerLogEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ContainerLogEntry columns

```sql
CREATE TABLE "ContainerLogEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "ContainerName" character varying(255),
    "StreamTypeId" integer,
    "Message" character varying(4096),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_ContainerLogEntry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ContainerLogEntry" IS 'Log lines captured from container standard output and standard error for the observability pages, one row per line, with the container it came from.';
```

## ContainerLogEntry indexes

```sql
CREATE INDEX "IX_ContainerLogEntry_ContainerName_Trgm" ON "ContainerLogEntry" USING gin ((lower("ContainerName")) gin_trgm_ops);
CREATE INDEX "IX_ContainerLogEntry_CreatedDate" ON "ContainerLogEntry" USING btree ("CreatedDate");
CREATE INDEX "IX_ContainerLogEntry_Message_Trgm" ON "ContainerLogEntry" USING gin ((lower("Message")) gin_trgm_ops);
CREATE INDEX "IX_ContainerLogEntry_OccurredDate" ON "ContainerLogEntry" USING btree ("OccurredDate");
CREATE INDEX "IX_ContainerLogEntry_StreamTypeId" ON "ContainerLogEntry" USING btree ("StreamTypeId");
```

## ContainerLogEntry relationships

The ContainerLogEntry table has no declared, mapped or by name relationships.

## ContainerLogEntry code

The ContainerLogEntry table is mapped by the class `Jube.Data.Poco.ContainerLogEntry` in `Jube.Data/Poco/ContainerLogEntry.cs`.
