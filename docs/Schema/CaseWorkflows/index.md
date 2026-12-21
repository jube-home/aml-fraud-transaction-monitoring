---
layout: default
title: Case Workflows Tables
nav_order: 4
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Case Workflows Tables

The workflows that govern cases: actions, displays, filters, forms, macros, statuses and checklists. The Case Workflows area of the database schema has 33 tables.

## Case Workflows table list

- [CaseWorkflow](CaseWorkflow.md): A case workflow: the container that defines how cases raised from one entity analysis model are presented and worked, including the statuses, actions, filters, forms, macros and displays that hang from it.
- [CaseWorkflowAction](CaseWorkflowAction.md): An action a user may record against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it is used.
- [CaseWorkflowActionRole](CaseWorkflowActionRole.md): Grants one role sight of one CaseWorkflowAction.
- [CaseWorkflowActionVersion](CaseWorkflowActionVersion.md): Audit history for CaseWorkflowAction.
- [CaseWorkflowChecklist](CaseWorkflowChecklist.md): A named checklist carried by one CaseWorkflowStatus; different statuses carry different checklists.
- [CaseWorkflowChecklistItem](CaseWorkflowChecklistItem.md): One item of a CaseWorkflowChecklist.
- [CaseWorkflowChecklistItemVersion](CaseWorkflowChecklistItemVersion.md): The earlier state of a CaseWorkflowChecklistItem recorded each time it is updated; the live row is in CaseWorkflowChecklistItem.
- [CaseWorkflowChecklistVersion](CaseWorkflowChecklistVersion.md): The earlier state of a CaseWorkflowChecklist recorded each time it is updated; the live row is in CaseWorkflowChecklist.
- [CaseWorkflowDispatch](CaseWorkflowDispatch.md): The audit of every email, SMS and HTTP call a case workflow Form, Macro, Action or Status fired for a case: what was rendered and sent, to whom, what came back, and the SQL rows it was drawn from.
- [CaseWorkflowDisplay](CaseWorkflowDisplay.md): A block of HTML shown as part of a case in this workflow, which is how a workflow presents payload content in a shape of its own choosing.
- [CaseWorkflowDisplayRole](CaseWorkflowDisplayRole.md): Grants one role sight of one CaseWorkflowDisplay.
- [CaseWorkflowDisplayVersion](CaseWorkflowDisplayVersion.md): Audit history for CaseWorkflowDisplay.
- [CaseWorkflowFilter](CaseWorkflowFilter.md): A saved filter over the cases of one workflow, held both as the builder's JSON and as the SQL compiled from it, optionally with a visualisation attached.
- [CaseWorkflowFilterRole](CaseWorkflowFilterRole.md): Grants one role sight of one CaseWorkflowFilter.
- [CaseWorkflowFilterVersion](CaseWorkflowFilterVersion.md): Audit history for CaseWorkflowFilter.
- [CaseWorkflowForm](CaseWorkflowForm.md): A form a user may complete against a case in this workflow, defined as HTML, optionally calling an HTTP endpoint and sending a notification on submission.
- [CaseWorkflowFormEntry](CaseWorkflowFormEntry.md): One completed form against one case, with the submitted payload.
- [CaseWorkflowFormEntryValue](CaseWorkflowFormEntryValue.md): One field of one completed form, broken out by name and value so it can be reported on without parsing the payload.
- [CaseWorkflowFormRole](CaseWorkflowFormRole.md): Grants one role sight of one CaseWorkflowForm.
- [CaseWorkflowFormValidator](CaseWorkflowFormValidator.md): One server-side validation rule for one field of a CaseWorkflowForm, paired to the HTML element by FieldName.
- [CaseWorkflowFormValidatorVersion](CaseWorkflowFormValidatorVersion.md): The earlier state of a CaseWorkflowFormValidator recorded each time it is updated; the live row is in CaseWorkflowFormValidator.
- [CaseWorkflowFormVersion](CaseWorkflowFormVersion.md): Audit history for CaseWorkflowForm.
- [CaseWorkflowMacro](CaseWorkflowMacro.md): A macro a user may run against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it runs.
- [CaseWorkflowMacroRole](CaseWorkflowMacroRole.md): Grants one role sight of one CaseWorkflowMacro.
- [CaseWorkflowMacroVersion](CaseWorkflowMacroVersion.md): Audit history for CaseWorkflowMacro.
- [CaseWorkflowRole](CaseWorkflowRole.md): Grants one role sight of one CaseWorkflow.
- [CaseWorkflowStatus](CaseWorkflowStatus.md): A status a case in this workflow may hold, with the colours it is painted in and its ordering priority, optionally calling an HTTP endpoint and sending a notification when a case moves into it.
- [CaseWorkflowStatusRole](CaseWorkflowStatusRole.md): Grants one role sight of one CaseWorkflowStatus.
- [CaseWorkflowStatusVersion](CaseWorkflowStatusVersion.md): Audit history for CaseWorkflowStatus.
- [CaseWorkflowVersion](CaseWorkflowVersion.md): Audit history for CaseWorkflow.
- [CaseWorkflowXPath](CaseWorkflowXPath.md): One element lifted out of the case payload for display in this workflow's case list and case page, with the conditional formatting rules that colour it.
- [CaseWorkflowXPathRole](CaseWorkflowXPathRole.md): Grants one role sight of one CaseWorkflowXPath.
- [CaseWorkflowXPathVersion](CaseWorkflowXPathVersion.md): Audit history for CaseWorkflowXPath.

## Case Workflows joins

Every declared, mapped or by name join that has a table of the Case Workflows area at either end, child table first:

```text
"CaseSearchFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to one, "CaseSearchFilter" not readable by dynamic SQL)
"CaseWorkflow"."Guid" = "Case"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflow"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"CaseWorkflow"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflow"."Guid" = "SessionCaseJournal"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflow"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseWorkflowAction"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowAction"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowActionRole"."CaseWorkflowActionGuid" = "CaseWorkflowAction"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowActionRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowActionRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowActionVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowActionVersion"."CaseWorkflowActionId" = "CaseWorkflowAction"."Id" (declared, many to zero or one)
"CaseWorkflowChecklist"."CaseWorkflowStatusGuid" = "CaseWorkflowStatus"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklist"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklistItem"."CaseWorkflowChecklistGuid" = "CaseWorkflowChecklist"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowChecklistItem" not readable by dynamic SQL, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklistItem"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItem" not readable by dynamic SQL)
"CaseWorkflowChecklistItemVersion"."CaseWorkflowChecklistItemId" = "CaseWorkflowChecklistItem"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItemVersion" not readable by dynamic SQL, "CaseWorkflowChecklistItem" not readable by dynamic SQL)
"CaseWorkflowChecklistItemVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistItemVersion" not readable by dynamic SQL)
"CaseWorkflowChecklistVersion"."CaseWorkflowChecklistId" = "CaseWorkflowChecklist"."Id" (by name, many to zero or one, "CaseWorkflowChecklistVersion" not readable by dynamic SQL, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowChecklistVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowChecklistVersion" not readable by dynamic SQL)
"CaseWorkflowDispatch"."CaseId" = "Case"."Id" (by name, many to zero or one, "CaseWorkflowDispatch" not readable by dynamic SQL)
"CaseWorkflowDisplay"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowDisplay"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowDisplayRole"."CaseWorkflowDisplayGuid" = "CaseWorkflowDisplay"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowDisplayRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowDisplayRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowDisplayVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowDisplayVersion"."CaseWorkflowDisplayId" = "CaseWorkflowDisplay"."Id" (declared, many to zero or one)
"CaseWorkflowFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowFilter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowFilter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowFilterRole"."CaseWorkflowFilterGuid" = "CaseWorkflowFilter"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowFilterRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowFilterRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowFilterVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowFilterVersion"."CaseWorkflowFilterId" = "CaseWorkflowFilter"."Id" (declared, many to zero or one)
"CaseWorkflowFilterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowForm"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowForm"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowFormEntry"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseWorkflowFormEntry"."CaseWorkflowFormId" = "CaseWorkflowForm"."Id" (by name, many to zero or one)
"CaseWorkflowFormEntryValue"."CaseWorkflowFormEntryId" = "CaseWorkflowFormEntry"."Id" (declared, many to zero or one)
"CaseWorkflowFormRole"."CaseWorkflowFormGuid" = "CaseWorkflowForm"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowFormRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowFormRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowFormValidator"."CaseWorkflowFormGuid" = "CaseWorkflowForm"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowFormValidator" not readable by dynamic SQL)
"CaseWorkflowFormValidator"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowFormValidator" not readable by dynamic SQL)
"CaseWorkflowFormValidatorVersion"."CaseWorkflowFormValidatorId" = "CaseWorkflowFormValidator"."Id" (by name, many to zero or one, "CaseWorkflowFormValidatorVersion" not readable by dynamic SQL, "CaseWorkflowFormValidator" not readable by dynamic SQL)
"CaseWorkflowFormValidatorVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowFormValidatorVersion" not readable by dynamic SQL)
"CaseWorkflowFormVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowFormVersion"."CaseWorkflowFormId" = "CaseWorkflowForm"."Id" (declared, many to zero or one)
"CaseWorkflowMacro"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowMacro"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowMacroRole"."CaseWorkflowMacroGuid" = "CaseWorkflowMacro"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowMacroRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowMacroRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowMacroVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowMacroVersion"."CaseWorkflowMacroId" = "CaseWorkflowMacro"."Id" (declared, many to zero or one)
"CaseWorkflowRole"."CaseWorkflowGuid" = "CaseWorkflow"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowStatus"."Guid" = "Case"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatus"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowStatus"."Guid" = "EntityAnalysisModelActivationRule"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatus"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowStatusRole"."CaseWorkflowStatusGuid" = "CaseWorkflowStatus"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatusRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowStatusRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowStatusVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowStatusVersion"."CaseWorkflowStatusId" = "CaseWorkflowStatus"."Id" (by name, many to zero or one)
"CaseWorkflowVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"CaseWorkflowVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseWorkflowVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowXPath"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowXPath"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflowXPathRole"."CaseWorkflowXPathGuid" = "CaseWorkflowXPath"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowXPathRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"CaseWorkflowXPathRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowXPathVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowXPathVersion"."CaseWorkflowXPathId" = "CaseWorkflowXPath"."Id" (declared, many to zero or one)
```

The diagram of the Case Workflows area shows its 33 tables, the 38 joins between them and 40 of the 44 joins that leave the area, those joined by a declared foreign key first and then in name order, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    Case
    CaseSearchFilter["CaseSearchFilter (not readable by dynamic SQL)"]
    CaseWorkflow
    CaseWorkflowAction
    CaseWorkflowActionRole
    CaseWorkflowActionVersion
    CaseWorkflowChecklist["CaseWorkflowChecklist (not readable by dynamic SQL)"]
    CaseWorkflowChecklistItem["CaseWorkflowChecklistItem (not readable by dynamic SQL)"]
    CaseWorkflowChecklistItemVersion["CaseWorkflowChecklistItemVersion (not readable by dynamic SQL)"]
    CaseWorkflowChecklistVersion["CaseWorkflowChecklistVersion (not readable by dynamic SQL)"]
    CaseWorkflowDispatch["CaseWorkflowDispatch (not readable by dynamic SQL)"]
    CaseWorkflowDisplay
    CaseWorkflowDisplayRole
    CaseWorkflowDisplayVersion
    CaseWorkflowFilter
    CaseWorkflowFilterRole
    CaseWorkflowFilterVersion
    CaseWorkflowForm
    CaseWorkflowFormEntry
    CaseWorkflowFormEntryValue
    CaseWorkflowFormRole
    CaseWorkflowFormValidator["CaseWorkflowFormValidator (not readable by dynamic SQL)"]
    CaseWorkflowFormValidatorVersion["CaseWorkflowFormValidatorVersion (not readable by dynamic SQL)"]
    CaseWorkflowFormVersion
    CaseWorkflowMacro
    CaseWorkflowMacroRole
    CaseWorkflowMacroVersion
    CaseWorkflowRole
    CaseWorkflowStatus
    CaseWorkflowStatusRole
    CaseWorkflowStatusVersion
    CaseWorkflowVersion
    CaseWorkflowXPath
    CaseWorkflowXPathRole
    CaseWorkflowXPathVersion
    EntityAnalysisModel
    EntityAnalysisModelActivationRule
    Import
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"]
    SessionCaseJournal
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    VisualisationRegistry
    CaseSearchFilter }o--|| CaseWorkflow : "declared, not readable by dynamic SQL"
    CaseWorkflow }o..o{ Case : "mapped in code, direction unknown"
    CaseWorkflow }o--o| EntityAnalysisModel : "declared"
    CaseWorkflow }o--o| Import : "declared"
    CaseWorkflow }o..o{ SessionCaseJournal : "mapped in code, direction unknown"
    CaseWorkflow }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    CaseWorkflowAction }o--o| CaseWorkflow : "declared"
    CaseWorkflowAction }o--o| Import : "declared"
    CaseWorkflowActionRole }o..o{ CaseWorkflowAction : "mapped in code, direction unknown"
    CaseWorkflowActionRole }o..o| Import : "by name"
    CaseWorkflowActionRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowActionVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowActionVersion }o--o| CaseWorkflowAction : "declared"
    CaseWorkflowChecklist }o..o{ CaseWorkflowStatus : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowChecklist }o..o| Import : "by name, not readable by dynamic SQL"
    CaseWorkflowChecklistItem }o..o{ CaseWorkflowChecklist : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowChecklistItem }o..o| Import : "by name, not readable by dynamic SQL"
    CaseWorkflowChecklistItemVersion }o..o| CaseWorkflowChecklistItem : "by name, not readable by dynamic SQL"
    CaseWorkflowChecklistItemVersion }o..o| Import : "by name, not readable by dynamic SQL"
    CaseWorkflowChecklistVersion }o..o| CaseWorkflowChecklist : "by name, not readable by dynamic SQL"
    CaseWorkflowChecklistVersion }o..o| Import : "by name, not readable by dynamic SQL"
    CaseWorkflowDispatch }o..o| Case : "by name, not readable by dynamic SQL"
    CaseWorkflowDisplay }o--o| CaseWorkflow : "declared"
    CaseWorkflowDisplay }o--o| Import : "declared"
    CaseWorkflowDisplayRole }o..o{ CaseWorkflowDisplay : "mapped in code, direction unknown"
    CaseWorkflowDisplayRole }o..o| Import : "by name"
    CaseWorkflowDisplayRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowDisplayVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowDisplayVersion }o--o| CaseWorkflowDisplay : "declared"
    CaseWorkflowFilter }o--o| CaseWorkflow : "declared"
    CaseWorkflowFilter }o--o| Import : "declared"
    CaseWorkflowFilter }o..o| VisualisationRegistry : "by name"
    CaseWorkflowFilterRole }o..o{ CaseWorkflowFilter : "mapped in code, direction unknown"
    CaseWorkflowFilterRole }o..o| Import : "by name"
    CaseWorkflowFilterRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFilterVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowFilterVersion }o--o| CaseWorkflowFilter : "declared"
    CaseWorkflowFilterVersion }o..o| VisualisationRegistry : "by name"
    CaseWorkflowForm }o--o| CaseWorkflow : "declared"
    CaseWorkflowForm }o--o| Import : "declared"
    CaseWorkflowFormEntry }o--o| Case : "declared"
    CaseWorkflowFormEntry }o..o| CaseWorkflowForm : "by name"
    CaseWorkflowFormEntryValue }o--o| CaseWorkflowFormEntry : "declared"
    CaseWorkflowFormRole }o..o{ CaseWorkflowForm : "mapped in code, direction unknown"
    CaseWorkflowFormRole }o..o| Import : "by name"
    CaseWorkflowFormRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFormValidator }o..o{ CaseWorkflowForm : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFormValidator }o..o| Import : "by name, not readable by dynamic SQL"
    CaseWorkflowFormValidatorVersion }o..o| CaseWorkflowFormValidator : "by name, not readable by dynamic SQL"
    CaseWorkflowFormValidatorVersion }o..o| Import : "by name, not readable by dynamic SQL"
    CaseWorkflowFormVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowFormVersion }o--o| CaseWorkflowForm : "declared"
    CaseWorkflowMacro }o--o| CaseWorkflow : "declared"
    CaseWorkflowMacro }o--o| Import : "declared"
    CaseWorkflowMacroRole }o..o{ CaseWorkflowMacro : "mapped in code, direction unknown"
    CaseWorkflowMacroRole }o..o| Import : "by name"
    CaseWorkflowMacroRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowMacroVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowMacroVersion }o--o| CaseWorkflowMacro : "declared"
    CaseWorkflowRole }o..o{ CaseWorkflow : "mapped in code, direction unknown"
    CaseWorkflowRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowStatus }o..o{ Case : "mapped in code, direction unknown"
    CaseWorkflowStatus }o--o| CaseWorkflow : "declared"
    CaseWorkflowStatus }o..o{ EntityAnalysisModelActivationRule : "mapped in code, direction unknown"
    CaseWorkflowStatus }o--o| Import : "declared"
    CaseWorkflowStatusRole }o..o{ CaseWorkflowStatus : "mapped in code, direction unknown"
    CaseWorkflowStatusRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowStatusVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowStatusVersion }o..o| CaseWorkflowStatus : "by name"
    CaseWorkflowVersion }o--o| CaseWorkflow : "declared"
    CaseWorkflowVersion }o--o| EntityAnalysisModel : "declared"
    CaseWorkflowVersion }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    CaseWorkflowXPath }o--o| CaseWorkflow : "declared"
    CaseWorkflowXPath }o--o| Import : "declared"
    CaseWorkflowXPathRole }o..o{ CaseWorkflowXPath : "mapped in code, direction unknown"
    CaseWorkflowXPathRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowXPathVersion }o..o| CaseWorkflow : "by name"
    CaseWorkflowXPathVersion }o--o| CaseWorkflowXPath : "declared"
```

The diagram does not draw the other 4 joins that leave the Case Workflows area. Every one of them is in the list of joins above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseSearchFilter", "CaseWorkflowChecklist", "CaseWorkflowChecklistItem", "CaseWorkflowChecklistItemVersion", "CaseWorkflowChecklistVersion", "CaseWorkflowDispatch", "CaseWorkflowFormValidator", "CaseWorkflowFormValidatorVersion", "RoleRegistry", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
