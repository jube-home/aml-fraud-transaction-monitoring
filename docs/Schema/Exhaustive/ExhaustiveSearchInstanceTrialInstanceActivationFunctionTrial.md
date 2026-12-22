---
layout: default
title: ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial

One activation function tried for a candidate topology.

The ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial table is in the Exhaustive area of the database schema and has 7 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial table.

## ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ActivationFunctionId" integer,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "CreatedDate" timestamp without time zone,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_Truncated_ESITIAFT_ESITI" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" IS 'One activation function tried for a candidate topology.';
```

## ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceActivationFunc_0ad72a98" ON "ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" USING btree ("ImportId");
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" ON "ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
```

## ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial relationships

The ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial table joins to these tables:

```text
"ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceTrialInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial {
        int Id PK
        int ExhaustiveSearchInstanceTrialInstanceId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial code

The ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial` in `Jube.Data/Poco/ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial.cs`.
