---
layout: default
title: ExhaustiveSearchInstanceTrialInstanceVariable
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceTrialInstanceVariable

The variables one candidate topology was given, in sequence, with Removed marking those the search dropped.

The ExhaustiveSearchInstanceTrialInstanceVariable table is in the Exhaustive area of the database schema and has 8 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceTrialInstanceVariable table.

## ExhaustiveSearchInstanceTrialInstanceVariable columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceTrialInstanceVariable" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceVariableId" integer,
    "Removed" smallint,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "VariableSequence" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceTrialInstanceVariable" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstanceVariable_ImportId_Impor" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_Truncated_ESITIV_ESITI" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceTrialInstanceVariable" IS 'The variables one candidate topology was given, in sequence, with Removed marking those the search dropped.';
```

## ExhaustiveSearchInstanceTrialInstanceVariable indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceVariable_Exhau_6ded074a" ON "ExhaustiveSearchInstanceTrialInstanceVariable" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceVariable_ExhaustiveSear" ON "ExhaustiveSearchInstanceTrialInstanceVariable" USING btree ("ExhaustiveSearchInstanceVariableId");
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceVariable_ImportId" ON "ExhaustiveSearchInstanceTrialInstanceVariable" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceTrialInstanceVariable relationships

The ExhaustiveSearchInstanceTrialInstanceVariable table joins to these tables:

```text
"ExhaustiveSearchInstanceTrialInstanceVariable"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (by name, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstanceTrialInstanceVariable table:

```text
"ExhaustiveSearchInstancePromotedTrialInstanceSensitivity"."ExhaustiveSearchInstanceTrialInstanceVariableId" = "ExhaustiveSearchInstanceTrialInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceVariable"."ExhaustiveSearchInstanceTrialInstanceVariableId" = "ExhaustiveSearchInstanceTrialInstanceVariable"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceTrialInstanceVariable table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity {
        int ExhaustiveSearchInstanceTrialInstanceVariableId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstanceVariable {
        int ExhaustiveSearchInstanceTrialInstanceVariableId FK
    }
    ExhaustiveSearchInstanceTrialInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceVariable {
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
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity }o--o| ExhaustiveSearchInstanceTrialInstanceVariable : "ExhaustiveSearchInstanceTrialInstanceVariableId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstanceVariable }o--o| ExhaustiveSearchInstanceTrialInstanceVariable : "ExhaustiveSearchInstanceTrialInstanceVariableId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceVariable }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceVariable }o..o| ExhaustiveSearchInstanceVariable : "ExhaustiveSearchInstanceVariableId = Id, by name"
    ExhaustiveSearchInstanceTrialInstanceVariable }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceTrialInstanceVariable code

The ExhaustiveSearchInstanceTrialInstanceVariable table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceTrialInstanceVariable` in `Jube.Data/Poco/ExhaustiveSearchInstanceTrialInstanceVariable.cs`.
