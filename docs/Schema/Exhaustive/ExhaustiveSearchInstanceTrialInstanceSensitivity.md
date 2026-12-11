---
layout: default
title: ExhaustiveSearchInstanceTrialInstanceSensitivity
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceTrialInstanceSensitivity

How sensitive one candidate topology is to one of its variables.

The ExhaustiveSearchInstanceTrialInstanceSensitivity table is in the Exhaustive area of the database schema and has 7 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceTrialInstanceSensitivity table.

## ExhaustiveSearchInstanceTrialInstanceSensitivity columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceTrialInstanceSensitivity" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Sensitivity" real,
    "ExhaustiveSearchInstanceVariableId" integer NOT NULL,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceTrialInstanceSensitivity" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstanceSensitivity_ExhaustiveS" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstanceSensitivity_ImportId_Im" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceTrialInstanceSensitivity" IS 'How sensitive one candidate topology is to one of its variables.';
```

## ExhaustiveSearchInstanceTrialInstanceSensitivity indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceSensitivity_ExhaustiveS" ON "ExhaustiveSearchInstanceTrialInstanceSensitivity" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceSensitivity_ImportId" ON "ExhaustiveSearchInstanceTrialInstanceSensitivity" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceTrialInstanceSensitivity relationships

The ExhaustiveSearchInstanceTrialInstanceSensitivity table joins to these tables:

```text
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (by name, many to one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceTrialInstanceSensitivity table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceTrialInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceSensitivity {
        int Id PK
        int ExhaustiveSearchInstanceVariableId
        int ExhaustiveSearchInstanceTrialInstanceId FK
        int ImportId FK
    }
    ExhaustiveSearchInstanceVariable {
        int Id PK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o..|| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, by name"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceTrialInstanceSensitivity code

The ExhaustiveSearchInstanceTrialInstanceSensitivity table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceTrialInstanceSensitivity` in `Jube.Data/Poco/ExhaustiveSearchInstanceTrialInstanceSensitivity.cs`.
