---
layout: default
title: EntityAnalysisModelStagePerformanceCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelStagePerformanceCounter

Timing for each stage of model invocation on one instance, aggregated per sampling period. StageId names the stage.

The EntityAnalysisModelStagePerformanceCounter table is in the Monitoring area of the database schema and has 9 columns.

Dynamic SQL may read the EntityAnalysisModelStagePerformanceCounter table.

## EntityAnalysisModelStagePerformanceCounter columns

```sql
CREATE TABLE "EntityAnalysisModelStagePerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid,
    "StageId" integer,
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "InvokeCount" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_EntityAnalysisModelStagePerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelStagePerformanceCounter" IS 'Timing for each stage of model invocation on one instance, aggregated per sampling period. StageId names the stage.';
```

## EntityAnalysisModelStagePerformanceCounter indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelStagePerformanceCounter_CreatedDate" ON "EntityAnalysisModelStagePerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelStagePerformanceCounter_EntityAnalysisMod" ON "EntityAnalysisModelStagePerformanceCounter" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_EntityAnalysisModelStagePerformanceCounter_StageId" ON "EntityAnalysisModelStagePerformanceCounter" USING btree ("StageId");
```

## EntityAnalysisModelStagePerformanceCounter relationships

The EntityAnalysisModelStagePerformanceCounter table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelStagePerformanceCounter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelStagePerformanceCounter {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelStagePerformanceCounter }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelStagePerformanceCounter code

The EntityAnalysisModelStagePerformanceCounter table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelStagePerformanceCounter` in `Jube.Data/Poco/EntityAnalysisModelStagePerformanceCounter.cs`.
