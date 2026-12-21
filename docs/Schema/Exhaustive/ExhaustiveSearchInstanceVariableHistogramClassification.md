---
layout: default
title: ExhaustiveSearchInstanceVariableHistogramClassification
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableHistogramClassification

The binned distribution of one variable over the classified rows.

The ExhaustiveSearchInstanceVariableHistogramClassification table is in the Exhaustive area of the database schema and has 9 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableHistogramClassification table.

## ExhaustiveSearchInstanceVariableHistogramClassification columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableHistogramClassification" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableClassificationId" integer,
    "BinSequence" integer,
    "BinRangeStart" double precision,
    "BinRangeEnd" double precision,
    "Frequency" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableHistogramClassification" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableHistogramClassification_Exha" FOREIGN KEY ("ExhaustiveSearchInstanceVariableClassificationId") REFERENCES "ExhaustiveSearchInstanceVariableClassification" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableHistogramClassification_Impo" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableHistogramClassification" IS 'The binned distribution of one variable over the classified rows.';
```

## ExhaustiveSearchInstanceVariableHistogramClassification indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogramClassifica_e45a4582" ON "ExhaustiveSearchInstanceVariableHistogramClassification" USING btree ("ImportId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogramClassification_Exha" ON "ExhaustiveSearchInstanceVariableHistogramClassification" USING btree ("ExhaustiveSearchInstanceVariableClassificationId");
```

## ExhaustiveSearchInstanceVariableHistogramClassification relationships

The ExhaustiveSearchInstanceVariableHistogramClassification table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableHistogramClassification"."ExhaustiveSearchInstanceVariableClassificationId" = "ExhaustiveSearchInstanceVariableClassification"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClassification"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableHistogramClassification table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariableClassification {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogramClassification {
        int Id PK
        int ExhaustiveSearchInstanceVariableClassificationId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogramClassification }o--o| ExhaustiveSearchInstanceVariableClassification : "ExhaustiveSearchInstanceVariableClassificationId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogramClassification }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableHistogramClassification code

The ExhaustiveSearchInstanceVariableHistogramClassification table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableHistogramClassification` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableHistogramClassification.cs`.
