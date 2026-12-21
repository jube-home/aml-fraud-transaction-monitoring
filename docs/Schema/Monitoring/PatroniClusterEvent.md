---
layout: default
title: PatroniClusterEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PatroniClusterEvent

Changes observed in the Patroni cluster, such as a leader change, with the previous and new value and the timeline it happened on.

The PatroniClusterEvent table is in the Monitoring area of the database schema and has 12 columns.

Dynamic SQL may not read the PatroniClusterEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PatroniClusterEvent columns

```sql
CREATE TABLE "PatroniClusterEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Scope" character varying(255),
    "Name" character varying(255),
    "EventTypeId" integer,
    "PreviousValue" character varying(255),
    "NewValue" character varying(255),
    "Reason" character varying(255),
    "TimelineId" integer,
    "LsnBytes" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_PatroniClusterEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PatroniClusterEvent" IS 'Changes observed in the Patroni cluster, such as a leader change, with the previous and new value and the timeline it happened on.';
```

## PatroniClusterEvent indexes

```sql
CREATE INDEX "IX_PatroniClusterEvent_CreatedDate" ON "PatroniClusterEvent" USING btree ("CreatedDate");
CREATE INDEX "IX_PatroniClusterEvent_EventTypeId" ON "PatroniClusterEvent" USING btree ("EventTypeId");
CREATE INDEX "IX_PatroniClusterEvent_Name_Trgm" ON "PatroniClusterEvent" USING gin ((lower("Name")) gin_trgm_ops);
CREATE INDEX "IX_PatroniClusterEvent_NewValue_Trgm" ON "PatroniClusterEvent" USING gin ((lower("NewValue")) gin_trgm_ops);
CREATE INDEX "IX_PatroniClusterEvent_OccurredDate" ON "PatroniClusterEvent" USING btree ("OccurredDate");
CREATE INDEX "IX_PatroniClusterEvent_PreviousValue_Trgm" ON "PatroniClusterEvent" USING gin ((lower("PreviousValue")) gin_trgm_ops);
CREATE INDEX "IX_PatroniClusterEvent_Reason_Trgm" ON "PatroniClusterEvent" USING gin ((lower("Reason")) gin_trgm_ops);
CREATE INDEX "IX_PatroniClusterEvent_Scope_Trgm" ON "PatroniClusterEvent" USING gin ((lower("Scope")) gin_trgm_ops);
```

## PatroniClusterEvent relationships

The PatroniClusterEvent table has no declared, mapped or by name relationships.

## PatroniClusterEvent code

The PatroniClusterEvent table is mapped by the class `Jube.Data.Poco.PatroniClusterEvent` in `Jube.Data/Poco/PatroniClusterEvent.cs`.
