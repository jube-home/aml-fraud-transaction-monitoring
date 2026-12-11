---
layout: default
title: AskJoobyAnalyticsTrainedModelVersion
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyAnalyticsTrainedModelVersion

One fitted version of an Advanced Analytics model, carrying the serialised model, its variables, its metrics and its calibrator as JSON, and naming the training run that produced it. Unlike the other tables whose names end in Version, this is not an audit copy: these are the real artefacts, and AskJoobyAnalyticsTrainedModel.ActiveVersionId points at the one in use.

The AskJoobyAnalyticsTrainedModelVersion table is in the Ask Jooby area of the database schema and has 12 columns.

Dynamic SQL may read the AskJoobyAnalyticsTrainedModelVersion table.

## AskJoobyAnalyticsTrainedModelVersion columns

```sql
CREATE TABLE "AskJoobyAnalyticsTrainedModelVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsTrainedModelId" integer NOT NULL,
    "VersionNumber" integer NOT NULL,
    "ModelJson" json NOT NULL,
    "VariablesJson" jsonb,
    "MetricsJson" jsonb,
    "CalibratorJson" json,
    "AdvancedAnalyticsTrainingRunId" integer,
    "CreatedDate" timestamp without time zone NOT NULL,
    "CreatedUser" text,
    CONSTRAINT "PK_AskJoobyAnalyticsTrainedModelVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_AskJoobyAnalyticsTrainedModelVersion_Guid" UNIQUE ("Guid"),
    CONSTRAINT "UQ_AskJoobyAnalyticsTrainedModelVersion_Number" UNIQUE ("AskJoobyAnalyticsTrainedModelId", "VersionNumber"),
    CONSTRAINT "FK_AskJoobyAnalyticsTrainedModelVersion_Model" FOREIGN KEY ("AskJoobyAnalyticsTrainedModelId") REFERENCES "AskJoobyAnalyticsTrainedModel" ("Id"),
    CONSTRAINT "FK_AskJoobyAnalyticsTrainedModelVersion_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AskJoobyAnalyticsTrainedModelVersion_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyAnalyticsTrainedModelVersion" IS 'One fitted version of an Advanced Analytics model, carrying the serialised model, its variables, its metrics and its calibrator as JSON, and naming the training run that produced it. Unlike the other tables whose names end in Version, this is not an audit copy: these are the real artefacts, and AskJoobyAnalyticsTrainedModel.ActiveVersionId points at the one in use.';
```

## AskJoobyAnalyticsTrainedModelVersion indexes

The AskJoobyAnalyticsTrainedModelVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## AskJoobyAnalyticsTrainedModelVersion relationships

The AskJoobyAnalyticsTrainedModelVersion table joins to these tables:

```text
"AskJoobyAnalyticsTrainedModelVersion"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsTrainedModelVersion"."AskJoobyAnalyticsTrainedModelId" = "AskJoobyAnalyticsTrainedModel"."Id" (declared, many to one)
"AskJoobyAnalyticsTrainedModelVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyAnalyticsTrainedModelVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AskJoobyAnalyticsTrainedModel {
        int Id PK
    }
    AskJoobyAnalyticsTrainedModelVersion {
        int Id PK
        int TenantRegistryId FK
        int AskJoobyAnalyticsTrainedModelId FK
        int AdvancedAnalyticsTrainingRunId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyAnalyticsTrainedModelVersion }o--o| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AskJoobyAnalyticsTrainedModelVersion }o--|| AskJoobyAnalyticsTrainedModel : "AskJoobyAnalyticsTrainedModelId = Id, declared"
    AskJoobyAnalyticsTrainedModelVersion }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyAnalyticsTrainedModelVersion code

The AskJoobyAnalyticsTrainedModelVersion table is mapped by the class `Jube.Data.Poco.AskJoobyAnalyticsTrainedModelVersion` in `Jube.Data/Poco/AskJoobyAnalyticsTrainedModelVersion.cs`.
