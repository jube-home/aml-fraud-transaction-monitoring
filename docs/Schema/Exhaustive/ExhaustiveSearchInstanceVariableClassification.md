---
layout: default
title: ExhaustiveSearchInstanceVariableClassification
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableClassification

The population statistics of one variable restricted to the classified rows, for comparison against the whole population.

The ExhaustiveSearchInstanceVariableClassification table is in the Exhaustive area of the database schema and has 15 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableClassification table.

## ExhaustiveSearchInstanceVariableClassification columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableClassification" (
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
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableClassification" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableClassification_ExhaustiveSea" FOREIGN KEY ("ExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableClassification_ImportId_Impo" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableClassification" IS 'The population statistics of one variable restricted to the classified rows, for comparison against the whole population.';
```

## ExhaustiveSearchInstanceVariableClassification indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableClassification_ExhaustiveSea" ON "ExhaustiveSearchInstanceVariableClassification" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableClassification_ImportId" ON "ExhaustiveSearchInstanceVariableClassification" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceVariableClassification relationships

The ExhaustiveSearchInstanceVariableClassification table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableClassification"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableClassification"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstanceVariableClassification table:

```text
"ExhaustiveSearchInstanceVariableHistogramClassification"."ExhaustiveSearchInstanceVariableClassificationId" = "ExhaustiveSearchInstanceVariableClassification"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableClassification table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableClassification {
        int Id PK
        int ExhaustiveSearchInstanceVariableId FK
        int ImportId FK
    }
    ExhaustiveSearchInstanceVariableHistogramClassification {
        int ExhaustiveSearchInstanceVariableClassificationId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableClassification }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableClassification }o--o| Import : "ImportId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogramClassification }o--o| ExhaustiveSearchInstanceVariableClassification : "ExhaustiveSearchInstanceVariableClassificationId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableClassification code

The ExhaustiveSearchInstanceVariableClassification table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableClassification` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableClassification.cs`.
