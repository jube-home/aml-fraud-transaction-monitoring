---
layout: default
title: TenantRegistry
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# TenantRegistry

A tenant. Almost every table in the system is scoped to one of these, directly or through a chain of joins, and Landlord marks the tenant whose users administer the whole installation rather than one tenancy.

The TenantRegistry table is in the Security and Tenancy area of the database schema and has 20 columns.

Dynamic SQL may not read the TenantRegistry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## TenantRegistry columns

```sql
CREATE TABLE "TenantRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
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
    "Landlord" smallint,
    "Version" integer,
    "HttpAdaptationUrl" character varying(2048),
    -- Landlord-set base URL that this Tenant's HTTP Adaptation endpoints are appended to. Null falls back to the HttpAdaptationUrl environment setting. Must be https, public, and carry no credentials, query or fragment.
    "HttpAdaptationTimeoutMilliseconds" integer,
    -- Landlord-set timeout in milliseconds for this Tenant's HTTP Adaptation calls. Null falls back to the HttpAdaptationTimeout environment setting.
    "HttpAdaptationValidateSsl" smallint,
    -- When 1 or null the TLS certificate of this Tenant's HTTP Adaptation endpoint is validated. 0 disables validation. Only applies when HttpAdaptationUrl is set on the Tenant.
    "SvirfdRemoteLookupsEnabled" smallint DEFAULT (1),
    -- Landlord-set data-protection switch. When 1 or null the engine may send IP addresses from this Tenant's transactions to the remote Svirfd service. 0 means no remote Svirfd lookup is made for this Tenant (local and directory lookups are unaffected).
    "ProcessTaskEmailModeId" smallint DEFAULT (0),
    -- Landlord-set. Enumeration (ProcessTaskEmailMode): 0 or null use the installation setting (the ProcessTaskEmail Environment Variable), 1 email people in this Tenant about process tasks waiting for them or overdue, 2 never email them.
    "ProcessTaskEmailLanguageId" smallint DEFAULT (0),
    -- Landlord-set. Enumeration (ProcessTaskEmailLanguage): the language of the process task emails sent to people in this Tenant. 0 or null use the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, 2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French, 10 Spanish.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Tenant Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_TenantRegistry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "TenantRegistry" IS 'A tenant. Almost every table in the system is scoped to one of these, directly or through a chain of joins, and Landlord marks the tenant whose users administer the whole installation rather than one tenancy.';
```

## TenantRegistry indexes

```sql
CREATE INDEX "IX_TenantRegistry_Name_Trgm" ON "TenantRegistry" USING gin ((lower("Name")) gin_trgm_ops);
```

## TenantRegistry relationships

These tables join to the TenantRegistry table:

```text
"ActivationWatcher"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsCache"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRun"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunCurvePoint"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunIteration"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunMetric"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunStep"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunTrial"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunVariable"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"ArchiveKeyReindex"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAgentGuardRejection"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyAgentGuardRejection" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsInstance"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsInstanceVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsTrainedModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsTrainedModelVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyCompaction"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyConversation"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyDataCache"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyMemory"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyPromptAddition"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "AskJoobyPromptAddition" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyPromptAdditionVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "AskJoobyPromptAdditionVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyRouting"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyRun"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobySeedProvenance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobySeedProvenance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobySetting"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "AskJoobySetting" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobySettingVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "AskJoobySettingVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyTurnCommand"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyTurnCommand" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyTurnEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyTurnEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyWorkflowStep"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseAgentReplay"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAgentReplay" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseAgentRun"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAgentRun" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseAnalystAssessment"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAnalystAssessment" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseCreationWarning"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseDecisionRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseDecisionRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseExecutionLog"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "CaseExecutionLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseQaReview"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseQaReview" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseReport"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseReport" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseReportProfile"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseReportProfile" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseWorkflow"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseWorkflowVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"DefaultProvision"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "DefaultProvision" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelBacktestInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelEngineSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelSynchronisationNodeStatusEntry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelSynchronisationSchedule"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityApproval"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityRiskRating"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityRiskRating" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"EntityRiskRatingRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityRiskRatingRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ErasureRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ErasureRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveInstanceCsv"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceCsv" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveInstanceDatasetUpload"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceDatasetUpload" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveInstanceJson"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceJson" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"Export"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"GraphBuildState"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphBuildState" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphCommunity"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphEdge"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphEdgeEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphEntityMatch"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphEntityMatch" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphExploration"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphExploration" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphNode"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphNodeTag"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphPattern"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (mapped in code, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"GraphRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"Import"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"ModelDriftObservation"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ModelGovernanceRecord"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ModelGovernanceRecord" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"PreservationDiff"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"PreservationOperation"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "PreservationOperation" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"PreservationPackage"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "PreservationPackage" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"PreservationSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"ProcessBinding"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessBinding" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessDecisionLog"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessDecisionLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessDefinition"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessDefinition" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessEmission"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "ProcessEmission" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessHook"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessHook" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessInstance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessOffer"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessOffer" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessOutbox"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessOutbox" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessStepLedger"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessStepLedger" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessTaskClaim"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskClaim" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessTaskCompletion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskCompletion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessTaskEmail"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskEmail" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"RespMessageQueueDeadLetter"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"RespMessageQueuePerformanceCounter"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"RoleRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RoleRegistry" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"RoleRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RoleRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SanctionExemption"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SanctionRescreenHit"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SeedProvenance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "SeedProvenance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"TenantRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UploadScanEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UploadScanEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserInTenant"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "UserInTenant" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserInTenantSwitchLog"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UserInTenantSwitchLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserLogout"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UserLogout" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserNotification"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "UserNotification" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserPreference"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "UserPreference" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"VisualisationRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"VisualisationRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"WorkingCalendar"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "WorkingCalendar" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the TenantRegistry table shows it with 8 of the 102 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ActivationWatcher {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsCache {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsTrainingRun {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsTrainingRunCurvePoint {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsTrainingRunIteration {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsTrainingRunMetric {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsTrainingRunStep {
        int TenantRegistryId FK
    }
    AdvancedAnalyticsTrainingRunTrial {
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ActivationWatcher }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsCache }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRun }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunIteration }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunMetric }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunStep }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunTrial }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

The diagram does not draw the other 94 related tables of the TenantRegistry table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## TenantRegistry code

The TenantRegistry table is mapped by the class `Jube.Data.Poco.TenantRegistry` in `Jube.Data/Poco/TenantRegistry.cs`.
