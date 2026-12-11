---
layout: default
title: EntityAnalysisModelActivationRuleCounterHistory
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelActivationRuleCounterHistory

Periodic snapshots of an activation rule's evaluation and activation counters per instance, which is what the activation rate over time is drawn from.

The EntityAnalysisModelActivationRuleCounterHistory table is in the Models area of the database schema and has 7 columns.

Dynamic SQL may read the EntityAnalysisModelActivationRuleCounterHistory table.

## EntityAnalysisModelActivationRuleCounterHistory columns

```sql
CREATE TABLE "EntityAnalysisModelActivationRuleCounterHistory" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelActivationRuleId" integer,
    "EvaluationCounter" bigint,
    "ActivationCounter" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" text,
    "ForcedActivationCounter" bigint,
    CONSTRAINT "PK_EntityAnalysisModelActivationRuleCounterHistory" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelActivationRuleCounterHistory_EntityAnalys" FOREIGN KEY ("EntityAnalysisModelActivationRuleId") REFERENCES "EntityAnalysisModelActivationRule" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelActivationRuleCounterHistory" IS 'Periodic snapshots of an activation rule''s evaluation and activation counters per instance, which is what the activation rate over time is drawn from.';
```

## EntityAnalysisModelActivationRuleCounterHistory indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelActivationRuleCounterHistory_CreatedDate" ON "EntityAnalysisModelActivationRuleCounterHistory" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelActivationRuleCounterHistory_EntityAnalys" ON "EntityAnalysisModelActivationRuleCounterHistory" USING btree ("EntityAnalysisModelActivationRuleId");
```

## EntityAnalysisModelActivationRuleCounterHistory relationships

The EntityAnalysisModelActivationRuleCounterHistory table joins to these tables:

```text
"EntityAnalysisModelActivationRuleCounterHistory"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelActivationRuleCounterHistory table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelActivationRule {
        int Id PK
    }
    EntityAnalysisModelActivationRuleCounterHistory {
        int Id PK
        int EntityAnalysisModelActivationRuleId FK
    }
    EntityAnalysisModelActivationRuleCounterHistory }o--o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelActivationRuleCounterHistory code

The EntityAnalysisModelActivationRuleCounterHistory table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelActivationRuleCounterHistory` in `Jube.Data/Poco/EntityAnalysisModelActivationRuleCounterHistory.cs`.
