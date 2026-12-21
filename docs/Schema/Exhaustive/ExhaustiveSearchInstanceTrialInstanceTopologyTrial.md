---
layout: default
title: ExhaustiveSearchInstanceTrialInstanceTopologyTrial
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceTrialInstanceTopologyTrial

One layer and neuron count tried during the topology search, with the score it reached and how many trials had passed without improvement.

The ExhaustiveSearchInstanceTrialInstanceTopologyTrial table is in the Exhaustive area of the database schema and has 12 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceTrialInstanceTopologyTrial table.

## ExhaustiveSearchInstanceTrialInstanceTopologyTrial columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceTrialInstanceTopologyTrial" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceTrialInstanceId" integer,
    "TrialsSinceImprovement" integer,
    "TopologyTrials" integer,
    "Layer" integer,
    "Neurons" integer,
    "Score" double precision,
    "Finalisation" smallint,
    "CreatedDate" timestamp without time zone,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceTrialInstanceTopologyTrial" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceTrialInstanceTopologyTrial_ImportId_" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "IX_Truncated_ESITITTT_ESITITTT" FOREIGN KEY ("ExhaustiveSearchInstanceTrialInstanceId") REFERENCES "ExhaustiveSearchInstanceTrialInstance" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceTrialInstanceTopologyTrial" IS 'One layer and neuron count tried during the topology search, with the score it reached and how many trials had passed without improvement.';
```

## ExhaustiveSearchInstanceTrialInstanceTopologyTrial indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceTopologyTrial_Exhaustiv" ON "ExhaustiveSearchInstanceTrialInstanceTopologyTrial" USING btree ("ExhaustiveSearchInstanceTrialInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstanceTrialInstanceTopologyTrial_ImportId" ON "ExhaustiveSearchInstanceTrialInstanceTopologyTrial" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceTrialInstanceTopologyTrial relationships

The ExhaustiveSearchInstanceTrialInstanceTopologyTrial table joins to these tables:

```text
"ExhaustiveSearchInstanceTrialInstanceTopologyTrial"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceTopologyTrial"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceTrialInstanceTopologyTrial table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstanceTrialInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial {
        int Id PK
        int ExhaustiveSearchInstanceTrialInstanceId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial }o--o| ExhaustiveSearchInstanceTrialInstance : "ExhaustiveSearchInstanceTrialInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceTrialInstanceTopologyTrial code

The ExhaustiveSearchInstanceTrialInstanceTopologyTrial table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceTrialInstanceTopologyTrial` in `Jube.Data/Poco/ExhaustiveSearchInstanceTrialInstanceTopologyTrial.cs`.
