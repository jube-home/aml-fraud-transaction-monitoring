---
layout: default
title: EntityAnalysisModelActivationRuleVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelActivationRuleVersion

Audit history for EntityAnalysisModelActivationRule. On update the superseded EntityAnalysisModelActivationRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelActivationRuleId points back at the live row. See EntityAnalysisModelActivationRule for what the columns mean.

The EntityAnalysisModelActivationRuleVersion table is in the Models area of the database schema and has 61 columns.

Dynamic SQL may read the EntityAnalysisModelActivationRuleVersion table.

## EntityAnalysisModelActivationRuleVersion columns

EntityAnalysisModelActivationRuleVersion: columns 1 to 21 of 61.

```sql
CREATE TABLE "EntityAnalysisModelActivationRuleVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelActivationRuleId" integer,
    "EntityAnalysisModelId" integer,
    "BuilderRuleScript" text,
    "Json" jsonb,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "ResponseElevation" integer,
    "CaseWorkflowGuid" uuid,
    "EnableCaseWorkflow" smallint,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Version" integer,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "InheritedId" integer,
    "DeletedDate" timestamp without time zone,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "EntityAnalysisModelTtlCounterGuid" uuid,
    "EntityAnalysisModelGuidTtlCounter" uuid,
    "ResponsePayload" smallint
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
);
COMMENT ON TABLE "EntityAnalysisModelActivationRuleVersion" IS 'Audit history for EntityAnalysisModelActivationRule. On update the superseded EntityAnalysisModelActivationRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelActivationRuleId points back at the live row. See EntityAnalysisModelActivationRule for what the columns mean.';
```

EntityAnalysisModelActivationRuleVersion: columns 22 to 42 of 61.

```sql
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableTtlCounter" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ResponseElevationContent" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "SendToActivationWatcher" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ResponseElevationForeColor" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ResponseElevationBackColor" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "CaseWorkflowStatusGuid" uuid;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ActivationSample" double precision;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ActivationCounter" bigint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ActivationCounterDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ResponseElevationRedirect" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ReportTable" smallint;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "NotificationBody" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "CoderRuleScript" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "RuleScriptTypeId" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableResponseElevation" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "CaseKey" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ResponseElevationKey" text;
```

EntityAnalysisModelActivationRuleVersion: columns 43 to 61 of 61.

```sql
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableBypass" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "BypassSuspendInterval" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "BypassSuspendValue" integer;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "BypassSuspendSample" double precision;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "Visible" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableReprocessing" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableOverride" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "Priority" double precision;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EvaluationCounter" bigint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableForce" smallint;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "OverrideKey" text;
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "Shadow" smallint;
-- Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.Shadow.
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Activation Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelActivationRule.
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "EnableProcess" smallint;
-- Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.EnableProcess.
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "ProcessDefinitionKey" character varying(64);
-- Version history of EntityAnalysisModelActivationRule.ProcessDefinitionKey.
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD COLUMN "NotificationCarriedToRangeGuid" uuid;
-- Version history of EntityAnalysisModelActivationRule.NotificationCarriedToRangeGuid.
```

EntityAnalysisModelActivationRuleVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD CONSTRAINT "PK_EntityAnalysisModelActivationRuleVersion" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelActivationRuleVersion" ADD CONSTRAINT "FK_EntityAnalysisModelActivationRuleVersion_EntityAnalysisModel" FOREIGN KEY ("EntityAnalysisModelActivationRuleId") REFERENCES "EntityAnalysisModelActivationRule" ("Id");
```

## EntityAnalysisModelActivationRuleVersion indexes

The EntityAnalysisModelActivationRuleVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelActivationRuleVersion relationships

The EntityAnalysisModelActivationRuleVersion table joins to these tables:

```text
"EntityAnalysisModelActivationRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelActivationRuleVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelActivationRuleVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelActivationRule {
        int Id PK
    }
    EntityAnalysisModelActivationRuleVersion {
        int Id PK
        int EntityAnalysisModelActivationRuleId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelActivationRuleVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelActivationRuleVersion }o--o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelActivationRuleVersion code

The EntityAnalysisModelActivationRuleVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelActivationRuleVersion` in `Jube.Data/Poco/EntityAnalysisModelActivationRuleVersion.cs`.
