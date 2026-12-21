---
layout: default
title: AskJoobyAnalyticsInstance
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyAnalyticsInstance

An Advanced Analytics configuration attached to one entity analysis model: the unit a trained model and its training runs hang from, named and switched on or off independently of the model itself.

The AskJoobyAnalyticsInstance table is in the Ask Jooby area of the database schema and has 17 columns.

Dynamic SQL may read the AskJoobyAnalyticsInstance table.

## AskJoobyAnalyticsInstance columns

```sql
CREATE TABLE "AskJoobyAnalyticsInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EntityAnalysisModelId" integer,
    "Name" text NOT NULL,
    "Active" smallint DEFAULT (0) NOT NULL,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "ResponsePayload" smallint DEFAULT (0) NOT NULL,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "ReportTable" smallint DEFAULT (0) NOT NULL,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "CreatedDate" timestamp without time zone NOT NULL,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "Version" integer DEFAULT (1) NOT NULL,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Ask Jooby Analytics Instance is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "MonitoringThreshold" double precision,
    -- The score at or above which this instance's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved. Applies to every trained model of the instance.
    CONSTRAINT "PK_AskJoobyAnalyticsInstance" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_AskJoobyAnalyticsInstance_Guid" UNIQUE ("Guid"),
    CONSTRAINT "FK_AskJoobyAnalyticsInstance_EntityAnalysisModel" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id"),
    CONSTRAINT "FK_AskJoobyAnalyticsInstance_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyAnalyticsInstance" IS 'An Advanced Analytics configuration attached to one entity analysis model: the unit a trained model and its training runs hang from, named and switched on or off independently of the model itself.';
```

## AskJoobyAnalyticsInstance indexes

```sql
CREATE INDEX "IX_AskJoobyAnalyticsInstance_Tenant_Model" ON "AskJoobyAnalyticsInstance" USING btree ("TenantRegistryId", "EntityAnalysisModelId");
CREATE UNIQUE INDEX "UX_AskJoobyAnalyticsInstance_Tenant_Name" ON "AskJoobyAnalyticsInstance" USING btree ("TenantRegistryId", (lower("Name"))) WHERE "Deleted" = 0;
```

## AskJoobyAnalyticsInstance relationships

The AskJoobyAnalyticsInstance table joins to these tables:

```text
"AskJoobyAnalyticsInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsInstance"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobyAnalyticsInstance table:

```text
"AdvancedAnalyticsTrainingRun"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunCurvePoint"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAnalyticsInstanceVersion"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAnalyticsTrainedModel"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
```

The diagram of the AskJoobyAnalyticsInstance table shows it with 8 of the 11 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunCurvePoint {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunIteration {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunMetric {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunStep {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunTrial {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunVariable {
        int AskJoobyAnalyticsInstanceId FK
    }
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    AskJoobyAnalyticsInstanceVersion {
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRun }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunStep }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AskJoobyAnalyticsInstanceVersion }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
```

The diagram does not draw the other 3 related tables of the AskJoobyAnalyticsInstance table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

## AskJoobyAnalyticsInstance code

The AskJoobyAnalyticsInstance table is mapped by the class `Jube.Data.Poco.AskJoobyAnalyticsInstance` in `Jube.Data/Poco/AskJoobyAnalyticsInstance.cs`.
