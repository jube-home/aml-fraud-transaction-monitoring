---
layout: default
title: ExhaustiveSearchInstanceTrialInstance
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceTrialInstance

One candidate topology tried during an Exhaustive search, with its score and the serialised network.

The ExhaustiveSearchInstanceTrialInstance table is in the Exhaustive area of the database schema and has 11 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceTrialInstance table.

## ExhaustiveSearchInstanceTrialInstance columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceTrialInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceId" integer,
    "CreatedDate" timestamp without time zone,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    "KindId" smallint,
    "Score" double precision,
    "Json" jsonb,
    "MetricsJson" jsonb,
    "VariablesJson" jsonb,
    CONSTRAINT "PK_ExhaustiveSearchInstanceTrialInstance" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstance_ExhaustiveSearchInstan" FOREIGN KEY ("ExhaustiveSearchInstanceId") REFERENCES "ExhaustiveSearchInstance" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstance_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceTrialInstance" IS 'One candidate topology tried during an Exhaustive search, with its score and the serialised network.';
```

## ExhaustiveSearchInstanceTrialInstance indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstance_ExhaustiveSearchInstan" ON "ExhaustiveSearchInstanceTrialInstance" USING btree ("ExhaustiveSearchInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstance_ImportId" ON "ExhaustiveSearchInstanceTrialInstance" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceTrialInstance relationships

The ExhaustiveSearchInstanceTrialInstance table joins to these tables:

```text
"ExhaustiveSearchInstanceTrialInstance"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstanceTrialInstance table:

```text
"ExhaustiveSearchInstancePromotedTrialInstance"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceRoc"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceTopologyTrial"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceTrialInstance table shows it with 8 of the 9 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstance {
        int Id PK
    }
    ExhaustiveSearchInstancePromotedTrialInstance {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstanceRoc {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstanceTrialInstance {
        int Id PK
        int ExhaustiveSearchInstanceId FK
    }
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstanceTrialInstanceSensitivity {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstanceTrialInstanceVariable {
        int ExhaustiveSearchInstanceTrialInstanceId FK
    }
    ExhaustiveSearchInstancePromotedTrialInstance }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstancePromotedTrialInstanceRoc }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstance }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceVariable }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
```

The diagram does not draw the other 1 related table of the ExhaustiveSearchInstanceTrialInstance table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceTrialInstance code

The ExhaustiveSearchInstanceTrialInstance table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceTrialInstance` in `Jube.Data/Poco/ExhaustiveSearchInstanceTrialInstance.cs`.
