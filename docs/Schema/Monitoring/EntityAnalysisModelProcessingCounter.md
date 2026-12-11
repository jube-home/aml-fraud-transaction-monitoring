---
layout: default
title: EntityAnalysisModelProcessingCounter
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelProcessingCounter

The headline throughput counters for one model on one instance per sampling period: invocations, gateway matches, elevations and the limits that were hit, the implicit asynchronous outcomes, and the fastest and slowest response. This is the table a throughput or latency question should start from.

The EntityAnalysisModelProcessingCounter table is in the Monitoring area of the database schema and has 20 columns.

Dynamic SQL may read the EntityAnalysisModelProcessingCounter table.

## EntityAnalysisModelProcessingCounter columns

```sql
CREATE TABLE "EntityAnalysisModelProcessingCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Instance" text,
    "ModelInvoke" integer,
    "GatewayMatch" integer,
    "ResponseElevation" integer,
    "ResponseElevationSum" double precision,
    "ResponseElevationValueLimit" integer,
    "ResponseElevationLimit" integer,
    "ActivationWatcher" integer,
    "ResponseElevationValueGatewayLimit" integer,
    "EntityAnalysisModelGuid" uuid,
    "ImplicitAsyncInvoke" integer,
    "ImplicitAsyncTimeout" integer,
    "ImplicitAsyncCompletedAfterTimeout" integer,
    "ImplicitAsyncFaultedAfterTimeout" integer,
    "MinResponseTimeMicroseconds" bigint,
    "MaxResponseTimeMicroseconds" bigint,
    "ArchiveWalPendingCount" integer,
    "ModelTotalResponseTime" bigint,
    CONSTRAINT "PK_EntityAnalysisModelProcessingCounter" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelProcessingCounter" IS 'The headline throughput counters for one model on one instance per sampling period: invocations, gateway matches, elevations and the limits that were hit, the implicit asynchronous outcomes, and the fastest and slowest response. This is the table a throughput or latency question should start from.';
```

## EntityAnalysisModelProcessingCounter indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelProcessingCounter_CreatedDate" ON "EntityAnalysisModelProcessingCounter" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelProcessingCounter_EntityAnalysisModelGuid" ON "EntityAnalysisModelProcessingCounter" USING btree ("EntityAnalysisModelGuid");
```

## EntityAnalysisModelProcessingCounter relationships

The EntityAnalysisModelProcessingCounter table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelProcessingCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelProcessingCounter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelProcessingCounter {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelProcessingCounter }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelProcessingCounter code

The EntityAnalysisModelProcessingCounter table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelProcessingCounter` in `Jube.Data/Poco/EntityAnalysisModelProcessingCounter.cs`.
