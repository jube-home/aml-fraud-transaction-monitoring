---
layout: default
title: EntityAnalysisModelGatewayRuleCounterHistory
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelGatewayRuleCounterHistory

Periodic snapshots of a gateway rule's evaluation and activation counters per instance.

The EntityAnalysisModelGatewayRuleCounterHistory table is in the Models area of the database schema and has 6 columns.

Dynamic SQL may read the EntityAnalysisModelGatewayRuleCounterHistory table.

## EntityAnalysisModelGatewayRuleCounterHistory columns

```sql
CREATE TABLE "EntityAnalysisModelGatewayRuleCounterHistory" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGatewayRuleId" integer,
    "EvaluationCounter" bigint,
    "ActivationCounter" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" text,
    CONSTRAINT "PK_EntityAnalysisModelGatewayRuleCounterHistory" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelGatewayRuleCounterHistory_EntityAnalysisM" FOREIGN KEY ("EntityAnalysisModelGatewayRuleId") REFERENCES "EntityAnalysisModelGatewayRule" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelGatewayRuleCounterHistory" IS 'Periodic snapshots of a gateway rule''s evaluation and activation counters per instance.';
```

## EntityAnalysisModelGatewayRuleCounterHistory indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelGatewayRuleCounterHistory_CreatedDate" ON "EntityAnalysisModelGatewayRuleCounterHistory" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelGatewayRuleCounterHistory_EntityAnalysisM" ON "EntityAnalysisModelGatewayRuleCounterHistory" USING btree ("EntityAnalysisModelGatewayRuleId");
```

## EntityAnalysisModelGatewayRuleCounterHistory relationships

The EntityAnalysisModelGatewayRuleCounterHistory table joins to these tables:

```text
"EntityAnalysisModelGatewayRuleCounterHistory"."EntityAnalysisModelGatewayRuleId" = "EntityAnalysisModelGatewayRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelGatewayRuleCounterHistory table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelGatewayRule {
        int Id PK
    }
    EntityAnalysisModelGatewayRuleCounterHistory {
        int Id PK
        int EntityAnalysisModelGatewayRuleId FK
    }
    EntityAnalysisModelGatewayRuleCounterHistory }o--o| EntityAnalysisModelGatewayRule : "EntityAnalysisModelGatewayRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelGatewayRuleCounterHistory code

The EntityAnalysisModelGatewayRuleCounterHistory table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelGatewayRuleCounterHistory` in `Jube.Data/Poco/EntityAnalysisModelGatewayRuleCounterHistory.cs`.
