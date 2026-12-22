---
layout: default
title: EntityAnalysisModel
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModel

The central configuration object: one entity analysis model, defining how a transaction payload is read, which caches and archives are enabled, what the response elevation limits are, and every switch that governs invocation. Almost every other configuration table in the system hangs from this one.

The EntityAnalysisModel table is in the Models area of the database schema and has 53 columns.

Dynamic SQL may read the EntityAnalysisModel table.

## EntityAnalysisModel columns

EntityAnalysisModel: columns 1 to 18 of 53.

```sql
CREATE TABLE "EntityAnalysisModel" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Guid" uuid,
    "EntryXPath" text,
    "ReferenceDateXPath" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "EntryName" text,
    "ReferenceDateName" text,
    "TenantRegistryId" integer,
    "CacheFetchLimit" integer
);
COMMENT ON TABLE "EntityAnalysisModel" IS 'The central configuration object: one entity analysis model, defining how a transaction payload is read, which caches and archives are enabled, what the response elevation limits are, and every switch that governs invocation. Almost every other configuration table in the system hangs from this one.';
```

EntityAnalysisModel: columns 19 to 36 of 53.

```sql
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "ReferenceDatePayloadLocationTypeId" smallint;
-- Where the transaction's reference date comes from. 1=Body, read from the payload at ReferenceDateXPath; 3=Now, the time of invocation, in which case ReferenceDateXPath is not used.
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxResponseElevation" double precision;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxResponseElevationInterval" text;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxResponseElevationValue" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxResponseElevationThreshold" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxActivationWatcherInterval" text;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxActivationWatcherValue" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "MaxActivationWatcherThreshold" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "ActivationWatcherSample" double precision;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "PromoteActivationArchive" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableCache" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableRdbmsArchive" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableTtlCounter" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableSanctionCache" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableActivationArchive" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableActivationWatcher" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableResponseElevationLimit" smallint;
```

EntityAnalysisModel: columns 37 to 53 of 53.

```sql
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableImplicitAsync" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "ImplicitAsyncTimeoutMilliseconds" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableTrace" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "LogsWarnThresholdMilliseconds" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableLogsInResponse" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableSampling" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "SamplePercentage" double precision;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableLogsInfo" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableLogsWarnThreshold" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnableLogs" smallint;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "CacheTtlInterval" text;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "CacheTtlIntervalValue" integer;
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EnablePayloadJObject" smallint;
-- Switch for the request payload document: 1 parses every request into a Newtonsoft JObject that is held on the payload and available to inline scripts, 0 reads only the configured request XPaths in a single streaming pass and builds the JObject only if something asks for it. 0 is faster but only applies while every request XPath, the entry XPath and the reference date XPath are simple dotted or indexed paths; otherwise the model parses as if the switch were 1. Null is treated as 1.
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Model is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "EntryPayloadLocationTypeId" smallint;
-- The format of the request body and of the response the model answers with: 1 is JSON, 2 is XML. The request paths of the model are JSONPath for 1 and XPath for 2. Everything inside the engine remains JSON for either. Null is treated as 1.
ALTER TABLE "EntityAnalysisModel" ADD COLUMN "ApprovalRequirements" text;
-- The number of approvals each kind of record of this Model needs before a change to it takes effect, as a JSON object keyed by the approval kind id with a value from 0 to 10, for example {"3":2,"22":0}. 0 means a change of that kind is approved as it is saved. A kind that is not named takes the ApprovalsRequired setting of the platform. The value is part of the Model, so changing it is itself a change to the Model that waits for approval, and only the approved value is used. Null when no kind departs from the platform setting.
```

EntityAnalysisModel: constraints.

```sql
ALTER TABLE "EntityAnalysisModel" ADD CONSTRAINT "PK_EntityAnalysisModel" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModel" ADD CONSTRAINT "FK_EntityAnalysisModel_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
ALTER TABLE "EntityAnalysisModel" ADD CONSTRAINT "FK_EntityAnalysisModel_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id");
```

## EntityAnalysisModel indexes

```sql
CREATE INDEX "IX_EntityAnalysisModel_Guid" ON "EntityAnalysisModel" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModel_ImportId" ON "EntityAnalysisModel" USING btree ("ImportId");
CREATE INDEX "IX_EntityAnalysisModel_Name_Trgm" ON "EntityAnalysisModel" USING gin ((lower("Name")) gin_trgm_ops);
```

## EntityAnalysisModel relationships

The EntityAnalysisModel table joins to these tables:

```text
"EntityAnalysisModel"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the EntityAnalysisModel table:

```text
"Archive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ArchiveKeyReindex"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL)
"ArchiveVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"CacheAbstraction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheAbstraction" not readable by dynamic SQL)
"CachePayload"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayload" not readable by dynamic SQL)
"CachePayloadLatest"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayloadLatest" not readable by dynamic SQL)
"CacheReferenceDate"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheReferenceDate" not readable by dynamic SQL)
"CacheSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheSanction" not readable by dynamic SQL)
"CacheTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"CaseWorkflow"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"CaseWorkflowVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionCalculation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionCalculationVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelAbstractionRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelActivationRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelBacktestInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one)
"EntityAnalysisModelDictionaryVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelEngineSnapshot"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL)
"EntityAnalysisModelGatewayRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelGraphRecall"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to one, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
"EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelGraphRecallVersion" not readable by dynamic SQL)
"EntityAnalysisModelHoldDecision"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelHoldDecision" not readable by dynamic SQL)
"EntityAnalysisModelHoldDecisionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelHoldDecisionVersion" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptationVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelHttpAdaptationVersion" not readable by dynamic SQL)
"EntityAnalysisModelInlineFunction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineFunctionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineScript"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelListVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelReleaseHook"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL)
"EntityAnalysisModelReprocessingRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelRequestXpath"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelRequestXpathVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRange"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelSampleExecutionLog"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSanctionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelSvirfd"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to one, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
"EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelSvirfdVersion" not readable by dynamic SQL)
"EntityAnalysisModelSynchronisationSchedule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTag"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTagVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTtlCounterVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"MockArchive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ModelDriftObservation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL)
"RespMessageQueueDeadLetter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL)
"RespMessageQueuePerformanceCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (mapped in code, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL)
"SanctionRescreenHit"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
```

The EntityAnalysisModel table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"ArchiverStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"ArchiverWarning"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelActivationRuleOverride"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelAsynchronousQueueBalance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelDictionary"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelList"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelOverride"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelProcessingCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelResponseTimePipelineCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelRole"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelSearchKeyCalculationInstance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelTaskPerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the EntityAnalysisModel table shows it with 8 of the 77 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        int EntityAnalysisModelId FK
    }
    ArchiveVersion {
        int EntityAnalysisModelId FK
    }
    AskJoobyAnalyticsInstance {
        int EntityAnalysisModelId FK
    }
    CaseWorkflow {
        int EntityAnalysisModelId FK
    }
    CaseWorkflowVersion {
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelAbstractionCalculation {
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModelAbstractionRule {
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModelActivationRule {
        int EntityAnalysisModelId FK
    }
    Archive }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    ArchiveVersion }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    AskJoobyAnalyticsInstance }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    CaseWorkflow }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    CaseWorkflowVersion }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelAbstractionCalculation }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelAbstractionRule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelActivationRule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
```

The diagram does not draw the other 69 related tables of the EntityAnalysisModel table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModel code

The EntityAnalysisModel table is mapped by the class `Jube.Data.Poco.EntityAnalysisModel` in `Jube.Data/Poco/EntityAnalysisModel.cs`.
