---
layout: default
title: ExhaustiveSearchInstanceVariableHistogramAnomaly
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableHistogramAnomaly

The binned distribution of one variable over the anomalous rows.

The ExhaustiveSearchInstanceVariableHistogramAnomaly table is in the Exhaustive area of the database schema and has 9 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableHistogramAnomaly table.

## ExhaustiveSearchInstanceVariableHistogramAnomaly columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableHistogramAnomaly" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableAnomalyId" integer,
    "BinSequence" integer,
    "BinRangeStart" double precision,
    "BinRangeEnd" double precision,
    "Frequency" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableHistogramAnomaly" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableHistogramAnomaly_ExhaustiveS" FOREIGN KEY ("ExhaustiveSearchInstanceVariableAnomalyId") REFERENCES "ExhaustiveSearchInstanceVariableAnomaly" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableHistogramAnomaly_ImportId_Im" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableHistogramAnomaly" IS 'The binned distribution of one variable over the anomalous rows.';
```

## ExhaustiveSearchInstanceVariableHistogramAnomaly indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogramAnomaly_ExhaustiveS" ON "ExhaustiveSearchInstanceVariableHistogramAnomaly" USING btree ("ExhaustiveSearchInstanceVariableAnomalyId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogramAnomaly_ImportId" ON "ExhaustiveSearchInstanceVariableHistogramAnomaly" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceVariableHistogramAnomaly relationships

The ExhaustiveSearchInstanceVariableHistogramAnomaly table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableHistogramAnomaly"."ExhaustiveSearchInstanceVariableAnomalyId" = "ExhaustiveSearchInstanceVariableAnomaly"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramAnomaly"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableHistogramAnomaly table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariableAnomaly {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogramAnomaly {
        int Id PK
        int ExhaustiveSearchInstanceVariableAnomalyId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogramAnomaly }o--o| ExhaustiveSearchInstanceVariableAnomaly : "ExhaustiveSearchInstanceVariableAnomalyId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogramAnomaly }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableHistogramAnomaly code

The ExhaustiveSearchInstanceVariableHistogramAnomaly table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableHistogramAnomaly` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableHistogramAnomaly.cs`.
