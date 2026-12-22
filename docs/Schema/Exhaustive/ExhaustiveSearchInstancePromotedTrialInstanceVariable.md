---
layout: default
title: ExhaustiveSearchInstancePromotedTrialInstanceVariable
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePromotedTrialInstanceVariable

The population statistics of one variable as the promoted model holds them, which is what its values are normalised against at recall.

The ExhaustiveSearchInstancePromotedTrialInstanceVariable table is in the Exhaustive area of the database schema and has 13 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePromotedTrialInstanceVariable table.

## ExhaustiveSearchInstancePromotedTrialInstanceVariable columns

```sql
CREATE TABLE "ExhaustiveSearchInstancePromotedTrialInstanceVariable" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceTrialInstanceVariableId" integer,
    "Mean" double precision,
    "StandardDeviation" double precision,
    "Kurtosis" double precision,
    "Skewness" double precision,
    "Maximum" double precision,
    "Minimum" double precision,
    "Iqr" double precision,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    "Positive" boolean,
    CONSTRAINT "PK_ExhaustiveSearchInstancePromotedTrialInstanceVariable" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstancePromotedTrialInstanceVariable_Import" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_Truncated_ESITIVP_ESITIV" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceTrialInstanceVariable" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstancePromotedTrialInstanceVariable" IS 'The population statistics of one variable as the promoted model holds them, which is what its values are normalised against at recall.';
```

## ExhaustiveSearchInstancePromotedTrialInstanceVariable indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstanceVariab_980898db" ON "ExhaustiveSearchInstancePromotedTrialInstanceVariable" USING btree ("ImportId");
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstanceVariable_Exhaus" ON "ExhaustiveSearchInstancePromotedTrialInstanceVariable" USING btree ("ExhaustiveSearchInstanceTrialInstanceVariableId");
```

## ExhaustiveSearchInstancePromotedTrialInstanceVariable relationships

The ExhaustiveSearchInstancePromotedTrialInstanceVariable table joins to these tables:

```text
"ExhaustiveSearchInstancePromotedTrialInstanceVariable"."ExhaustiveSearchInstanceTrialInstanceVariableId" = "ExhaustiveSearchInstanceTrialInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstancePromotedTrialInstanceVariable table:

```text
"ExhaustiveSearchInstancePrescriptionHistogram"."ExhaustiveSearchInstancePromotedTrialInstanceVariableId" = "ExhaustiveSearchInstancePromotedTrialInstanceVariable"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePromotedTrialInstanceVariable table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePrescriptionHistogram {
        int ExhaustiveSearchInstancePromotedTrialInstanceVariableId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstanceVariable {
        int Id PK
        int ExhaustiveSearchInstanceTrialInstanceVariableId FK
        int ImportId FK
    }
    ExhaustiveSearchInstanceTrialInstanceVariable {
        int Id PK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstancePrescriptionHistogram }o--o| ExhaustiveSearchInstancePromotedTrialInstanceVariable : "ExhaustiveSearchInstancePromotedTrialInstanceVariableId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstanceVariable }o--o| ExhaustiveSearchInstanceTrialInstanceVariable : "ExhaustiveSearchInstanceTrialInstanceVariableId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstanceVariable }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstancePromotedTrialInstanceVariable code

The ExhaustiveSearchInstancePromotedTrialInstanceVariable table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePromotedTrialInstanceVariable` in `Jube.Data/Poco/ExhaustiveSearchInstancePromotedTrialInstanceVariable.cs`.
