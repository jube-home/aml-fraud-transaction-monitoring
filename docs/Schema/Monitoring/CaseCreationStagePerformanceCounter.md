---
layout: default
title: CaseCreationStagePerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseCreationStagePerformanceCounter

Timing for each stage of case creation on one instance, aggregated per sampling period. StageId names the stage.

The CaseCreationStagePerformanceCounter table is in the Monitoring area of the database schema and has 8 columns.

Dynamic SQL may not read the CaseCreationStagePerformanceCounter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseCreationStagePerformanceCounter columns

```sql
CREATE TABLE "CaseCreationStagePerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "StageId" integer,
    -- Stage of case creation the counter or warning belongs to. 1=Existing case priority lookup, 2=Workflow status lookup and persist, 3=Notification, 4=HTTP endpoint.
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "InvokeCount" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_CaseCreationStagePerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseCreationStagePerformanceCounter" IS 'Timing for each stage of case creation on one instance, aggregated per sampling period. StageId names the stage.';
```

## CaseCreationStagePerformanceCounter indexes

```sql
CREATE INDEX "IX_CaseCreationStagePerformanceCounter_CreatedDate" ON "CaseCreationStagePerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_CaseCreationStagePerformanceCounter_StageId" ON "CaseCreationStagePerformanceCounter" USING btree ("StageId");
```

## CaseCreationStagePerformanceCounter relationships

The CaseCreationStagePerformanceCounter table has no declared, mapped or by name relationships.

## CaseCreationStagePerformanceCounter code

The CaseCreationStagePerformanceCounter table is mapped by the class `Jube.Data.Poco.CaseCreationStagePerformanceCounter` in `Jube.Data/Poco/CaseCreationStagePerformanceCounter.cs`.
