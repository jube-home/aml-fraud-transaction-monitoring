---
layout: default
title: AdvancedAnalyticsTrainingRunIteration
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRunIteration

Per iteration progress within one trial of a training run: training and validation loss and the score at that iteration, which is what a learning curve is drawn from.

The AdvancedAnalyticsTrainingRunIteration table is in the Advanced Analytics area of the database schema and has 10 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRunIteration table.

## AdvancedAnalyticsTrainingRunIteration columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRunIteration" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunTrialId" integer,
    "IterationNumber" integer NOT NULL,
    "TrainLoss" double precision,
    "ValidationLoss" double precision,
    "Score" double precision,
    "RecordedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRunIteration" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunIteration_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunIteration_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunIteration_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsTrainingRunIteration_Trial" FOREIGN KEY ("AdvancedAnalyticsTrainingRunTrialId") REFERENCES "AdvancedAnalyticsTrainingRunTrial" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRunIteration" IS 'Per iteration progress within one trial of a training run: training and validation loss and the score at that iteration, which is what a learning curve is drawn from.';
```

## AdvancedAnalyticsTrainingRunIteration indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsRunIteration_Instance" ON "AdvancedAnalyticsTrainingRunIteration" USING btree ("AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsRunIteration_Tenant_Run" ON "AdvancedAnalyticsTrainingRunIteration" USING btree ("TenantRegistryId", "AdvancedAnalyticsTrainingRunId");
```

## AdvancedAnalyticsTrainingRunIteration relationships

The AdvancedAnalyticsTrainingRunIteration table joins to these tables:

```text
"AdvancedAnalyticsTrainingRunIteration"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."AdvancedAnalyticsTrainingRunTrialId" = "AdvancedAnalyticsTrainingRunTrial"."Id" (declared, many to zero or one)
"AdvancedAnalyticsTrainingRunIteration"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AdvancedAnalyticsTrainingRunIteration table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunIteration {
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
    AdvancedAnalyticsTrainingRunIteration }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunIteration }o--o| AdvancedAnalyticsTrainingRunTrial : "AdvancedAnalyticsTrainingRunTrialId = Id, declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsTrainingRunIteration code

The AdvancedAnalyticsTrainingRunIteration table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRunIteration` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRunIteration.cs`.
