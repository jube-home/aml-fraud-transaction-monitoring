---
layout: default
title: AdvancedAnalyticsTrainingRunVariable
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRunVariable

The input variables of a training run as the run itself saw them: the statistics used to normalise each one, what it imputed for a missing value, how often a value was missing, and how important the fitted model found it.

The AdvancedAnalyticsTrainingRunVariable table is in the Advanced Analytics area of the database schema and has 14 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRunVariable table.

## AdvancedAnalyticsTrainingRunVariable columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRunVariable" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunId" integer NOT NULL,
    "VariableSequence" integer NOT NULL,
    "Name" text NOT NULL,
    "Mean" double precision,
    "StandardDeviation" double precision,
    "Minimum" double precision,
    "Maximum" double precision,
    "ImputationValue" double precision,
    "MissingCount" bigint,
    "RowCount" bigint,
    "Importance" double precision,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRunVariable" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunVariable_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunVariable_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunVariable_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRunVariable" IS 'The input variables of a training run as the run itself saw them: the statistics used to normalise each one, what it imputed for a missing value, how often a value was missing, and how important the fitted model found it.';
```

## AdvancedAnalyticsTrainingRunVariable indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsRunVariable_Instance" ON "AdvancedAnalyticsTrainingRunVariable" USING btree ("AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsRunVariable_Tenant_Run" ON "AdvancedAnalyticsTrainingRunVariable" USING btree ("TenantRegistryId", "AdvancedAnalyticsTrainingRunId");
```

## AdvancedAnalyticsTrainingRunVariable relationships

The AdvancedAnalyticsTrainingRunVariable table joins to these tables:

```text
"AdvancedAnalyticsTrainingRunVariable"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AdvancedAnalyticsTrainingRunVariable table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunVariable {
        int Id PK
        int TenantRegistryId FK
        int AskJoobyAnalyticsInstanceId FK
        int AdvancedAnalyticsTrainingRunId FK
    }
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunVariable }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsTrainingRunVariable code

The AdvancedAnalyticsTrainingRunVariable table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRunVariable` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRunVariable.cs`.
