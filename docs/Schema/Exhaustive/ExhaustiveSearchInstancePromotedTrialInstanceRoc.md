---
layout: default
title: ExhaustiveSearchInstancePromotedTrialInstanceRoc
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePromotedTrialInstanceRoc

The receiver operating characteristic of the promoted model: the confusion matrix at each threshold.

The ExhaustiveSearchInstancePromotedTrialInstanceRoc table is in the Exhaustive area of the database schema and has 11 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePromotedTrialInstanceRoc table.

## ExhaustiveSearchInstancePromotedTrialInstanceRoc columns

```sql
CREATE TABLE "ExhaustiveSearchInstancePromotedTrialInstanceRoc" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TruePositive" integer,
    "TrueNegative" integer,
    "FalsePositive" integer,
    "FalseNegative" integer,
    "Score" double precision,
    "Threshold" double precision,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstancePromotedTrialInstanceRoc" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ImportId_Im" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_Truncated_ESIPTIR_ESITI" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstancePromotedTrialInstanceRoc" IS 'The receiver operating characteristic of the promoted model: the confusion matrix at each threshold.';
```

## ExhaustiveSearchInstancePromotedTrialInstanceRoc indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ExhaustiveS" ON "ExhaustiveSearchInstancePromotedTrialInstanceRoc" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ImportId" ON "ExhaustiveSearchInstancePromotedTrialInstanceRoc" USING btree ("ImportId");
```

## ExhaustiveSearchInstancePromotedTrialInstanceRoc relationships

The ExhaustiveSearchInstancePromotedTrialInstanceRoc table joins to these tables:

```text
"ExhaustiveSearchInstancePromotedTrialInstanceRoc"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceRoc"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePromotedTrialInstanceRoc table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePromotedTrialInstanceRoc {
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
    ExhaustiveSearchInstancePromotedTrialInstanceRoc }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstanceRoc }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstancePromotedTrialInstanceRoc code

The ExhaustiveSearchInstancePromotedTrialInstanceRoc table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePromotedTrialInstanceRoc` in `Jube.Data/Poco/ExhaustiveSearchInstancePromotedTrialInstanceRoc.cs`.
