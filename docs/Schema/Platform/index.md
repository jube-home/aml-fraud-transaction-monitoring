---
layout: default
title: Platform Tables
nav_order: 16
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Platform Tables

Environment settings, platform holds, first responder checks, reference data, imports and exports, and example tables. The Platform area of the database schema has 21 tables.

## Platform table list

- [Country](Country.md): Reference list of countries with their ISO codes and a representative coordinate.
- [Currency](Currency.md): Reference list of currencies with a symbol and an exchange rate to the base currency.
- [DynamicSqlQueryLog](DynamicSqlQueryLog.md): The audit of every dynamic SQL statement Ask Jooby has run or had rejected, recording the statement as it was actually rendered after table substitution rather than as the model wrote it, who ran it, whether it succeeded, how long it took and how many rows it returned.
- [DynamicSqlTokens](DynamicSqlTokens.md): Configuration rows for the dynamic SQL table allow-list, naming a table and the permissions required to query it.
- [EnvironmentSetting](EnvironmentSetting.md): One setting of the platform as one running instance (one node, named by its host name) reports it, with the override a landlord has set for it centrally.
- [EnvironmentSettingVersion](EnvironmentSettingVersion.md): The append only history of every change made to the override of a setting: one row per set and clear, with who made it and when.
- [ExampleCaseVolumeEntry](ExampleCaseVolumeEntry.md): Example data behind a shipped demonstration visualisation.
- [ExampleCustomerCaseManagement](ExampleCustomerCaseManagement.md): Example data behind a shipped demonstration visualisation.
- [ExampleGeoCoded](ExampleGeoCoded.md): Example data behind a shipped demonstration visualisation.
- [Export](Export.md): One configuration export, holding the exported bytes and their encrypted form, with the error if it failed.
- [FirstResponderInstance](FirstResponderInstance.md): One run of the first responder report: every deterministic platform check evaluated over a window of time, with only the checks that matched written to FirstResponderResult.
- [FirstResponderResult](FirstResponderResult.md): One check that matched in a first responder run: the value it reduced to, the threshold it was compared with and the subject it was about.
- [FirstResponderThreshold](FirstResponderThreshold.md): An override a landlord has made to one check of the first responder catalogue, for the whole installation.
- [FirstResponderThresholdVersion](FirstResponderThresholdVersion.md): The append only history of every change made to the threshold of a first responder check: one row per set, reset and revert, with who made it, when, and the optional note they gave.
- [Import](Import.md): One configuration import, holding the bytes imported and the export they came from, with the error if it failed.
- [Language](Language.md): The languages available for interface strings.
- [LanguageString](LanguageString.md): One translated interface string, keyed by LanguageStringKey within a language.
- [PlatformHold](PlatformHold.md): The platform hold switch: always exactly one row.
- [PlatformHoldNode](PlatformHoldNode.md): What each node of the platform reports about the platform hold: one row per instance (the host name of the node).
- [PlatformHoldVersion](PlatformHoldVersion.md): The append only history of every change made to the platform hold switch: one row per hold and per release, with who made it, when and why.
- [TransactionInboundQueue](TransactionInboundQueue.md): The default way to hand transactions to the engine without waiting for the answer: a durable queue in the same database, so no extra infrastructure is needed.

## Platform joins

Every declared, mapped or by name join that has a table of the Platform area at either end, child table first:

```text
"CaseWorkflow"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowAction"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowActionRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowChecklist"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklistItem"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItem" not readable by dynamic SQL)
"CaseWorkflowChecklistItemVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItemVersion" not readable by dynamic SQL)
"CaseWorkflowChecklistVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistVersion" not readable by dynamic SQL)
"CaseWorkflowDisplay"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowDisplayRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowFilter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowFilterRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowForm"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowFormRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowFormValidator"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowFormValidator" not readable by dynamic SQL)
"CaseWorkflowFormValidatorVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowFormValidatorVersion" not readable by dynamic SQL)
"CaseWorkflowMacro"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowMacroRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowStatus"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowStatusRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowXPath"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowXPathRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"DynamicSqlQueryLog"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"EntityAnalysisInlineScript"."LanguageId" = "Language"."Id" (by name, many to zero or one)
"EntityAnalysisModel"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionCalculation"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleOverride"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionary"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvp"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelGraphRecall"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptation"."ImportId" = "Import"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
"EntityAnalysisModelInlineFunction"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScript"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelList"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValue"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelOverride"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelReleaseHook"."ImportId" = "Import"."Id" (declared, many to zero or one, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL)
"EntityAnalysisModelRequestXpath"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelResponseElevationRange"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityAnalysisModelRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityAnalysisModelSanction"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelSvirfd"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
"EntityAnalysisModelTag"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelTtlCounter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityApproval"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EnvironmentSettingVersion"."EnvironmentSettingId" = "EnvironmentSetting"."Id" (declared, many to one, "EnvironmentSettingVersion" not readable by dynamic SQL, "EnvironmentSetting" not readable by dynamic SQL)
"ExhaustiveInstanceCsv"."ImportId" = "Import"."Id" (by name, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveInstanceJson"."ImportId" = "Import"."Id" (by name, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceCategoricalField"."ImportId" = "Import"."Id" (by name, many to zero or one)
"ExhaustiveSearchInstanceData"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceRoc"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceSensitivity"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceTopologyTrial"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableAnomaly"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableClassification"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogram"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramAnomaly"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClass"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClassification"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."ImportId" = "Import"."Id" (declared, many to zero or one)
"Export"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"FirstResponderResult"."FirstResponderInstanceId" = "FirstResponderInstance"."Id" (declared, many to one, "FirstResponderResult" not readable by dynamic SQL, "FirstResponderInstance" not readable by dynamic SQL)
"FirstResponderThresholdVersion"."FirstResponderThresholdId" = "FirstResponderThreshold"."Id" (declared, many to one, "FirstResponderThresholdVersion" not readable by dynamic SQL, "FirstResponderThreshold" not readable by dynamic SQL)
"GraphRegistry"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistryEdge"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistryEdgeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryRole" not readable by dynamic SQL)
"GraphRegistryVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
"Import"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"LanguageString"."LanguageId" = "Language"."Id" (declared, many to zero or one)
"PlatformHoldVersion"."PlatformHoldId" = "PlatformHold"."Id" (declared, many to one, "PlatformHoldVersion" not readable by dynamic SQL, "PlatformHold" not readable by dynamic SQL)
"PreservationOperation"."ExportId" = "Export"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
"PreservationOperation"."ImportId" = "Import"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
"ProcessBinding"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessBinding" not readable by dynamic SQL)
"ProcessDefinition"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessDefinition" not readable by dynamic SQL)
"ProcessDefinitionVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessDefinitionVersion" not readable by dynamic SQL)
"ProcessHook"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessHook" not readable by dynamic SQL)
"ProcessOffer"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessOffer" not readable by dynamic SQL)
"RoleRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryPermission"."ImportId" = "Import"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL)
"UserRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one, "UserRegistry" not readable by dynamic SQL)
"VisualisationRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasource"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryParameter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"WorkingCalendar"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendar" not readable by dynamic SQL)
"WorkingCalendarDay"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendarDay" not readable by dynamic SQL)
"WorkingCalendarHoliday"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendarHoliday" not readable by dynamic SQL)
```

The diagram of the Platform area shows its 21 tables, the 5 joins between them and 40 of the 98 joins that leave the area, those joined by a declared foreign key first and then in name order, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    AskJoobyConversation
    CaseWorkflow
    CaseWorkflowAction
    CaseWorkflowDisplay
    CaseWorkflowFilter
    CaseWorkflowForm
    CaseWorkflowMacro
    CaseWorkflowStatus
    CaseWorkflowXPath
    Country
    Currency
    DynamicSqlQueryLog
    DynamicSqlTokens
    EntityAnalysisModel
    EntityAnalysisModelAbstractionCalculation
    EntityAnalysisModelAbstractionRule
    EntityAnalysisModelActivationRule
    EntityAnalysisModelActivationRuleOverride
    EntityAnalysisModelDictionary
    EntityAnalysisModelDictionaryKvp
    EntityAnalysisModelGatewayRule
    EntityAnalysisModelHttpAdaptation["EntityAnalysisModelHttpAdaptation (not readable by dynamic SQL)"]
    EntityAnalysisModelInlineFunction
    EntityAnalysisModelInlineScript
    EntityAnalysisModelList
    EntityAnalysisModelListValue
    EntityAnalysisModelOverride
    EntityAnalysisModelReleaseHook["EntityAnalysisModelReleaseHook (not readable by dynamic SQL)"]
    EntityAnalysisModelRequestXpath
    EntityAnalysisModelSanction
    EntityAnalysisModelTag
    EntityAnalysisModelTtlCounter
    EnvironmentSetting["EnvironmentSetting (not readable by dynamic SQL)"]
    EnvironmentSettingVersion["EnvironmentSettingVersion (not readable by dynamic SQL)"]
    ExampleCaseVolumeEntry
    ExampleCustomerCaseManagement
    ExampleGeoCoded
    ExhaustiveSearchInstance
    ExhaustiveSearchInstanceData
    ExhaustiveSearchInstancePromotedTrialInstance
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a["ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"]
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual
    ExhaustiveSearchInstancePromotedTrialInstanceRoc
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity
    ExhaustiveSearchInstancePromotedTrialInstanceVariable
    ExhaustiveSearchInstanceTrialInstance
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial
    ExhaustiveSearchInstanceTrialInstanceSensitivity
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial
    Export
    FirstResponderInstance["FirstResponderInstance (not readable by dynamic SQL)"]
    FirstResponderResult["FirstResponderResult (not readable by dynamic SQL)"]
    FirstResponderThreshold["FirstResponderThreshold (not readable by dynamic SQL)"]
    FirstResponderThresholdVersion["FirstResponderThresholdVersion (not readable by dynamic SQL)"]
    Import
    Language
    LanguageString
    PlatformHold["PlatformHold (not readable by dynamic SQL)"]
    PlatformHoldNode["PlatformHoldNode (not readable by dynamic SQL)"]
    PlatformHoldVersion["PlatformHoldVersion (not readable by dynamic SQL)"]
    TransactionInboundQueue["TransactionInboundQueue (not readable by dynamic SQL)"]
    CaseWorkflow }o--o| Import : "declared"
    CaseWorkflowAction }o--o| Import : "declared"
    CaseWorkflowDisplay }o--o| Import : "declared"
    CaseWorkflowFilter }o--o| Import : "declared"
    CaseWorkflowForm }o--o| Import : "declared"
    CaseWorkflowMacro }o--o| Import : "declared"
    CaseWorkflowStatus }o--o| Import : "declared"
    CaseWorkflowXPath }o--o| Import : "declared"
    DynamicSqlQueryLog }o--o| AskJoobyConversation : "declared"
    EntityAnalysisModel }o--o| Import : "declared"
    EntityAnalysisModelAbstractionCalculation }o--o| Import : "declared"
    EntityAnalysisModelAbstractionRule }o--o| Import : "declared"
    EntityAnalysisModelActivationRule }o--o| Import : "declared"
    EntityAnalysisModelActivationRuleOverride }o--o| Import : "declared"
    EntityAnalysisModelDictionary }o--o| Import : "declared"
    EntityAnalysisModelDictionaryKvp }o--o| Import : "declared"
    EntityAnalysisModelGatewayRule }o--o| Import : "declared"
    EntityAnalysisModelHttpAdaptation }o--o| Import : "declared, not readable by dynamic SQL"
    EntityAnalysisModelInlineFunction }o--o| Import : "declared"
    EntityAnalysisModelInlineScript }o--o| Import : "declared"
    EntityAnalysisModelList }o--o| Import : "declared"
    EntityAnalysisModelListValue }o--o| Import : "declared"
    EntityAnalysisModelOverride }o--o| Import : "declared"
    EntityAnalysisModelReleaseHook }o--o| Import : "declared, not readable by dynamic SQL"
    EntityAnalysisModelRequestXpath }o--o| Import : "declared"
    EntityAnalysisModelSanction }o--o| Import : "declared"
    EntityAnalysisModelTag }o--o| Import : "declared"
    EntityAnalysisModelTtlCounter }o--o| Import : "declared"
    EnvironmentSettingVersion }o--|| EnvironmentSetting : "declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| Import : "declared"
    ExhaustiveSearchInstanceData }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstance }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceRoc }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceVariable }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstance }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial }o--o| Import : "declared"
    FirstResponderResult }o--|| FirstResponderInstance : "declared, not readable by dynamic SQL"
    FirstResponderThresholdVersion }o--|| FirstResponderThreshold : "declared, not readable by dynamic SQL"
    LanguageString }o--o| Language : "declared"
    PlatformHoldVersion }o--|| PlatformHold : "declared, not readable by dynamic SQL"
```

The diagram does not draw the other 58 joins that leave the Platform area. Every one of them is in the list of joins above.

Entity names in the diagram are plain identifiers, so these entities stand for tables whose names are not:

```text
ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"
```

Every other entity is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelHttpAdaptation", "EntityAnalysisModelReleaseHook", "EnvironmentSetting", "EnvironmentSettingVersion", "FirstResponderInstance", "FirstResponderResult", "FirstResponderThreshold", "FirstResponderThresholdVersion", "PlatformHold", "PlatformHoldNode", "PlatformHoldVersion", "TransactionInboundQueue". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
