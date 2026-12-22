---
layout: default
title: Security and Tenancy Tables
nav_order: 13
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Security and Tenancy Tables

Users, roles, permissions, tenants, logins and notifications. The Security and Tenancy area of the database schema has 16 tables.

## Security and Tenancy table list

- [PermissionSpecification](PermissionSpecification.md): The catalogue of permissions in the system, one row per permission.
- [RoleRegistry](RoleRegistry.md): A role within a tenant.
- [RoleRegistryPermission](RoleRegistryPermission.md): One permission granted to one role, referencing PermissionSpecification.
- [RoleRegistryPermissionVersion](RoleRegistryPermissionVersion.md): Audit history for RoleRegistryPermission.
- [RoleRegistryVersion](RoleRegistryVersion.md): Audit history for RoleRegistry.
- [TenantRegistry](TenantRegistry.md): A tenant.
- [TenantRegistryVersion](TenantRegistryVersion.md): Audit history for TenantRegistry.
- [UserInTenant](UserInTenant.md): Which tenant a user is currently working in.
- [UserInTenantSwitchLog](UserInTenantSwitchLog.md): The history of a user switching between tenants, which is the audit trail behind UserInTenant holding only the current one.
- [UserLogin](UserLogin.md): One login attempt, successful or not, with the addresses and user agent it came from and why it failed.
- [UserLogout](UserLogout.md): One session ending, with how it ended, whether it was cut by another user, and how long the session had been open.
- [UserNotification](UserNotification.md): An in-app notification for one user.
- [UserPreference](UserPreference.md): One small named setting of the interface kept for one signed in user, such as the commands pinned to their keyboard slots.
- [UserRegistry](UserRegistry.md): A user account, with the hashed password and everything governing its expiry and lockout, and the role it holds.
- [UserRegistryApiKey](UserRegistryApiKey.md): An API key issued to a user, with the hashed key and a display fragment.
- [UserRegistryVersion](UserRegistryVersion.md): Audit history for UserRegistry.

## Security and Tenancy joins

Every declared, mapped or by name join that has a table of the Security and Tenancy area at either end, child table first:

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
"CaseWorkflowActionRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowDisplayRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowFilterRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowFormRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowMacroRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowStatusRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseWorkflowXPathRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"DefaultProvision"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "DefaultProvision" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"DefaultRoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL)
"EntityAnalysisModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelBacktestInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelEngineSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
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
"GraphRegistryRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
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
"RoleRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RoleRegistry" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"RoleRegistry"."Guid" = "UserRegistry"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
"RoleRegistry"."Guid" = "VisualisationRegistryRole"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryPermission"."ImportId" = "Import"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryPermission"."RoleRegistryId" = "RoleRegistry"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."PermissionSpecificationId" = "PermissionSpecification"."Id" (by name, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."RoleRegistryId" = "RoleRegistry"."Id" (by name, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."RoleRegistryPermissionId" = "RoleRegistryPermission"."Id" (declared, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL, "RoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryVersion"."RoleRegistryId" = "RoleRegistry"."Id" (declared, many to zero or one, "RoleRegistryVersion" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RoleRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SanctionExemption"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SanctionRescreenHit"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SeedProvenance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "SeedProvenance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"TenantRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UploadScanEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UploadScanEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserInTenant"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "UserInTenant" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserInTenantSwitchLog"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UserInTenantSwitchLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserInTenantSwitchLog"."UserInTenantId" = "UserInTenant"."Id" (declared, many to zero or one, "UserInTenantSwitchLog" not readable by dynamic SQL, "UserInTenant" not readable by dynamic SQL)
"UserLogout"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UserLogout" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserNotification"."CaseId" = "Case"."Id" (by name, many to zero or one, "UserNotification" not readable by dynamic SQL)
"UserNotification"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "UserNotification" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserPreference"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "UserPreference" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one, "UserRegistry" not readable by dynamic SQL)
"UserRegistryApiKey"."UserRegistryId" = "UserRegistry"."Id" (declared, many to zero or one, "UserRegistryApiKey" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
"UserRegistryVersion"."UserRegistryId" = "UserRegistry"."Id" (declared, many to zero or one, "UserRegistryVersion" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
"VisualisationRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"VisualisationRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"WorkingCalendar"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "WorkingCalendar" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the Security and Tenancy area shows its 16 tables, the 18 joins between them and 40 of the 110 joins that leave the area, those joined by a declared foreign key first and then in name order, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    ActivationWatcher
    AdvancedAnalyticsCache
    AdvancedAnalyticsTrainingRun
    AdvancedAnalyticsTrainingRunCurvePoint
    AdvancedAnalyticsTrainingRunIteration
    AdvancedAnalyticsTrainingRunMetric
    AdvancedAnalyticsTrainingRunStep
    AdvancedAnalyticsTrainingRunTrial
    AdvancedAnalyticsTrainingRunVariable
    AskJoobyAnalyticsInstance
    AskJoobyAnalyticsTrainedModel
    AskJoobyAnalyticsTrainedModelVersion
    AskJoobyCompaction
    AskJoobyConversation
    AskJoobyDataCache
    AskJoobyMemory
    AskJoobyPromptAddition["AskJoobyPromptAddition (not readable by dynamic SQL)"]
    AskJoobyPromptAdditionVersion["AskJoobyPromptAdditionVersion (not readable by dynamic SQL)"]
    AskJoobySetting["AskJoobySetting (not readable by dynamic SQL)"]
    AskJoobySettingVersion["AskJoobySettingVersion (not readable by dynamic SQL)"]
    CaseExecutionLog["CaseExecutionLog (not readable by dynamic SQL)"]
    CaseWorkflow
    CaseWorkflowVersion
    DefaultProvision["DefaultProvision (not readable by dynamic SQL)"]
    DefaultRoleRegistryPermission["DefaultRoleRegistryPermission (not readable by dynamic SQL)"]
    EntityAnalysisModel
    EntityAnalysisModelSynchronisationNodeStatusEntry
    EntityAnalysisModelSynchronisationSchedule
    EntityApproval
    ExhaustiveInstanceCsv["ExhaustiveInstanceCsv (not readable by dynamic SQL)"]
    ExhaustiveInstanceDatasetUpload["ExhaustiveInstanceDatasetUpload (not readable by dynamic SQL)"]
    ExhaustiveInstanceJson["ExhaustiveInstanceJson (not readable by dynamic SQL)"]
    Export
    Import
    PermissionSpecification
    PreservationDiff
    PreservationOperation["PreservationOperation (not readable by dynamic SQL)"]
    PreservationPackage["PreservationPackage (not readable by dynamic SQL)"]
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"]
    RoleRegistryPermission["RoleRegistryPermission (not readable by dynamic SQL)"]
    RoleRegistryPermissionVersion["RoleRegistryPermissionVersion (not readable by dynamic SQL)"]
    RoleRegistryVersion["RoleRegistryVersion (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    TenantRegistryVersion["TenantRegistryVersion (not readable by dynamic SQL)"]
    UserInTenant["UserInTenant (not readable by dynamic SQL)"]
    UserInTenantSwitchLog["UserInTenantSwitchLog (not readable by dynamic SQL)"]
    UserLogin["UserLogin (not readable by dynamic SQL)"]
    UserLogout["UserLogout (not readable by dynamic SQL)"]
    UserNotification["UserNotification (not readable by dynamic SQL)"]
    UserPreference["UserPreference (not readable by dynamic SQL)"]
    UserRegistry["UserRegistry (not readable by dynamic SQL)"]
    UserRegistryApiKey["UserRegistryApiKey (not readable by dynamic SQL)"]
    UserRegistryVersion["UserRegistryVersion (not readable by dynamic SQL)"]
    ActivationWatcher }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsCache }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRun }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunIteration }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunMetric }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunStep }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunTrial }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunVariable }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyAnalyticsInstance }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyAnalyticsTrainedModel }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyAnalyticsTrainedModelVersion }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyCompaction }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyConversation }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyDataCache }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyMemory }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyPromptAddition }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyPromptAdditionVersion }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobySetting }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobySettingVersion }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    CaseExecutionLog }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    CaseWorkflow }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    CaseWorkflowVersion }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    DefaultProvision }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    DefaultRoleRegistryPermission }o--|| PermissionSpecification : "declared, not readable by dynamic SQL"
    EntityAnalysisModel }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityAnalysisModelSynchronisationNodeStatusEntry }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityAnalysisModelSynchronisationSchedule }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityApproval }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceCsv }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceDatasetUpload }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceJson }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    Export }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    Import }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    PreservationDiff }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    PreservationOperation }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    PreservationPackage }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    RoleRegistry }o--o| Import : "declared, not readable by dynamic SQL"
    RoleRegistry }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    RoleRegistry }o..o{ UserRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| Import : "declared, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| PermissionSpecification : "declared, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| RoleRegistry : "declared, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o..o| PermissionSpecification : "by name, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o..o| RoleRegistry : "by name, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o--o| RoleRegistryPermission : "declared, not readable by dynamic SQL"
    RoleRegistryVersion }o--o| RoleRegistry : "declared, not readable by dynamic SQL"
    RoleRegistryVersion }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    TenantRegistryVersion }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    UserInTenant }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    UserInTenantSwitchLog }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    UserInTenantSwitchLog }o--o| UserInTenant : "declared, not readable by dynamic SQL"
    UserLogout }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    UserNotification }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    UserPreference }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    UserRegistry }o--o| Import : "declared, not readable by dynamic SQL"
    UserRegistryApiKey }o--o| UserRegistry : "declared, not readable by dynamic SQL"
    UserRegistryVersion }o--o| UserRegistry : "declared, not readable by dynamic SQL"
```

The diagram does not draw the other 70 joins that leave the Security and Tenancy area. Every one of them is in the list of joins above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyPromptAddition", "AskJoobyPromptAdditionVersion", "AskJoobySetting", "AskJoobySettingVersion", "CaseExecutionLog", "DefaultProvision", "DefaultRoleRegistryPermission", "ExhaustiveInstanceCsv", "ExhaustiveInstanceDatasetUpload", "ExhaustiveInstanceJson", "PreservationOperation", "PreservationPackage", "RoleRegistry", "RoleRegistryPermission", "RoleRegistryPermissionVersion", "RoleRegistryVersion", "TenantRegistry", "TenantRegistryVersion", "UserInTenant", "UserInTenantSwitchLog", "UserLogin", "UserLogout", "UserNotification", "UserPreference", "UserRegistry", "UserRegistryApiKey", "UserRegistryVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
