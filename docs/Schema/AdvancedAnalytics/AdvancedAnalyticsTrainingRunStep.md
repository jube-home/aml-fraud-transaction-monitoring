---
layout: default
title: AdvancedAnalyticsTrainingRunStep
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRunStep

The pipeline steps of a training run in order, each with its own status, timing and error, which is what the progress display reads to say what the run is doing now.

The AdvancedAnalyticsTrainingRunStep table is in the Advanced Analytics area of the database schema and has 11 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRunStep table.

## AdvancedAnalyticsTrainingRunStep columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRunStep" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunId" integer NOT NULL,
    "StepOrder" integer NOT NULL,
    "Step" integer NOT NULL,
    "StatusId" integer NOT NULL,
    "StartedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "DurationMilliseconds" double precision,
    "Error" text,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRunStep" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunStep_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunStep_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunStep_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRunStep" IS 'The pipeline steps of a training run in order, each with its own status, timing and error, which is what the progress display reads to say what the run is doing now.';
```

## AdvancedAnalyticsTrainingRunStep indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsRunStep_Instance" ON "AdvancedAnalyticsTrainingRunStep" USING btree ("AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsRunStep_Tenant_Run" ON "AdvancedAnalyticsTrainingRunStep" USING btree ("TenantRegistryId", "AdvancedAnalyticsTrainingRunId");
```

## AdvancedAnalyticsTrainingRunStep relationships

The AdvancedAnalyticsTrainingRunStep table joins to these tables:

```text
"AdvancedAnalyticsTrainingRunStep"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AdvancedAnalyticsTrainingRunStep table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunStep {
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
    AdvancedAnalyticsTrainingRunStep }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunStep }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunStep }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsTrainingRunStep code

The AdvancedAnalyticsTrainingRunStep table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRunStep` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRunStep.cs`.
