---
layout: default
title: EntityAnalysisModelAsynchronousQueueBalance
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelAsynchronousQueueBalance

Depth of the archive and activation watcher queues for one model on one instance at a point in time.

The EntityAnalysisModelAsynchronousQueueBalance table is in the Monitoring area of the database schema and has 7 columns.

Dynamic SQL may read the EntityAnalysisModelAsynchronousQueueBalance table.

## EntityAnalysisModelAsynchronousQueueBalance columns

```sql
CREATE TABLE "EntityAnalysisModelAsynchronousQueueBalance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" text,
    "CreatedDate" timestamp without time zone,
    "Archive" integer,
    "ActivationWatcher" integer,
    "EntityAnalysisModelGuid" uuid,
    "ImplicitAsyncOverdue" integer,
    CONSTRAINT "PK_EntityAnalysisModelAsynchronousQueueBalance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelAsynchronousQueueBalance" IS 'Depth of the archive and activation watcher queues for one model on one instance at a point in time.';
```

## EntityAnalysisModelAsynchronousQueueBalance indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelAsynchronousQueueBalance_CreatedDate" ON "EntityAnalysisModelAsynchronousQueueBalance" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisMo" ON "EntityAnalysisModelAsynchronousQueueBalance" USING btree ("EntityAnalysisModelGuid");
```

## EntityAnalysisModelAsynchronousQueueBalance relationships

The EntityAnalysisModelAsynchronousQueueBalance table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelAsynchronousQueueBalance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelAsynchronousQueueBalance table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelAsynchronousQueueBalance {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModelAsynchronousQueueBalance }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelAsynchronousQueueBalance code

The EntityAnalysisModelAsynchronousQueueBalance table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelAsynchronousQueueBalance` in `Jube.Data/Poco/EntityAnalysisModelAsynchronousQueueBalance.cs`.
