---
layout: default
title: ArchiverWarning
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiverWarning

One row per archiver stage that ran slower than its warning threshold, naming the model, the entry and the stage, with how long it took. Written only when the threshold is breached, so an empty table means the archiver is keeping up.

The ArchiverWarning table is in the Archive area of the database schema and has 9 columns.

Dynamic SQL may read the ArchiverWarning table.

## ArchiverWarning columns

```sql
CREATE TABLE "ArchiverWarning" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "EntityAnalysisModelGuid" uuid,
    "EntityAnalysisModelName" character varying(255),
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "StageId" integer,
    -- Stage of the archiver pipeline the counter or warning belongs to. 1=Build archive JSON, 2=Case creation dispatch, 3=RDBMS archive write, 4=Bulk copy archive buffer.
    "DurationMicroseconds" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_ArchiverWarning" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ArchiverWarning" IS 'One row per archiver stage that ran slower than its warning threshold, naming the model, the entry and the stage, with how long it took. Written only when the threshold is breached, so an empty table means the archiver is keeping up.';
```

## ArchiverWarning indexes

```sql
CREATE INDEX "IX_ArchiverWarning_CreatedDate" ON "ArchiverWarning" USING btree ("CreatedDate");
CREATE INDEX "IX_ArchiverWarning_EntityAnalysisModelGuid" ON "ArchiverWarning" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_ArchiverWarning_OccurredDate" ON "ArchiverWarning" USING btree ("OccurredDate");
CREATE INDEX "IX_ArchiverWarning_StageId" ON "ArchiverWarning" USING btree ("StageId");
```

## ArchiverWarning relationships

The ArchiverWarning table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"ArchiverWarning"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the ArchiverWarning table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiverWarning {
        int Id PK
        uuid EntityAnalysisModelGuid
    }
    EntityAnalysisModel {
        uuid Guid
    }
    ArchiverWarning }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

## ArchiverWarning code

The ArchiverWarning table is mapped by the class `Jube.Data.Poco.ArchiverWarning` in `Jube.Data/Poco/ArchiverWarning.cs`.
