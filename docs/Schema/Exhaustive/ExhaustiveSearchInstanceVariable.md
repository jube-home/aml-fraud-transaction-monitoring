---
layout: default
title: ExhaustiveSearchInstanceVariable
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVariable

One input variable of an Exhaustive model, with the population statistics, correlation and binning calculated for it during training, how it is normalised, and, where it is a one hot indicator, which categorical field and level it stands for.

The ExhaustiveSearchInstanceVariable table is in the Exhaustive area of the database schema and has 26 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVariable table.

## ExhaustiveSearchInstanceVariable columns

ExhaustiveSearchInstanceVariable: columns 1 to 13 of 26.

```sql
CREATE TABLE "ExhaustiveSearchInstanceVariable" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceId" integer,
    "Name" text,
    "ProcessingTypeId" smallint,
    -- Which part of the invocation payload the value is read from at recall, and the prefix the variable is named with. 1=Payload, 2=Dictionary, 3=TtlCounter, 4=Sanction, 5=Abstraction, 6=AbstractionCalculation. Anything else, NULL included, is read as Abstraction. Categorical fields are always 1, since only payload fields are one hot encoded. This is NOT the same enumeration as ArchiveKey.ProcessingTypeId, which numbers the same concepts differently.
    "Mode" double precision,
    "Mean" double precision,
    "StandardDeviation" double precision,
    "Kurtosis" double precision,
    "Skewness" double precision,
    "Maximum" double precision,
    "Minimum" double precision,
    "Iqr" double precision,
    "PrescriptionSimulation" smallint
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVariable" IS 'One input variable of an Exhaustive model, with the population statistics, correlation and binning calculated for it during training, how it is normalised, and, where it is a one hot indicator, which categorical field and level it stands for.';
```

ExhaustiveSearchInstanceVariable: columns 14 to 26 of 26.

```sql
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "NormalisationTypeId" smallint;
-- How the variable is scaled before it reaches the network, decided automatically from the population statistics rather than configured. 0=none, the variable is constant because its maximum is zero; 1=binary, already bounded between zero and one; 2=Z score standardisation against Mean and StandardDeviation. Only 2 transforms the value at recall.
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "DistinctValues" integer;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "Correlation" double precision;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "CorrelationAbsRank" integer;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "Bins" integer;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "VariableSequence" integer;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "Deleted" smallint;
-- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "ImportId" integer;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "CategoricalFieldId" integer;
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "CategoricalKind" smallint;
-- Which indicator of a one hot encoded categorical field this variable is. 1=Level, a named level held in CategoricalLevel; 2=Other, the catch all for levels outside the vocabulary; 3=Missing, the indicator for an absent value. NULL when the variable is not categorical, in which case CategoricalFieldId, CategoricalLevel and CategoricalIndicatorIndex are NULL too.
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "CategoricalLevel" character varying(256);
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD COLUMN "CategoricalIndicatorIndex" integer;
```

ExhaustiveSearchInstanceVariable: constraints.

```sql
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD CONSTRAINT "PK_ExhaustiveSearchInstanceVariable" PRIMARY KEY ("Id");
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD CONSTRAINT "FK_ESIVariable_CategoricalField" FOREIGN KEY ("CategoricalFieldId") REFERENCES "ExhaustiveSearchInstanceCategoricalField" ("Id");
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD CONSTRAINT "FK_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceId_" FOREIGN KEY ("ExhaustiveSearchInstanceId") REFERENCES "ExhaustiveSearchInstance" ("Id");
ALTER TABLE "ExhaustiveSearchInstanceVariable" ADD CONSTRAINT "FK_ExhaustiveSearchInstanceVariable_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## ExhaustiveSearchInstanceVariable indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVariable_CategoricalFieldId" ON "ExhaustiveSearchInstanceVariable" USING btree ("CategoricalFieldId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceId" ON "ExhaustiveSearchInstanceVariable" USING btree ("ExhaustiveSearchInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVariable_ImportId" ON "ExhaustiveSearchInstanceVariable" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceVariable relationships

The ExhaustiveSearchInstanceVariable table joins to these tables:

```text
"ExhaustiveSearchInstanceVariable"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."CategoricalFieldId" = "ExhaustiveSearchInstanceCategoricalField"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstanceVariable table:

```text
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (by name, many to one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (by name, many to zero or one)
"ExhaustiveSearchInstanceVariableAnomaly"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableClassification"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogram"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClass"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."TestExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVariable table shows it with 8 of the 11 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceCategoricalField {
        int Id PK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a["ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"] {
        int ExhaustiveSearchInstanceVariableId FK
    }
    ExhaustiveSearchInstanceVariable {
        int Id PK
        int ExhaustiveSearchInstanceId FK
        int CategoricalFieldId FK
    }
    ExhaustiveSearchInstanceVariableAnomaly {
        int ExhaustiveSearchInstanceVariableId FK
    }
    ExhaustiveSearchInstanceVariableClassification {
        int ExhaustiveSearchInstanceVariableId FK
    }
    ExhaustiveSearchInstanceVariableHistogram {
        int ExhaustiveSearchInstanceVariableId FK
    }
    ExhaustiveSearchInstanceVariableHistogramClass {
        int ExhaustiveSearchInstanceVariableId FK
    }
    ExhaustiveSearchInstanceVariableMultiCollinearity {
        int ExhaustiveSearchInstanceVariableId FK
        int TestExhaustiveSearchInstanceVariableId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariable }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceVariable }o--o| ExhaustiveSearchInstanceCategoricalField : "CategoricalFieldId = Id, declared"
    ExhaustiveSearchInstanceVariableAnomaly }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableClassification }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogram }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableHistogramClass }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| ExhaustiveSearchInstanceVariable : "TestExhaustiveSearchInstanceVariableId = Id, declared"
```

The diagram does not draw the other 3 related tables of the ExhaustiveSearchInstanceVariable table. Every one of them is in the join lists above.

Entity names in the diagram are plain identifiers, so these entities stand for tables whose names are not:

```text
ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"
```

Every other entity is named exactly as its table.

## ExhaustiveSearchInstanceVariable code

The ExhaustiveSearchInstanceVariable table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVariable` in `Jube.Data/Poco/ExhaustiveSearchInstanceVariable.cs`.
