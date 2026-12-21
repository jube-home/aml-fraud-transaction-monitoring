---
layout: default
title: AdvancedAnalyticsTrainingRunTrial
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRunTrial

One candidate model within a training run, with the hyperparameters it was given and the score it reached. Selected marks the trial that was promoted.

The AdvancedAnalyticsTrainingRunTrial table is in the Advanced Analytics area of the database schema and has 13 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRunTrial table.

## AdvancedAnalyticsTrainingRunTrial columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRunTrial" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunId" integer NOT NULL,
    "TrialNumber" integer NOT NULL,
    "StatusId" integer NOT NULL,
    "Hyperparameters" jsonb,
    "Score" double precision,
    "Selected" smallint DEFAULT (0) NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "CompletedDate" timestamp without time zone,
    "DurationMilliseconds" double precision,
    "Error" text,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRunTrial" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunTrial_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunTrial_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunTrial_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRunTrial" IS 'One candidate model within a training run, with the hyperparameters it was given and the score it reached. Selected marks the trial that was promoted.';
```

## AdvancedAnalyticsTrainingRunTrial indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsRunTrial_Instance" ON "AdvancedAnalyticsTrainingRunTrial" USING btree ("AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsRunTrial_Tenant_Run" ON "AdvancedAnalyticsTrainingRunTrial" USING btree ("TenantRegistryId", "AdvancedAnalyticsTrainingRunId");
```

## AdvancedAnalyticsTrainingRunTrial relationships

The AdvancedAnalyticsTrainingRunTrial table joins to these tables:

```text
"AdvancedAnalyticsTrainingRunTrial"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AdvancedAnalyticsTrainingRunTrial table:

```text
"AdvancedAnalyticsTrainingRunIteration"."AdvancedAnalyticsTrainingRunTrialId" = "AdvancedAnalyticsTrainingRunTrial"."Id" (declared, many to zero or one)
"AdvancedAnalyticsTrainingRunMetric"."AdvancedAnalyticsTrainingRunTrialId" = "AdvancedAnalyticsTrainingRunTrial"."Id" (declared, many to zero or one)
```

The diagram of the AdvancedAnalyticsTrainingRunTrial table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunIteration {
        int AdvancedAnalyticsTrainingRunTrialId FK
    }
    AdvancedAnalyticsTrainingRunMetric {
        int AdvancedAnalyticsTrainingRunTrialId FK
    }
    AdvancedAnalyticsTrainingRunTrial {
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
    AdvancedAnalyticsTrainingRunIteration }o--o| AdvancedAnalyticsTrainingRunTrial : "AdvancedAnalyticsTrainingRunTrialId = Id, declared"
    AdvancedAnalyticsTrainingRunMetric }o--o| AdvancedAnalyticsTrainingRunTrial : "AdvancedAnalyticsTrainingRunTrialId = Id, declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsTrainingRunTrial code

The AdvancedAnalyticsTrainingRunTrial table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRunTrial` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRunTrial.cs`.
