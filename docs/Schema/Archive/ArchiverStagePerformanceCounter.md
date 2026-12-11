---
layout: default
title: ArchiverStagePerformanceCounter
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiverStagePerformanceCounter

Timing for each stage of the archiver background task on one engine instance, aggregated into a count, a total and a minimum and maximum in microseconds per sampling period. StageId names the stage.

The ArchiverStagePerformanceCounter table is in the Archive area of the database schema and has 9 columns.

Dynamic SQL may read the ArchiverStagePerformanceCounter table.

## ArchiverStagePerformanceCounter columns

```sql
CREATE TABLE "ArchiverStagePerformanceCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGuid" uuid,
    "StageId" integer,
    -- Stage of the archiver pipeline the counter or warning belongs to. 1=Build archive JSON, 2=Case creation dispatch, 3=RDBMS archive write, 4=Bulk copy archive buffer.
    "TotalMicroseconds" bigint,
    "MinMicroseconds" bigint,
    "MaxMicroseconds" bigint,
    "InvokeCount" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_ArchiverStagePerformanceCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ArchiverStagePerformanceCounter" IS 'Timing for each stage of the archiver background task on one engine instance, aggregated into a count, a total and a minimum and maximum in microseconds per sampling period. StageId names the stage.';
```

## ArchiverStagePerformanceCounter indexes

```sql
CREATE INDEX "IX_ArchiverStagePerformanceCounter_CreatedDate" ON "ArchiverStagePerformanceCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_ArchiverStagePerformanceCounter_EntityAnalysisModelGuid" ON "ArchiverStagePerformanceCounter" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_ArchiverStagePerformanceCounter_StageId" ON "ArchiverStagePerformanceCounter" USING btree ("StageId");
```

## ArchiverStagePerformanceCounter relationships

The ArchiverStagePerformanceCounter table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"ArchiverStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the ArchiverStagePerformanceCounter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiverStagePerformanceCounter {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModel {
        uuid Guid
    }
    ArchiverStagePerformanceCounter }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## ArchiverStagePerformanceCounter code

The ArchiverStagePerformanceCounter table is mapped by the class `Jube.Data.Poco.ArchiverStagePerformanceCounter` in `Jube.Data/Poco/ArchiverStagePerformanceCounter.cs`.
