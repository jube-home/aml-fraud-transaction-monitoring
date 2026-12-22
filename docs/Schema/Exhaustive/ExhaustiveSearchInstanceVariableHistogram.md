---
layout: default
title: ExhaustiveSearchInstanceVariableHistogram
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableHistogram

The binned distribution of one variable over the whole training population.

The ExhaustiveSearchInstanceVariableHistogram table is in the Exhaustive area of the database schema and has 9 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableHistogram table.

## ExhaustiveSearchInstanceVariableHistogram columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableHistogram" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableId" integer,
    "BinSequence" integer,
    "BinRangeStart" double precision,
    "BinRangeEnd" double precision,
    "Frequency" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableHistogram" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableHistogram_ExhaustiveSearchIn" FOREIGN KEY ("ExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableHistogram_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableHistogram" IS 'The binned distribution of one variable over the whole training population.';
```

## ExhaustiveSearchInstanceVariableHistogram indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogram_ExhaustiveSearchIn" ON "ExhaustiveSearchInstanceVariableHistogram" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableHistogram_ImportId" ON "ExhaustiveSearchInstanceVariableHistogram" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceVariableHistogram relationships

The ExhaustiveSearchInstanceVariableHistogram table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableHistogram"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogram"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableHistogram table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogram {
        int Id PK
        int ExhaustiveSearchInstanceVariableId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableHistogram }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogram }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableHistogram code

The ExhaustiveSearchInstanceVariableHistogram table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableHistogram` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableHistogram.cs`.
