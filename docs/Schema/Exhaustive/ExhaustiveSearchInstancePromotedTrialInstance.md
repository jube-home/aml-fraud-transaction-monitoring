---
layout: default
title: ExhaustiveSearchInstancePromotedTrialInstance
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePromotedTrialInstance

The trial that was promoted to be the live Exhaustive model, with its confusion matrix, its score, the serialised network and everything about how its probabilities were calibrated and why.

The ExhaustiveSearchInstancePromotedTrialInstance table is in the Exhaustive area of the database schema and has 32 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePromotedTrialInstance table.

## ExhaustiveSearchInstancePromotedTrialInstance columns

ExhaustiveSearchInstancePromotedTrialInstance: columns 1 to 16 of 32.

```sql
CREATE TABLE "ExhaustiveSearchInstancePromotedTrialInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Score" double precision,
    "TopologyComplexity" double precision,
    "TruePositive" integer,
    "TrueNegative" integer,
    "FalsePositive" integer,
    "FalseNegative" integer,
    "Object" bytea,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "CreatedDate" timestamp without time zone,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Json" jsonb NOT NULL,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    "CalibrationMethodId" smallint
);
COMMENT ON TABLE "ExhaustiveSearchInstancePromotedTrialInstance" IS 'The trial that was promoted to be the live Exhaustive model, with its confusion matrix, its score, the serialised network and everything about how its probabilities were calibrated and why.';
```

ExhaustiveSearchInstancePromotedTrialInstance: columns 17 to 32 of 32.

```sql
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationInputId" smallint;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationSlope" double precision;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationIntercept" double precision;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationEpsilon" double precision;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "TrainingPrior" double precision;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationPrior" double precision;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "BaseRate" double precision;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "BaseRateSourceId" smallint;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationSampleSize" integer;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationStatusId" smallint;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationReason" text;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationQualityJson" text;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "CalibrationParametersJson" text;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "KindId" smallint;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "MetricsJson" jsonb;
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD COLUMN "VariablesJson" jsonb;
```

ExhaustiveSearchInstancePromotedTrialInstance: constraints.

```sql
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD CONSTRAINT "PK_ExhaustiveSearchInstancePromotedTrialInstance" PRIMARY KEY ("Id");
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD CONSTRAINT "FK_ExhaustiveSearchInstancePromotedTrialInstance_ImportId_Impor" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
ALTER TABLE "ExhaustiveSearchInstancePromotedTrialInstance" ADD CONSTRAINT "FK_Truncated_ESIPTI_ESITI" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id");
```

## ExhaustiveSearchInstancePromotedTrialInstance indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstance_ExhaustiveSear" ON "ExhaustiveSearchInstancePromotedTrialInstance" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstance_ImportId" ON "ExhaustiveSearchInstancePromotedTrialInstance" USING btree ("ImportId");
```

## ExhaustiveSearchInstancePromotedTrialInstance relationships

The ExhaustiveSearchInstancePromotedTrialInstance table joins to these tables:

```text
"ExhaustiveSearchInstancePromotedTrialInstance"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePromotedTrialInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePromotedTrialInstance {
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
    ExhaustiveSearchInstancePromotedTrialInstance }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstance }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstancePromotedTrialInstance code

The ExhaustiveSearchInstancePromotedTrialInstance table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePromotedTrialInstance` in `Jube.Data/Poco/ExhaustiveSearchInstancePromotedTrialInstance.cs`.
