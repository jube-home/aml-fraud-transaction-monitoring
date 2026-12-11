---
layout: default
title: EntityAnalysisModelActivationRule
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelActivationRule

An activation rule: the rule that decides whether a transaction is acted on, carrying the response elevation it raises, the case it opens, the counter it increments, the notification it sends and the override and bypass behaviour around it. The running counts of evaluations and activations are kept on the row.

The EntityAnalysisModelActivationRule table is in the Models area of the database schema and has 64 columns.

Dynamic SQL may read the EntityAnalysisModelActivationRule table.

## EntityAnalysisModelActivationRule columns

EntityAnalysisModelActivationRule: columns 1 to 22 of 64.

```sql
CREATE TABLE "EntityAnalysisModelActivationRule" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "BuilderRuleScript" text,
    "Json" jsonb,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "ResponseElevation" integer,
    -- The integer response elevation level this rule raises when it matches. It must fall in an active EntityAnalysisModelResponseElevationRange of the model for the elevation to be sent out. Was a floating point number before ranges were introduced; existing values were rounded and given a range each.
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
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "EnableTtlCounter" smallint,
    "ResponseElevationContent" text,
    "SendToActivationWatcher" smallint,
    "ResponseElevationForeColor" text,
    "ResponseElevationBackColor" text
);
COMMENT ON TABLE "EntityAnalysisModelActivationRule" IS 'An activation rule: the rule that decides whether a transaction is acted on, carrying the response elevation it raises, the case it opens, the counter it increments, the notification it sends and the override and bypass behaviour around it. The running counts of evaluations and activations are kept on the row.';
```

EntityAnalysisModelActivationRule: columns 23 to 44 of 64.

```sql
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ActivationSample" double precision;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ActivationCounter" bigint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ActivationCounterDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ResponseElevationRedirect" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ReportTable" smallint;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "NotificationBody" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "CoderRuleScript" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "RuleScriptTypeId" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableResponseElevation" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "CaseKey" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ResponseElevationKey" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableBypass" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "BypassSuspendInterval" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "BypassSuspendValue" integer;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "BypassSuspendSample" double precision;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "Visible" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableReprocessing" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableOverride" smallint;
```

EntityAnalysisModelActivationRule: columns 45 to 64 of 64.

```sql
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EntityAnalysisModelTtlCounterGuid" uuid;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EntityAnalysisModelGuidTtlCounter" uuid;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "CaseWorkflowStatusGuid" uuid;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "CaseWorkflowGuid" uuid;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "Priority" double precision;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EvaluationCounter" bigint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "Compiled" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "CompileError" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ForcedActivationCounter" bigint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableForce" smallint;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "OverrideKey" text;
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "Shadow" smallint;
-- Flag (1 true, 0 false). When true the rule is evaluated and every match is recorded in the archive under shadowActivation, but the match has no effect: no response elevation, case, hold, notification, webhook, TTL counter increment, activation watcher entry or rule chaining.
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Activation Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "EnableProcess" smallint;
-- Flag (1 true, 0 false). When true a match of the rule queues an Activation rule matched process event that starts the process named by ProcessDefinitionKey. The process has no case. A shadow rule never starts a process.
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "ProcessDefinitionKey" character varying(64);
-- The definition key of the approved BPMN process started when the rule matches. Required when EnableProcess is true.
ALTER TABLE "EntityAnalysisModelActivationRule" ADD COLUMN "NotificationCarriedToRangeGuid" uuid;
-- Guid of the EntityAnalysisModelResponseElevationRange the upgrade from version 1 carried this rule's notification onto. While it is null and EnableNotification is 1 the rule still sends its own notification on each activation, as version 1 did; once set, the range sends it and the rule does not, so the two never both send. Null for every rule made in version 2.
```

EntityAnalysisModelActivationRule: constraints.

```sql
ALTER TABLE "EntityAnalysisModelActivationRule" ADD CONSTRAINT "PK_EntityAnalysisModelActivationRule" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelActivationRule" ADD CONSTRAINT "FK_EntityAnalysisModelActivationRule_EntityAnalysisModelId_Enti" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelActivationRule" ADD CONSTRAINT "FK_EntityAnalysisModelActivationRule_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelActivationRule indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelActivationRule_CaseWorkflowGuid" ON "EntityAnalysisModelActivationRule" USING btree ("CaseWorkflowGuid");
CREATE INDEX "IX_EntityAnalysisModelActivationRule_CaseWorkflowStatusGuid" ON "EntityAnalysisModelActivationRule" USING btree ("CaseWorkflowStatusGuid");
CREATE INDEX "IX_EntityAnalysisModelActivationRule_EntityAnalysisModelGuidTtl" ON "EntityAnalysisModelActivationRule" USING btree ("EntityAnalysisModelGuidTtlCounter");
CREATE INDEX "IX_EntityAnalysisModelActivationRule_EntityAnalysisModelId_Dele" ON "EntityAnalysisModelActivationRule" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelActivationRule_EntityAnalysisModelTtlCoun" ON "EntityAnalysisModelActivationRule" USING btree ("EntityAnalysisModelTtlCounterGuid");
CREATE INDEX "IX_EntityAnalysisModelActivationRule_Guid" ON "EntityAnalysisModelActivationRule" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelActivationRule_ImportId" ON "EntityAnalysisModelActivationRule" USING btree ("ImportId");
```

## EntityAnalysisModelActivationRule relationships

The EntityAnalysisModelActivationRule table joins to these tables:

```text
"EntityAnalysisModelActivationRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelActivationRule table:

```text
"Archive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"ArchiveVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"EntityAnalysisModelActivationRuleCounterHistory"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (declared, many to zero or one)
"MockArchive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
```

The EntityAnalysisModelActivationRule table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowStatus"."Guid" = "EntityAnalysisModelActivationRule"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModelActivationRule table shows it with 8 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        int EntityAnalysisModelActivationRuleId
    }
    ArchiveVersion {
        int EntityAnalysisModelActivationRuleId
    }
    CaseWorkflowStatus {
        uuid Guid
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelActivationRule {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
        uuid CaseWorkflowStatusGuid
    }
    EntityAnalysisModelActivationRuleCounterHistory {
        int EntityAnalysisModelActivationRuleId FK
    }
    EntityAnalysisModelActivationRuleVersion {
        int EntityAnalysisModelActivationRuleId FK
    }
    Import {
        int Id PK
    }
    MockArchive {
        int EntityAnalysisModelActivationRuleId
    }
    Archive }o..o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, by name"
    ArchiveVersion }o..o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, by name"
    CaseWorkflowStatus }o..o{ EntityAnalysisModelActivationRule : "Guid = CaseWorkflowStatusGuid, mapped in code, direction unknown"
    EntityAnalysisModelActivationRule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelActivationRule }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelActivationRuleCounterHistory }o--o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, declared"
    EntityAnalysisModelActivationRuleVersion }o--o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, declared"
    MockArchive }o..o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelActivationRule code

The EntityAnalysisModelActivationRule table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelActivationRule` in `Jube.Data/Poco/EntityAnalysisModelActivationRule.cs`.
