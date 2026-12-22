---
layout: default
title: AdvancedAnalyticsTrainingRunMetric
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRunMetric

Named evaluation metrics for one trial of a training run, each tied to the split it was measured on, so the same metric name appears once per split.

The AdvancedAnalyticsTrainingRunMetric table is in the Advanced Analytics area of the database schema and has 8 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRunMetric table.

## AdvancedAnalyticsTrainingRunMetric columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRunMetric" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunTrialId" integer,
    "Name" text NOT NULL,
    "Value" double precision,
    "Split" integer NOT NULL,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRunMetric" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunMetric_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunMetric_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunMetric_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsTrainingRunMetric_Trial" FOREIGN KEY ("AdvancedAnalyticsTrainingRunTrialId") REFERENCES "AdvancedAnalyticsTrainingRunTrial" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRunMetric" IS 'Named evaluation metrics for one trial of a training run, each tied to the split it was measured on, so the same metric name appears once per split.';
```

## AdvancedAnalyticsTrainingRunMetric indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsRunMetric_Instance" ON "AdvancedAnalyticsTrainingRunMetric" USING btree ("AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsRunMetric_Tenant_Run" ON "AdvancedAnalyticsTrainingRunMetric" USING btree ("TenantRegistryId", "AdvancedAnalyticsTrainingRunId");
```

## AdvancedAnalyticsTrainingRunMetric relationships

The AdvancedAnalyticsTrainingRunMetric table joins to these tables:

```text
"AdvancedAnalyticsTrainingRunMetric"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."AdvancedAnalyticsTrainingRunTrialId" = "AdvancedAnalyticsTrainingRunTrial"."Id" (declared, many to zero or one)
"AdvancedAnalyticsTrainingRunMetric"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AdvancedAnalyticsTrainingRunMetric table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunMetric {
        bigint Id PK
        int TenantRegistryId FK
        int AskJoobyAnalyticsInstanceId FK
        int AdvancedAnalyticsTrainingRunId FK
        int AdvancedAnalyticsTrainingRunTrialId FK
    }
    AdvancedAnalyticsTrainingRunTrial {
        int Id PK
    }
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunMetric }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunMetric }o--o| AdvancedAnalyticsTrainingRunTrial : "AdvancedAnalyticsTrainingRunTrialId = Id, declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsTrainingRunMetric code

The AdvancedAnalyticsTrainingRunMetric table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRunMetric` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRunMetric.cs`.
