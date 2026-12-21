---
layout: default
title: ExhaustiveSearchInstancePromotedTrialInstanceSensitivity
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstancePromotedTrialInstanceSensitivity

How sensitive the promoted model is to each of its variables, with the rank that orders them, which is the closest thing the model has to a variable importance.

The ExhaustiveSearchInstancePromotedTrialInstanceSensitivity table is in the Exhaustive area of the database schema and has 7 columns.

Dynamic SQL may read the ExhaustiveSearchInstancePromotedTrialInstanceSensitivity table.

## ExhaustiveSearchInstancePromotedTrialInstanceSensitivity columns

```sql
CREATE TABLE "ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Sensitivity" double precision NOT NULL,
    "ExhaustiveSearchInstanceTrialInstanceVariableId" integer,
    "SensitivityRank" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstancePromotedTrialInstanceSensitivity_Imp" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_Truncated_ESIPTIS_ESITIV" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceVariableId") REFERENCES "ExhaustiveSearchInstanceTrialInstanceVariable" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" IS 'How sensitive the promoted model is to each of its variables, with the rank that orders them, which is the closest thing the model has to a variable importance.';
```

## ExhaustiveSearchInstancePromotedTrialInstanceSensitivity indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstanceSensit_d9683aa2" ON "ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" USING btree ("ImportId");
CREATE INDEX "IX_ExhaustiveSearchInstancePromotedTrialInstanceSensitivity_Exh" ON "ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" USING btree ("ExhaustiveSearchInstanceTrialInstanceVariableId");
```

## ExhaustiveSearchInstancePromotedTrialInstanceSensitivity relationships

The ExhaustiveSearchInstancePromotedTrialInstanceSensitivity table joins to these tables:

```text
"ExhaustiveSearchInstancePromotedTrialInstanceSensitivity"."ExhaustiveSearchInstanceTrialInstanceVariableId" = "ExhaustiveSearchInstanceTrialInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceSensitivity"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstancePromotedTrialInstanceSensitivity table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity {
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
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity }o--o| ExhaustiveSearchInstanceTrialInstanceVariable : "ExhaustiveSearchInstanceTrialInstanceVariableId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstancePromotedTrialInstanceSensitivity code

The ExhaustiveSearchInstancePromotedTrialInstanceSensitivity table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstancePromotedTrialInstanceSensitivity` in `Jube.Data/Poco/ExhaustiveSearchInstancePromotedTrialInstanceSensitivity.cs`.
