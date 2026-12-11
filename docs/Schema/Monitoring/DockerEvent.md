---
layout: default
title: DockerEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DockerEvent

Docker daemon events as they occurred, naming the actor and the action, for the infrastructure observability pages.

The DockerEvent table is in the Monitoring area of the database schema and has 9 columns.

Dynamic SQL may not read the DockerEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DockerEvent columns

```sql
CREATE TABLE "DockerEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "EventType" character varying(64),
    "Action" character varying(4096),
    "ActorId" character varying(255),
    "ActorName" character varying(255),
    "Scope" character varying(16),
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_DockerEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DockerEvent" IS 'Docker daemon events as they occurred, naming the actor and the action, for the infrastructure observability pages.';
```

## DockerEvent indexes

```sql
CREATE INDEX "IX_DockerEvent_Action_Trgm" ON "DockerEvent" USING gin ((lower("Action")) gin_trgm_ops);
CREATE INDEX "IX_DockerEvent_ActorName_Trgm" ON "DockerEvent" USING gin ((lower("ActorName")) gin_trgm_ops);
CREATE INDEX "IX_DockerEvent_EventType_Trgm" ON "DockerEvent" USING gin ((lower("EventType")) gin_trgm_ops);
CREATE INDEX "IX_DockerEvent_OccurredDate" ON "DockerEvent" USING btree ("OccurredDate");
```

## DockerEvent relationships

The DockerEvent table has no declared, mapped or by name relationships.

## DockerEvent code

The DockerEvent table is mapped by the class `Jube.Data.Poco.DockerEvent` in `Jube.Data/Poco/DockerEvent.cs`.
