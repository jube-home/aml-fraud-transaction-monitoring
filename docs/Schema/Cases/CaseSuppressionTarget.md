---
layout: default
title: CaseSuppressionTarget
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSuppressionTarget

What a request asks to suppress or force: a whole model (RuleName null) or one activation rule on a model. Once applied, AppliedOverrideId points at the row created in EntityAnalysisModelOverride (no RuleName) or EntityAnalysisModelActivationRuleOverride (RuleName set).

The CaseSuppressionTarget table is in the Cases area of the database schema and has 8 columns.

Dynamic SQL may read the CaseSuppressionTarget table.

## CaseSuppressionTarget columns

```sql
CREATE TABLE "CaseSuppressionTarget" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseSuppressionId" integer NOT NULL,
    -- The request the target belongs to, matching CaseSuppression.Id.
    "EntityAnalysisModelGuid" uuid NOT NULL,
    -- The model, by Guid.
    "EntityAnalysisModelName" text,
    -- The model name when the request was made, so the request reads after a rename.
    "RuleName" text,
    -- The activation rule name, or null for the whole model.
    "OverrideKindId" integer DEFAULT (0) NOT NULL,
    -- How the override acts. 0 Suppress, 1 Force (permission 62), the same values as the override tables.
    "AppliedOverrideId" integer,
    -- Id of the override row created or found already in force when the request was approved; null until applied.
    "AppliedDate" timestamp without time zone,
    -- When the override was created from the target (UTC). Null until the request is applied.
    CONSTRAINT "PK_CaseSuppressionTarget" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseSuppressionTarget_CaseSuppressionId_CaseSuppression_Id" FOREIGN KEY ("CaseSuppressionId") REFERENCES "CaseSuppression" ("Id")
);
COMMENT ON TABLE "CaseSuppressionTarget" IS 'What a request asks to suppress or force: a whole model (RuleName null) or one activation rule on a model. Once applied, AppliedOverrideId points at the row created in EntityAnalysisModelOverride (no RuleName) or EntityAnalysisModelActivationRuleOverride (RuleName set).';
```

## CaseSuppressionTarget indexes

```sql
CREATE INDEX "IX_CaseSuppressionTarget_AppliedOverrideId" ON "CaseSuppressionTarget" USING btree ("AppliedOverrideId");
CREATE INDEX "IX_CaseSuppressionTarget_CaseSuppressionId" ON "CaseSuppressionTarget" USING btree ("CaseSuppressionId");
```

## CaseSuppressionTarget relationships

The CaseSuppressionTarget table joins to these tables:

```text
"CaseSuppressionTarget"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
```

The diagram of the CaseSuppressionTarget table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseSuppression {
        int Id PK
    }
    CaseSuppressionTarget {
        int Id PK
        int CaseSuppressionId FK
    }
    CaseSuppressionTarget }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseSuppressionTarget code

The CaseSuppressionTarget table is mapped by the class `Jube.Data.Poco.CaseSuppressionTarget` in `Jube.Data/Poco/CaseSuppressionTarget.cs`.
