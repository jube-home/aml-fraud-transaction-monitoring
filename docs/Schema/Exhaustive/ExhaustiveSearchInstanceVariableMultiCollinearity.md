---
layout: default
title: ExhaustiveSearchInstanceVariableMultiCollinearity
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariableMultiCollinearity

The correlation between one pair of Exhaustive variables, which is what the multicollinearity stage uses to drop redundant inputs.

The ExhaustiveSearchInstanceVariableMultiCollinearity table is in the Exhaustive area of the database schema and has 8 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariableMultiCollinearity table.

## ExhaustiveSearchInstanceVariableMultiCollinearity columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariableMultiCollinearity" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableId" integer,
    "TestExhaustiveSearchInstanceVariableId" integer,
    "Correlation" double precision,
    "CorrelationAbsRank" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceVariableMultiCollinearity" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableMultiCollinearity_Exhaustive" FOREIGN KEY ("ExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableMultiCollinearity_ImportId_I" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceVariableMultiCollinearity_TestExhaus" FOREIGN KEY ("TestExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariableMultiCollinearity" IS 'The correlation between one pair of Exhaustive variables, which is what the multicollinearity stage uses to drop redundant inputs.';
```

## ExhaustiveSearchInstanceVariableMultiCollinearity indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_Exhaustive" ON "ExhaustiveSearchInstanceVariableMultiCollinearity" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_ImportId" ON "ExhaustiveSearchInstanceVariableMultiCollinearity" USING btree ("ImportId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_T_741a1103" ON "ExhaustiveSearchInstanceVariableMultiCollinearity" USING btree ("TestExhaustiveSearchInstanceVariableId");
```

## ExhaustiveSearchInstanceVariableMultiCollinearity relationships

The ExhaustiveSearchInstanceVariableMultiCollinearity table joins to these tables:

```text
"ExhaustiveSearchInstanceVariableMultiCollinearity"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."TestExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariableMultiCollinearity table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableMultiCollinearity {
        int Id PK
        int ExhaustiveSearchInstanceVariableId FK
        int TestExhaustiveSearchInstanceVariableId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| ExhaustiveSearchInstanceVariable : "TestExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceVariableMultiCollinearity code

The ExhaustiveSearchInstanceVariableMultiCollinearity table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariableMultiCollinearity` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariableMultiCollinearity.cs`.
