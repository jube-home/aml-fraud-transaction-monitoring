---
layout: default
title: ExhaustiveSearchInstancePromotedTrialInstancePredictedActual
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePromotedTrialInstancePredictedActual

Predicted against actual for one row under the promoted model, which is what the calibration and performance plots are drawn from.

The ExhaustiveSearchInstancePromotedTrialInstancePredictedActual table is in the Exhaustive area of the database schema and has 7 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePromotedTrialInstancePredictedActual table.

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActual columns

```sql
CREATE TABLE "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Predicted" double precision,
    "Actual" double precision,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_Truncated_ESIPTIPA_ESITI" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" IS 'Predicted against actual for one row under the promoted model, which is what the calibration and performance plots are drawn from.';
```

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActual indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstancePredic_698fa3fe" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" USING btree ("ImportId");
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
```

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActual relationships

The ExhaustiveSearchInstancePromotedTrialInstancePredictedActual table joins to these tables:

```text
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstancePromotedTrialInstancePredictedActual table:

```text
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId" = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePromotedTrialInstancePredictedActual table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a["ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"] {
        int ExhaustiveSearchInstancePromotedTrialInstancePredictedActual FK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual {
        int Id PK
        int ExhaustiveSearchInstanceTrialInstanceId FK
        int ImportId FK
    }
    ExhaustiveSearchInstanceTrialInstance {
        int Id PK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| ExhaustiveSearchInstancePromotedTrialInstancePredictedActual : "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual }o--o| Import : "ImportId = Id, declared"
```

Entity names in the diagram are plain identifiers, so these entities stand for tables whose names are not:

```text
ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"
```

Every other entity is named exactly as its table.

## ExhaustiveSearchInstancePromotedTrialInstancePredictedActual code

The ExhaustiveSearchInstancePromotedTrialInstancePredictedActual table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual` in `Jube.Data/Poco/ExhaustiveSearchInstancePromotedTrialInstancePredictedActual.cs`.
