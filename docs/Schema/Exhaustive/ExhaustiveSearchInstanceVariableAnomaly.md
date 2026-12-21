---
layout: default
title: ExhaustiveSearchInstanceVariableAnomaly
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableAnomaly

The population statistics of one variable restricted to the anomalous rows, for comparison against the whole population.

The ExhaustiveSearchInstanceVariableAnomaly table is in the Exhaustive area of the database schema and has 15 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableAnomaly table.

## ExhaustiveSearchInstanceVariableAnomaly columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableAnomaly" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableId" integer,
    "Mode" double precision,
    "Mean" double precision,
    "StandardDeviation" double precision,
    "Kurtosis" double precision,
    "Skewness" double precision,
    "Maximum" double precision,
    "Minimum" double precision,
    "Iqr" double precision,
    "DistinctValues" integer,
    "Bins" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableAnomaly" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableAnomaly_ExhaustiveSearchInst" FOREIGN KEY ("ExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableAnomaly_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableAnomaly" IS 'The population statistics of one variable restricted to the anomalous rows, for comparison against the whole population.';
```

## ExhaustiveSearchInstanceVariableAnomaly indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableAnomaly_ExhaustiveSearchInst" ON "ExhaustiveSearchInstanceVariableAnomaly" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableAnomaly_ImportId" ON "ExhaustiveSearchInstanceVariableAnomaly" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceVariableAnomaly relationships

The ExhaustiveSearchInstanceVariableAnomaly table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableAnomaly"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableAnomaly"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstanceVariableAnomaly table:

```text
"ExhaustiveSearchInstanceVariableHistogramAnomaly"."ExhaustiveSearchInstanceVariableAnomalyId" = "ExhaustiveSearchInstanceVariableAnomaly"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableAnomaly table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableAnomaly {
        int Id PK
        int ExhaustiveSearchInstanceVariableId FK
        int ImportId FK
    }
    ExhaustiveSearchInstanceVariableHistogramAnomaly {
        int ExhaustiveSearchInstanceVariableAnomalyId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableAnomaly }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableAnomaly }o--o| Import : "ImportId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogramAnomaly }o--o| ExhaustiveSearchInstanceVariableAnomaly : "ExhaustiveSearchInstanceVariableAnomalyId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableAnomaly code

The ExhaustiveSearchInstanceVariableAnomaly table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableAnomaly` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableAnomaly.cs`.
