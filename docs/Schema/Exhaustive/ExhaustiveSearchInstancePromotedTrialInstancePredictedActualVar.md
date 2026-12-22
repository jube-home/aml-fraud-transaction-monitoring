---
layout: default
title: ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar

The input values behind one predicted against actual row, so an individual prediction can be explained.

The ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar table is in the Exhaustive area of the database schema and has 7 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar table.

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar columns

```sql
CREATE TABLE "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId" integer,
    "ExhaustiveSearchInstanceVariableId" integer,
    "Value" double precision,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ESIPromotedTrialInstancePAVariableValue" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ESIPromotedTrialInstancePAVariableValue_Import" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_ESIPromotedTrialInstancePAVariableValue_PredictedActual" FOREIGN KEY ("ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId") REFERENCES "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" ("Id"),
    CONSTRAINT "FK_ESIPromotedTrialInstancePAVariableValue_Variable" FOREIGN KEY ("ExhaustiveSearchInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceVariable" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" IS 'The input values behind one predicted against actual row, so an individual prediction can be explained.';
```

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar indexes

```sql
CREATE INDEX "IX_ESIPromotedTrialInstancePAVariableValue_PredictedActualId" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" USING btree ("ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId");
CREATE INDEX "IX_ESIPromotedTrialInstancePAVariableValue_VariableId" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstancePredic_a45cb3a8" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" USING btree ("ImportId");
```

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar relationships

The ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar table joins to these tables:

```text
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId" = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a["ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"] {
        int Id PK
        int ExhaustiveSearchInstancePromotedTrialInstancePredictedActual FK
        int ExhaustiveSearchInstanceVariableId FK
        int ImportId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual {
        int Id PK
    }
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| ExhaustiveSearchInstancePromotedTrialInstancePredictedActual : "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| Import : "ImportId = Id, declared"
```

Entity names in the diagram are plain identifiers, so these entities stand for tables whose names are not:

```text
ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"
```

Every other entity is named exactly as its table.

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar code

The ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue` in `Jube.Data/Poco/ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue.cs`.
