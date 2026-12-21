---
layout: default
title: EtcdClusterEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EtcdClusterEvent

Changes observed in the etcd cluster backing Patroni, with the previous and new value, for the cluster orchestration pages.

The EtcdClusterEvent table is in the Monitoring area of the database schema and has 10 columns.

Dynamic SQL may not read the EtcdClusterEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EtcdClusterEvent columns

```sql
CREATE TABLE "EtcdClusterEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Endpoint" character varying(255),
    "MemberId" character varying(32),
    "Name" character varying(255),
    "EventTypeId" integer,
    "PreviousValue" character varying(255),
    "NewValue" character varying(255),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_EtcdClusterEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EtcdClusterEvent" IS 'Changes observed in the etcd cluster backing Patroni, with the previous and new value, for the cluster orchestration pages.';
```

## EtcdClusterEvent indexes

```sql
CREATE INDEX "IX_EtcdClusterEvent_CreatedDate" ON "EtcdClusterEvent" USING btree ("CreatedDate");
CREATE INDEX "IX_EtcdClusterEvent_Endpoint_Trgm" ON "EtcdClusterEvent" USING gin ((lower("Endpoint")) gin_trgm_ops);
CREATE INDEX "IX_EtcdClusterEvent_EventTypeId" ON "EtcdClusterEvent" USING btree ("EventTypeId");
CREATE INDEX "IX_EtcdClusterEvent_Name_Trgm" ON "EtcdClusterEvent" USING gin ((lower("Name")) gin_trgm_ops);
CREATE INDEX "IX_EtcdClusterEvent_NewValue_Trgm" ON "EtcdClusterEvent" USING gin ((lower("NewValue")) gin_trgm_ops);
CREATE INDEX "IX_EtcdClusterEvent_OccurredDate" ON "EtcdClusterEvent" USING btree ("OccurredDate");
CREATE INDEX "IX_EtcdClusterEvent_PreviousValue_Trgm" ON "EtcdClusterEvent" USING gin ((lower("PreviousValue")) gin_trgm_ops);
```

## EtcdClusterEvent relationships

The EtcdClusterEvent table has no declared, mapped or by name relationships.

## EtcdClusterEvent code

The EtcdClusterEvent table is mapped by the class `Jube.Data.Poco.EtcdClusterEvent` in `Jube.Data/Poco/EtcdClusterEvent.cs`.
