---
layout: default
title: ExhaustiveSearchInstancePrescriptionHistogram
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePrescriptionHistogram

The distribution of one variable of a promoted Exhaustive model, binned, which is what the prescription display is drawn from.

The ExhaustiveSearchInstancePrescriptionHistogram table is in the Exhaustive area of the database schema and has 6 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePrescriptionHistogram table.

## ExhaustiveSearchInstancePrescriptionHistogram columns

```sql
CREATE TABLE "ExhaustiveSearchInstancePrescriptionHistogram" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstancePromotedTrialInstanceVariableId" integer,
    "BinIndex" integer,
    "BinRangeStart" double precision,
    "BinRangeEnd" double precision,
    "Frequency" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstancePrescriptionHistogram" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ESIPrescriptionHistogram_PromotedVariable" FOREIGN KEY ("ExhaustiveSearchInstancePromotedTrialInstanceVariableId") REFERENCES "ExhaustiveSearchInstancePromotedTrialInstanceVariable" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstancePrescriptionHistogram" IS 'The distribution of one variable of a promoted Exhaustive model, binned, which is what the prescription display is drawn from.';
```

## ExhaustiveSearchInstancePrescriptionHistogram indexes

```sql
CREATE INDEX "IX_ESIPrescriptionHistogram_PromotedVariableId" ON "ExhaustiveSearchInstancePrescriptionHistogram" USING btree ("ExhaustiveSearchInstancePromotedTrialInstanceVariableId");
```

## ExhaustiveSearchInstancePrescriptionHistogram relationships

The ExhaustiveSearchInstancePrescriptionHistogram table joins to these tables:

```text
"ExhaustiveSearchInstancePrescriptionHistogram"."ExhaustiveSearchInstancePromotedTrialInstanceVariableId" = "ExhaustiveSearchInstancePromotedTrialInstanceVariable"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePrescriptionHistogram table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePrescriptionHistogram {
        int Id PK
        int ExhaustiveSearchInstancePromotedTrialInstanceVariableId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstanceVariable {
        int Id PK
    }
    ExhaustiveSearchInstancePrescriptionHistogram }o--o| ExhaustiveSearchInstancePromotedTrialInstanceVariable : "ExhaustiveSearchInstancePromotedTrialInstanceVariableId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstancePrescriptionHistogram code

The ExhaustiveSearchInstancePrescriptionHistogram table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePrescriptionHistogram` in `Jube.Data/Poco/ExhaustiveSearchInstancePrescriptionHistogram.cs`.
