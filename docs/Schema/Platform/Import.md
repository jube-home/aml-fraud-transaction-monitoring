---
layout: default
title: Import
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Import

One configuration import, holding the bytes imported and the export they came from, with the error if it failed.

The Import table is in the Platform area of the database schema and has 11 columns.

Dynamic SQL may read the Import table.

## Import columns

```sql
CREATE TABLE "Import" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "Guid" uuid,
    "Bytes" bytea,
    "InError" smallint,
    "ErrorStack" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "ExportVersion" integer,
    "ExportGuid" uuid,
    CONSTRAINT "PK_Import" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Import_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "Import" IS 'One configuration import, holding the bytes imported and the export they came from, with the error if it failed.';
```

## Import indexes

```sql
CREATE INDEX "IX_Import_Guid" ON "Import" USING btree ("Guid");
```

## Import relationships

The Import table joins to these tables:

```text
"Import"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the Import table:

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
"GraphRegistry"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistryEdge"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistryEdgeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryRole" not readable by dynamic SQL)
"GraphRegistryVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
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

The diagram of the Import table shows it with 8 of the 94 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int ImportId FK
    }
    CaseWorkflowAction {
        int ImportId FK
    }
    CaseWorkflowDisplay {
        int ImportId FK
    }
    CaseWorkflowFilter {
        int ImportId FK
    }
    CaseWorkflowForm {
        int ImportId FK
    }
    CaseWorkflowMacro {
        int ImportId FK
    }
    CaseWorkflowStatus {
        int ImportId FK
    }
    CaseWorkflowXPath {
        int ImportId FK
    }
    Import {
        int Id PK
    }
    CaseWorkflow }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowAction }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowDisplay }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowFilter }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowForm }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowMacro }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowStatus }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowXPath }o--o| Import : "ImportId = Id, declared"
```

The diagram does not draw the other 86 related tables of the Import table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

## Import code

The Import table is mapped by the class `Jube.Data.Poco.Import` in `Jube.Data/Poco/Import.cs`.
