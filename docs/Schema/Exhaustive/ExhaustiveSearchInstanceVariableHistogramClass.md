---
layout: default
title: ExhaustiveSearchInstanceVariableHistogramClass
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableHistogramClass

The binned distribution of one variable within one class label, which is what a class separation plot is drawn from.

The ExhaustiveSearchInstanceVariableHistogramClass table is in the Exhaustive area of the database schema and has 10 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableHistogramClass table.

## ExhaustiveSearchInstanceVariableHistogramClass columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableHistogramClass" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableId" integer,
    "ClassLabel" integer,
    "BinSequence" integer,
    "BinRangeStart" double precision,
    "BinRangeEnd" double precision,
    "Frequency" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableHistogramClass" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ESIVariableHistogramClass_Import" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_ESIVariableHistogramClass_Variable" FOREIGN KEY ("ExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableHistogramClass" IS 'The binned distribution of one variable within one class label, which is what a class separation plot is drawn from.';
```

## ExhaustiveSearchInstanceVariableHistogramClass indexes

```sql
CREATE INDEX "IX_ESIVariableHistogramClass_VariableId" ON "ExhaustiveSearchInstanceVariableHistogramClass" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogramClass_ImportId" ON "ExhaustiveSearchInstanceVariableHistogramClass" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceVariableHistogramClass relationships

The ExhaustiveSearchInstanceVariableHistogramClass table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableHistogramClass"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClass"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableHistogramClass table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogramClass {
        int Id PK
        int ExhaustiveSearchInstanceVariableId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogramClass }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogramClass }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableHistogramClass code

The ExhaustiveSearchInstanceVariableHistogramClass table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableHistogramClass` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableHistogramClass.cs`.
