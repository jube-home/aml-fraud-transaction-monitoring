---
layout: default
title: EntityAnalysisModelResponseTimePipelineCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelResponseTimePipelineCounter

Timing and allocation for each stage of the invocation pipeline in sequence, for one model on one instance, which is how the time inside a single invocation is attributed stage by stage.

The EntityAnalysisModelResponseTimePipelineCounter table is in the Monitoring area of the database schema and has 13 columns.

Dynamic SQL may read the EntityAnalysisModelResponseTimePipelineCounter table.

## EntityAnalysisModelResponseTimePipelineCounter columns

```sql
CREATE TABLE "EntityAnalysisModelResponseTimePipelineCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid,
    "StageId" integer,
    "SequenceNumber" integer,
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "TotalAllocatedBytes" bigint,
    "MinAllocatedBytes" bigint,
    "MaxAllocatedBytes" bigint,
    "InvokeCount" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_EntityAnalysisModelResponseTimePipelineCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelResponseTimePipelineCounter" IS 'Timing and allocation for each stage of the invocation pipeline in sequence, for one model on one instance, which is how the time inside a single invocation is attributed stage by stage.';
```

## EntityAnalysisModelResponseTimePipelineCounter indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelResponseTimePipelineCounter_CreatedDate" ON "EntityAnalysisModelResponseTimePipelineCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelResponseTimePipelineCounter_EntityAnalysi" ON "EntityAnalysisModelResponseTimePipelineCounter" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelResponseTimePipelineCounter_StageId" ON "EntityAnalysisModelResponseTimePipelineCounter" USING btree ("StageId");
```

## EntityAnalysisModelResponseTimePipelineCounter relationships

The EntityAnalysisModelResponseTimePipelineCounter table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelResponseTimePipelineCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelResponseTimePipelineCounter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelResponseTimePipelineCounter {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelResponseTimePipelineCounter }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelResponseTimePipelineCounter code

The EntityAnalysisModelResponseTimePipelineCounter table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelResponseTimePipelineCounter` in `Jube.Data/Poco/EntityAnalysisModelResponseTimePipelineCounter.cs`.
